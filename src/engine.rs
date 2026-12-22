use crate::*;
use std::{
    io::Write,
    process::Child,
    sync::{
        atomic::{AtomicBool, Ordering},
        mpsc,
    },
    thread,
    time::{Duration, Instant},
};
pub enum Cmd {
    Save(String),
    Record(String),
    Config(Config),
    Quit,
}
fn part(dir: &Path, i: u64) -> PathBuf {
    dir.join(format!("{i:010}.ts"))
}
fn start(
    c: &Config,
    dir: &Path,
    index: u64,
    backup: bool,
    test: bool,
    levels: Arc<Mutex<[f32; 2]>>,
) -> std::io::Result<(Child, Arc<AtomicBool>)> {
    let fps = c.out();
    let mut ff = ffmpeg();
    let [x, y, w, h] = c.bounds;
    if test {
        ff.args([
            "-re",
            "-f",
            "lavfi",
            "-i",
            &format!("testsrc2=size=960x540:rate={fps}"),
        ]);
    } else if backup {
        ff.args([
            "-f",
            "gdigrab",
            "-framerate",
            &fps.min(30).to_string(),
            "-offset_x",
            &x.to_string(),
            "-offset_y",
            &y.to_string(),
            "-video_size",
            &format!("{w}x{h}"),
            "-i",
            "desktop",
        ]);
    } else {
        ff.args([
            "-f",
            "lavfi",
            "-i",
            &format!(
                "ddagrab=output_idx={}:framerate={fps}:draw_mouse=1",
                c.screen
            ),
        ]);
    }
    ff.args([
        "-probesize",
        "32",
        "-analyzeduration",
        "0",
        "-f",
        "f32le",
        "-ar",
        "48000",
        "-ac",
        "3",
        "-i",
        "pipe:0",
        "-filter_complex",
        "[1:a]pan=stereo|c0=c0|c1=c1[pc];[1:a]pan=mono|c0=c2[mic]",
        "-map",
        "0:v",
        "-map",
        "[pc]",
        "-map",
        "[mic]",
    ]);
    if c.height > 0 && c.height < h && !test {
        let prefix = if backup {
            ""
        } else {
            "hwdownload,format=bgra,"
        };
        ff.args([
            "-vf",
            &format!(
                "{prefix}scale=-2:{}:flags=fast_bilinear,format=nv12,setsar=1",
                c.height
            ),
        ]);
    }
    let log = fs::OpenOptions::new()
        .append(true)
        .create(true)
        .open(data().join("capture.log"))?;
    writeln!(
        &log,
        "{} start {} fps={} offset={index}",
        chrono::Local::now(),
        if test {
            "test"
        } else if backup {
            "gdi"
        } else {
            "dxgi"
        },
        fps
    )?;
    let mut child = ff
        .args([
            "-c:v",
            "h264_nvenc",
            "-preset",
            if c.cap == 0 { "p4" } else { "p2" },
            "-fps_mode:v",
            "cfr",
            "-r:v",
            &fps.to_string(),
            "-b:v",
            &format!("{}M", c.rate),
            "-g",
            &fps.to_string(),
            "-bf",
            "0",
            "-c:a",
            "aac",
            "-b:a",
            "160k",
            "-f",
            "segment",
            "-segment_time",
            "1",
            "-reset_timestamps",
            "1",
            "-segment_start_number",
            &index.to_string(),
            "-segment_format",
            "mpegts",
        ])
        .arg(dir.join("%010d.ts"))
        .stdin(Stdio::piped())
        .stderr(log)
        .spawn()?;
    let stop = Arc::new(AtomicBool::new(false));
    audio::start(
        child.stdin.take().unwrap(),
        c.clone(),
        stop.clone(),
        levels,
        test,
    );
    Ok((child, stop))
}
struct Export {
    first: u64,
    replay_end: Option<u64>,
    worker: thread::JoinHandle<bool>,
}

fn export(
    dir: &Path,
    c: &Config,
    first: u64,
    last: u64,
    game: String,
    long: bool,
    proxy: Proxy,
) -> Result<Export, String> {
    let dest = PathBuf::from(&c.root).join(if game.is_empty() {
        if c.en {
            "Desktop"
        } else {
            "Рабочий стол"
        }
    } else {
        &game
    });
    fs::create_dir_all(&dest).map_err(err)?;
    let kind = match (long, c.en) {
        (true, true) => "Recording",
        (true, false) => "Запись",
        (_, true) => "Clip",
        _ => "Клип",
    };
    let name = format!(
        "{} {}",
        kind,
        chrono::Local::now().format("%Y-%m-%d %H-%M-%S-%3f")
    );
    let dir = dir.to_owned();
    let fps = c.out();
    let sound = c.sound;
    let volume = c.volume;
    let worker = thread::Builder::new()
        .name("clip-export".into())
        .spawn(move || {
            let output = dest.join(format!("{name}.mp4"));
            let pending = dest.join(format!("{name}.part"));
            let list = dir.join(format!("{name}.list"));
            let status = write_list(&list, first, last).and_then(|_| {
                ffmpeg()
                    .creation_flags(0x08000000 | 0x00004000)
                    .args(["-f", "concat", "-safe", "1", "-i"])
                    .arg(&list)
                    .args([
                        "-map",
                        "0:v",
                        "-map",
                        "0:a",
                        "-c",
                        "copy",
                        "-bsf:v",
                        &format!("setts=ts=N*90000/{fps}:duration=90000/{fps}:time_base=1/90000"),
                        "-video_track_timescale",
                        "90000",
                        "-bsf:a",
                        "aac_adtstoasc,setts=ts=N*1920:duration=1920:time_base=1/90000",
                        "-metadata:s:a:0",
                        "title=System",
                        "-metadata:s:a:1",
                        "title=Mic",
                        "-f",
                        "mp4",
                    ])
                    .arg(&pending)
                    .status()
            });
            let ok = status.is_ok_and(|s| s.success())
                && !output.exists()
                && fs::rename(&pending, &output).is_ok();
            if !ok {
                let _ = fs::remove_file(pending);
                // Retain a recovery copy only if muxing fails.
                let recovery = dir.join(&name);
                if fs::create_dir(&recovery).is_ok() {
                    for i in first..last {
                        let src = part(&dir, i);
                        let dst = part(&recovery, i);
                        if fs::hard_link(&src, &dst).is_err() {
                            let _ = fs::copy(src, dst);
                        }
                    }
                    let _ = fs::rename(&list, recovery.join("list.txt"));
                }
            }
            let _ = fs::remove_file(list);
            send(
                &proxy,
                json!({"event":"saved","ok":ok,"name":name,"sound":sound,"volume":volume}),
            );
            ok
        })
        .map_err(err)?;
    Ok(Export {
        first,
        worker,
        replay_end: (!long).then_some(last),
    })
}
fn write_list(path: &Path, first: u64, last: u64) -> std::io::Result<()> {
    let mut list = std::io::BufWriter::new(fs::File::create_new(path)?);
    for i in first..last {
        writeln!(list, "file {i:010}.ts\nduration 1.0")?;
    }
    list.flush()
}
// Closed segments are immutable. Only reclaim a prefix no export still reads.
fn reclaim_before(oldest: u64, exports: &[Export]) -> u64 {
    exports.iter().map(|e| e.first).fold(oldest, u64::min)
}
// All ranges are half-open. A recording and the replay counter share the same
// immutable segments, but only a successful replay advances the committed cut.
fn replay_start(oldest: u64, cut: u64, end: u64, seconds: u64) -> u64 {
    oldest.max(cut).max(end.saturating_sub(seconds))
}
fn finish_exports(exports: &mut Vec<Export>, cut: &mut u64) {
    for i in (0..exports.len()).rev() {
        if exports[i].worker.is_finished() {
            let job = exports.swap_remove(i);
            if job.worker.join().unwrap_or(false) {
                if let Some(end) = job.replay_end {
                    *cut = (*cut).max(end);
                }
            }
        }
    }
}

pub fn run(mut c: Config, rx: mpsc::Receiver<Cmd>, proxy: Proxy, test: bool) {
    let dir = data().join(format!(
        "session-{}-{}",
        std::process::id(),
        chrono::Local::now().timestamp_millis()
    ));
    if fs::create_dir(&dir).is_err() {
        send(&proxy, json!({"event":"error","msg":"Cache unavailable"}));
        return;
    }
    let (mut oldest, mut index, mut lastsave) = (0u64, 0u64, 0u64);
    let mut exports: Vec<Export> = vec![];
    let mut reclaimed = 0;
    let mut manual: Option<(u64, String, Instant)> = None;
    let mut pending = std::collections::VecDeque::<(String, Instant, u64)>::new();
    let levels = Arc::new(Mutex::new([0f32; 2]));
    let mut failures = 0u32;
    let mut retry = Instant::now();
    let mut proc = None;
    let mut beat = Instant::now();
    let mut start_index = 0;
    let mut gdi = false;
    let mut changed = None;
    loop {
        if proc.is_none() && Instant::now() >= retry {
            gdi = failures >= 3 && failures % 2 == 1;
            start_index = index;
            beat = Instant::now();
            match start(&c, &dir, index, gdi, test, levels.clone()) {
                Ok(p) => proc = Some(p),
                Err(e) => {
                    send(&proxy, json!({"event":"error","msg":e.to_string()}));
                    retry = Instant::now() + Duration::from_secs(5)
                }
            }
        }
        finish_exports(&mut exports, &mut lastsave);
        let action = rx.recv_timeout(Duration::from_millis(330));
        while part(&dir, index + 1).exists() {
            index += 1;
            beat = Instant::now();
            if index >= start_index + 3 {
                failures = 0;
            }
        }
        match action {
            Ok(Cmd::Quit) | Err(mpsc::RecvTimeoutError::Disconnected) => break,
            Ok(Cmd::Config(new)) => {
                if c.capture_key() != new.capture_key() {
                    if manual.is_some() {
                        send(
                            &proxy,
                            json!({"event":"error","msg":"Stop recording first"}),
                        );
                        continue;
                    }
                    if let Some((mut p, s)) = proc.take() {
                        s.store(true, Ordering::Relaxed);
                        let _ = p.kill();
                        let _ = p.wait();
                    }
                    index += 1;
                    oldest = index;
                    lastsave = index;
                    failures = 0;
                    pending.clear();
                    retry = Instant::now();
                }
                c = new;
            }
            Ok(Cmd::Save(title)) => {
                let end = index + 1;
                if pending.back().is_none_or(|p| p.2 < end) {
                    pending.push_back((title, Instant::now(), end));
                }
            }
            Ok(Cmd::Record(title)) => {
                if let Some((first, title, _)) = manual.take() {
                    if first < index {
                        match export(&dir, &c, first, index, title, true, proxy.clone()) {
                            Ok(h) => exports.push(h),
                            Err(msg) => send(&proxy, json!({"event":"error","msg":msg})),
                        }
                    } else {
                        send(&proxy, json!({"event":"empty"}))
                    }
                } else {
                    manual = Some((index, title, Instant::now()))
                }
            }
            _ => {}
        }
        // Reserve the current cut while muxing. With a slow disk, wait for the
        // result before deciding where the next clip begins. A failure rolls back.
        let mut reserved = exports
            .iter()
            .filter_map(|job| job.replay_end)
            .max()
            .unwrap_or(0);
        if reserved <= lastsave {
            if let Some(&(ref title, time, end)) = pending.front() {
                if index >= end && beat.elapsed().as_secs() < 5 {
                    let first = replay_start(oldest, lastsave, end, c.seconds);
                    if first < end {
                        match export(&dir, &c, first, end, title.clone(), false, proxy.clone()) {
                            Ok(job) => {
                                exports.push(job);
                                reserved = end;
                            }
                            Err(msg) => send(&proxy, json!({"event":"error","msg":msg})),
                        }
                    } else {
                        send(&proxy, json!({"event":"empty"}));
                    }
                    pending.pop_front();
                } else if time.elapsed().as_secs() > 15 {
                    pending.pop_front();
                    send(&proxy, json!({"event":"empty"}));
                }
            }
        }

        if let Some((p, s)) = proc.as_mut() {
            if p.try_wait().ok().flatten().is_some()
                || beat.elapsed().as_secs() > if index == start_index { 7 } else { 3 }
            {
                s.store(true, Ordering::Relaxed);
                let _ = p.kill();
                let _ = p.wait();
                proc = None;
                let _ = fs::remove_file(part(&dir, index));
                failures = failures.saturating_add(1);
                if failures == 3 {
                    send(
                        &proxy,
                        json!({"event":"error","msg":if c.en{"Capture failed. Check NVENC and capture.log"}else{"Не удалось запустить захват. Проверь NVENC и capture.log"}}),
                    );
                }
                retry = Instant::now() + Duration::from_millis((failures as u64 * 550).min(7000));
            }
        }
        let keep = index
            .saturating_sub(c.seconds + 2)
            .min(manual.as_ref().map_or(index, |v| v.0));
        oldest = oldest.max(keep);
        let end = reclaim_before(oldest, &exports).min(reclaimed + 16);
        while reclaimed < end {
            let _ = fs::remove_file(part(&dir, reclaimed));
            reclaimed += 1;
        }
        let status = json!({"event":"status","available":index.saturating_sub(replay_start(oldest,lastsave.max(reserved),index,c.seconds)),"live":proc.is_some()&&index>start_index,"gdi":gdi,"manual":manual.as_ref().map(|m|m.2.elapsed().as_secs()),"levels":*levels.lock().unwrap()});
        if changed.as_ref() != Some(&status) {
            send(&proxy, status.clone());
            changed = Some(status);
        }
    }
    if let Some((first, title, _)) = manual.take() {
        if first < index {
            if let Ok(h) = export(&dir, &c, first, index, title, true, proxy.clone()) {
                exports.push(h);
            }
        }
    }
    if let Some((mut p, s)) = proc {
        s.store(true, Ordering::Relaxed);
        let _ = p.kill();
        let _ = p.wait();
    }
    for h in exports {
        let _ = h.worker.join();
    }
    for i in reclaimed..=index {
        let _ = fs::remove_file(part(&dir, i));
    }
    let _ = fs::remove_dir(dir);
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn export_pins_segments_across_reset() {
        let mut jobs = vec![
            Export {
                first: 30,
                replay_end: None,
                worker: thread::spawn(|| true),
            },
            Export {
                first: 14,
                replay_end: None,
                worker: thread::spawn(|| true),
            },
        ];
        assert_eq!(reclaim_before(6, &jobs), 6);
        assert_eq!(reclaim_before(900, &jobs), 14);
        jobs.pop().unwrap().worker.join().unwrap();
        assert_eq!(reclaim_before(900, &jobs), 30);
        jobs.pop().unwrap().worker.join().unwrap();
        assert_eq!(reclaim_before(900, &jobs), 900);
    }
    #[test]
    fn manifest_excludes_open_segment() {
        let path = std::env::temp_dir().join(format!(
            "ddclip-{}-{}.list",
            std::process::id(),
            chrono::Local::now().timestamp_micros()
        ));
        write_list(&path, 10, 12).unwrap();
        let text = fs::read_to_string(&path).unwrap();
        fs::remove_file(path).unwrap();
        assert_eq!(
            text,
            "file 0000000010.ts\nduration 1.0\nfile 0000000011.ts\nduration 1.0\n"
        );
    }
}

#[cfg(test)]
mod consecutive_replays {
    use super::*;
    #[test]
    fn full_then_thirty_seconds_then_full() {
        let first = replay_start(0, 0, 120, 120)..120;
        let next = replay_start(28, first.end, 150, 120)..150;
        assert_eq!(first, 0..120);
        assert_eq!(next, 120..150);
        assert_eq!(replay_start(198, next.end, 320, 120), 200);
    }
    #[test]
    fn failed_export_and_manual_recording_do_not_reset_the_counter() {
        let mut cut = 30;
        for (end, ok, expected) in [
            (Some(50), false, 30),
            (None, true, 30),
            (Some(70), true, 70),
            (Some(55), true, 70),
        ] {
            let mut jobs = vec![Export {
                first: 30,
                replay_end: end,
                worker: thread::spawn(move || ok),
            }];
            while !jobs[0].worker.is_finished() {
                thread::yield_now()
            }
            finish_exports(&mut jobs, &mut cut);
            assert_eq!(cut, expected);
        }
    }
}
