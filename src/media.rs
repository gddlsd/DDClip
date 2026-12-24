use crate::*;
use std::{
    collections::HashMap,
    hash::{DefaultHasher, Hash, Hasher},
    io::{Read, Seek, SeekFrom},
};
use wry::http::{Request, Response};
pub type Library = Arc<Mutex<HashMap<String, PathBuf>>>;
pub fn scan(root: String, p: Proxy, generation: u64) {
    let mut items = vec![];
    let mut paths = HashMap::new();
    let mut dirs = vec![PathBuf::from(&root)];
    while let Some(dir) = dirs.pop() {
        for entry in fs::read_dir(&dir).into_iter().flatten().flatten() {
            let path = entry.path();
            let Ok(meta) = entry.metadata() else { continue };
            use std::os::windows::fs::MetadataExt;
            if meta.file_attributes() & 0x400 != 0 {
                continue;
            }
            if meta.is_dir() {
                dirs.push(path);
                continue;
            }
            if !path
                .extension()
                .is_some_and(|s| s.eq_ignore_ascii_case("mp4"))
            {
                continue;
            }
            let time = meta.modified().unwrap_or(std::time::UNIX_EPOCH);
            let mut hash = DefaultHasher::new();
            path.hash(&mut hash);
            time.hash(&mut hash);
            let id = format!("{:x}", hash.finish());
            items.push(json!({"id":id,"name":path.file_stem().unwrap_or_default().to_string_lossy(),"game":dir.file_name().unwrap_or_default().to_string_lossy(),"size":meta.len(),"time":time.duration_since(std::time::UNIX_EPOCH).unwrap_or_default().as_millis()}));
            paths.insert(id, path);
        }
    }
    items.sort_by_key(|i| std::cmp::Reverse(i["time"].as_u64()));
    send(
        &p,
        json!({"event":"files","items":items,"paths":paths,"generation":generation}),
    )
}
pub fn set_paths(lib: &Library, v: &Value) {
    *lib.lock().unwrap() = serde_json::from_value(v["paths"].clone()).unwrap_or_default();
}
fn response(mime: &str, data: Vec<u8>) -> Response<Vec<u8>> {
    Response::builder()
        .header("Content-Type", mime)
        .header("X-Content-Type-Options", "nosniff")
        .body(data)
        .unwrap()
}
fn missing() -> Response<Vec<u8>> {
    Response::builder().status(404).body(vec![]).unwrap()
}
fn stream(req: &Request<Vec<u8>>, path: &Path) -> std::io::Result<Response<Vec<u8>>> {
    let mut f = fs::File::open(path)?;
    let size = f.metadata()?.len();
    let range = req
        .headers()
        .get("range")
        .and_then(|v| v.to_str().ok())
        .and_then(|s| s.strip_prefix("bytes="))
        .and_then(|s| s.split_once('-'));
    let (start, end) = range.unwrap_or(("0", ""));
    let start = start.parse::<u64>().unwrap_or_default();
    let end = end
        .parse::<u64>()
        .unwrap_or(u64::MAX)
        .min(size.saturating_sub(1))
        .min(start.saturating_add(4_194_303));
    if start >= size || start > end {
        return Ok(Response::builder()
            .status(416)
            .header("Content-Range", format!("bytes */{size}"))
            .body(vec![])
            .unwrap());
    }
    f.seek(SeekFrom::Start(start))?;
    let mut bytes = vec![0; (end - start + 1) as usize];
    f.read_exact(&mut bytes)?;
    let mut b = Response::builder()
        .header("Accept-Ranges", "bytes")
        .header("Content-Type", "video/mp4")
        .header("Content-Length", bytes.len());
    if range.is_some() || end + 1 < size {
        b = b
            .status(206)
            .header("Content-Range", format!("bytes {start}-{end}/{size}"))
    }
    Ok(b.body(bytes).unwrap())
}
pub fn route(req: Request<Vec<u8>>, lib: Library) -> Response<Vec<u8>> {
    let url = req.uri().path().trim_start_matches('/');
    match url {
        "main" | "quick" | "hud" => {
            return response(
                "text/html; charset=utf-8",
                include_bytes!("ui.html").to_vec(),
            )
        }
        "logo" => {
            return response(
                "image/png",
                fs::read(home().join("logo.png")).unwrap_or_default(),
            )
        }
        "latin" | "cyr" => {
            let c: Config = fs::read(data().join("settings.json"))
                .ok()
                .and_then(|b| serde_json::from_slice(&b).ok())
                .unwrap_or_default();
            let path = PathBuf::from(if url == "latin" { c.latin } else { c.cyr });
            match path
                .extension()
                .unwrap_or_default()
                .to_string_lossy()
                .to_lowercase()
                .as_str()
            {
                "ttf" | "otf" => return response("font/ttf", fs::read(path).unwrap_or_default()),
                _ => return missing(),
            }
        }
        "wall" | "tone" => {
            let c: Config = fs::read(data().join("settings.json"))
                .ok()
                .and_then(|b| serde_json::from_slice(&b).ok())
                .unwrap_or_default();
            let path = if url == "wall" {
                PathBuf::from(c.wall)
            } else if c.tone.is_empty() {
                home().join("lichess-beep.wav")
            } else {
                PathBuf::from(c.tone)
            };
            let mime = match path
                .extension()
                .unwrap_or_default()
                .to_string_lossy()
                .to_ascii_lowercase()
                .as_str()
            {
                "jpg" | "jpeg" => "image/jpeg",
                "png" => "image/png",
                "webp" => "image/webp",
                "mp3" => "audio/mpeg",
                "m4a" => "audio/mp4",
                "ogg" => "audio/ogg",
                "wav" => "audio/wav",
                _ => return missing(),
            };
            return response(mime, fs::read(path).unwrap_or_default());
        }
        _ => {}
    }
    let Some((kind, id)) = url.split_once('/') else {
        return missing();
    };
    if kind == "font" && id.chars().all(|c| c.is_ascii_alphanumeric() || c == '-') {
        let name = format!("{id}.ttf");
        return response(
            "font/ttf",
            fs::read(home().join(&name))
                .or_else(|_| fs::read(home().join("Fonts").join(name)))
                .unwrap_or_default(),
        );
    }
    let Some(path) = lib.lock().unwrap().get(id).cloned() else {
        return missing();
    };
    match kind {
        "video" => stream(&req, &path).unwrap_or_else(|_| missing()),
        "mic" => {
            static MIC_LOCK: Mutex<()> = Mutex::new(());
            let _guard = MIC_LOCK.lock().unwrap();
            let tmp = data().join("player.m4a");
            let key = data().join("player.id");
            if !tmp.exists() || fs::read_to_string(&key).unwrap_or_default() != id {
                let _ = fs::remove_file(&key);
                if !ffmpeg()
                    .arg("-i")
                    .arg(path)
                    .args(["-map", "0:a:1", "-c", "copy", "-movflags", "+faststart"])
                    .arg(&tmp)
                    .status()
                    .is_ok_and(|s| s.success())
                {
                    return missing();
                }
                let _ = fs::write(key, id);
            }
            let Ok(mut r) = stream(&req, &tmp) else {
                return missing();
            };
            r.headers_mut()
                .insert("Content-Type", "audio/mp4".parse().unwrap());
            r
        }
        "thumb" => {
            static CACHE: Mutex<ThumbCache> = Mutex::new(ThumbCache::new());
            let mut cache = CACHE.lock().unwrap();
            if let Some(bytes) = cache.get(id) {
                return response("image/jpeg", bytes);
            }
            let mut cmd = ffmpeg();
            cmd.creation_flags(0x08000000 | 0x00004000);
            cmd.args(["-threads", "2", "-i"]).arg(path);
            cmd.args([
                "-frames:v",
                "1",
                "-vf",
                "scale=400:-2",
                "-threads",
                "1",
                "-f",
                "image2pipe",
                "-c:v",
                "mjpeg",
                "pipe:1",
            ]);
            let mime = "image/jpeg";
            match cmd.output() {
                Ok(o) if o.status.success() => {
                    cache.put(id, &o.stdout);
                    response(mime, o.stdout)
                }
                _ => missing(),
            }
        }
        _ => missing(),
    }
}
// Read stream headers only. Exports can themselves be opened in the editor.
fn audio_layout(path: &Path) -> Option<Vec<bool>> {
    let output = ffmpeg()
        .arg("-i")
        .arg(path)
        .args([
            "-map", "0:v:0", "-map", "0:a?", "-c", "copy", "-t", "0", "-f", "framecrc", "-",
        ])
        .output()
        .ok()?;
    if !output.status.success() {
        return None;
    }
    let headers = String::from_utf8_lossy(&output.stdout);
    let tracks: Vec<_> = headers
        .lines()
        .filter(|s| s.starts_with("#media_type ") && s.ends_with(": audio"))
        .take(2)
        .enumerate()
        .map(|(i, _)| headers.contains(&format!("#channel_layout_name {}: mono", i + 1)))
        .collect();
    Some(tracks)
}

fn mix_filter(mono: &[bool], gains: [u64; 2]) -> String {
    let mut graph = String::new();
    for (i, &single) in mono.iter().enumerate() {
        // Web Audio sends a mono mic at unity to both speakers.
        let stereo = if single {
            "pan=stereo|c0=c0|c1=c0"
        } else {
            "aformat=channel_layouts=stereo"
        };
        graph.push_str(&format!(
            "[0:a:{i}]{stereo},volume={}[a{i}];",
            gains[i] as f64 / 100.
        ));
    }
    graph.push_str(match mono.len() {
        0 => "anullsrc=r=48000:cl=stereo,",
        1 => "[a0]",
        _ => "[a0][a1]amix=inputs=2:duration=longest:normalize=0,",
    });
    // Keep quiet mixes quiet and compensate for the limiter's lookahead.
    graph.push_str("apad,alimiter=limit=0.97:level=false:latency=true[mix]");
    graph
}

fn mix_parameters(v: &Value) -> Option<(f64, f64, [u64; 2])> {
    let start = v["from"].as_f64()?;
    let end = v["to"].as_f64()?;
    let gains = serde_json::from_value::<[u64; 2]>(v["gains"].clone()).ok()?;
    if start < 0. || end <= start || gains.iter().any(|&g| g > 200) {
        return None;
    }
    Some((start, end, gains))
}

fn export_clip(path: &Path, v: &Value) -> Option<PathBuf> {
    let (start, end, gains) = mix_parameters(v)?;
    let mono = audio_layout(path)?;
    let graph = mix_filter(&mono, gains);
    let dest = path.with_file_name(format!(
        "{} - Mix {}.mp4",
        path.file_stem()?.to_string_lossy(),
        chrono::Local::now().format("%H%M%S-%3f")
    ));
    let temp = dest.with_extension("part");
    if dest.exists() || temp.exists() {
        return None;
    }
    let mut cmd = ffmpeg();
    cmd.creation_flags(0x08000000 | 0x00004000)
        .args(["-ss", &start.to_string(), "-i"])
        .arg(path)
        .args([
            "-t",
            &(end - start).to_string(),
            "-filter_complex",
            &graph,
            "-map",
            "0:v:0",
            "-map",
            "[mix]",
        ]);
    if start == 0. && v["whole"] == true {
        cmd.args(["-c:v", "copy"]);
    } else {
        cmd.args(["-c:v", "h264_nvenc", "-cq", "19"]);
    }
    let result = cmd
        .args([
            "-c:a",
            "aac",
            "-b:a",
            "192k",
            "-ar",
            "48000",
            "-ac",
            "2",
            "-disposition:a:0",
            "default",
            "-movflags",
            "+faststart",
            "-f",
            "mp4",
        ])
        .arg(&temp)
        .status();
    if !result.is_ok_and(|s| s.success()) || dest.exists() || fs::rename(&temp, &dest).is_err() {
        let _ = fs::remove_file(temp);
        return None;
    }
    Some(dest)
}

pub fn action(v: &Value, lib: &Library, proxy: &Proxy, en: bool) {
    let reveal_error = if en {
        "Cannot show this clip in Explorer. Check the file and drive."
    } else {
        "Не удалось показать клип в Проводнике. Проверь файл и доступ к диску."
    };
    let Some(path) = lib
        .lock()
        .unwrap()
        .get(v["id"].as_str().unwrap_or(""))
        .cloned()
    else {
        if v["event"] == "trim" {
            send(proxy, json!({"event":"exported","ok":false}));
        } else if v["event"] == "reveal" {
            send(proxy, json!({"event":"error","msg":reveal_error}));
            send(proxy, json!({"event":"refresh"}));
        }
        return;
    };
    let v = v.clone();
    let p = proxy.clone();
    thread::spawn(move || {
        let fail = |msg: &str| send(&p, json!({"event":"error","msg":msg}));
        match v["event"].as_str().unwrap() {
            "reveal" => {
                if !reveal_clip(&path) {
                    fail(reveal_error);
                    send(&p, json!({"event":"refresh"}));
                }
                return;
            }
            "delete" => {
                if !recycle(&path) {
                    return fail("Delete failed");
                }
            }
            "rename" => {
                let name = v["name"]
                    .as_str()
                    .unwrap_or("")
                    .trim()
                    .trim_end_matches('.');
                if name.is_empty()
                    || name.contains(['\\', '/', ':', '?', '*', '"', '<', '>', '|'])
                    || name.chars().any(|c| c.is_control())
                {
                    return fail("Invalid file name");
                }
                let dest = path.with_file_name(format!("{name}.mp4"));
                if dest.exists() {
                    return fail("File already exists");
                }
                if let Err(e) = fs::rename(&path, dest) {
                    return fail(&e.to_string());
                }
            }
            "trim" => {
                let dest = export_clip(&path, &v);
                let name = dest
                    .as_ref()
                    .and_then(|d| d.file_name())
                    .map(|n| n.to_string_lossy());
                send(
                    &p,
                    json!({"event":"exported","ok":dest.is_some(),"name":name}),
                );
                return;
            }
            _ => return,
        }
        send(&p, json!({"event":"refresh"}))
    });
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn mix_validation() {
        assert_eq!(
            mix_parameters(&json!({"from":0,"to":1,"gains":[0,200]})),
            Some((0., 1., [0, 200]))
        );
        for request in [
            json!({"from":2,"to":1,"gains":[100,100]}),
            json!({"from":0,"to":1,"gains":[100,201]}),
            json!({"from":0,"to":1,"gains":[-1,100]}),
        ] {
            assert!(mix_parameters(&request).is_none());
        }
        assert!(!mix_filter(&[false], [150, 100]).contains("0:a:1"));
    }

    #[test]
    #[ignore = "Requires bundled ffmpeg.exe next to test executable and NVENC"]
    fn editor_audio() {
        let dir = std::env::temp_dir().join(format!(
            "ddclip-mix-{}-{}",
            std::process::id(),
            chrono::Local::now().timestamp_millis()
        ));
        fs::create_dir(&dir).unwrap();
        let input = dir.join("source.mp4");
        assert!(ffmpeg()
            .args([
                "-f",
                "lavfi",
                "-i",
                "color=size=320x180:rate=30:duration=2",
                "-f",
                "lavfi",
                "-i",
                "sine=frequency=440:sample_rate=48000:duration=2",
                "-f",
                "lavfi",
                "-i",
                "sine=frequency=880:sample_rate=48000:duration=2",
                "-filter_complex",
                "[1:a]pan=stereo|c0=c0|c1=c0[pc]",
                "-map",
                "0:v",
                "-map",
                "[pc]",
                "-map",
                "2:a",
                "-c:v",
                "libx264",
                "-c:a",
                "aac",
                "-b:a",
                "192k"
            ])
            .arg(&input)
            .status()
            .unwrap()
            .success());
        assert_eq!(audio_layout(&input), Some(vec![false, true]));
        let original = fs::read(&input).unwrap();
        // Measure the amplitude of each tone in both speakers, away from AAC boundaries.
        let check = |file: &Path, gains: [f64; 2]| {
            assert_eq!(audio_layout(file), Some(vec![false]));
            let audio = ffmpeg()
                .arg("-i")
                .arg(file)
                .args([
                    "-ss", "0.2", "-t", "0.5", "-map", "0:a:0", "-f", "f32le", "-",
                ])
                .output()
                .unwrap();
            assert!(audio.status.success());
            assert_eq!(audio.stdout.len(), 24000 * 8);
            for ch in [0, 4] {
                for (freq, level) in [440., 880.].into_iter().zip(gains) {
                    let (mut x, mut y) = (0., 0.);
                    for (n, pair) in audio.stdout.chunks_exact(8).enumerate() {
                        let sample =
                            f32::from_le_bytes(pair[ch..ch + 4].try_into().unwrap()) as f64;
                        let angle = std::f64::consts::TAU * freq * n as f64 / 48000.;
                        x += sample * angle.cos();
                        y += sample * angle.sin();
                    }
                    let amp = x.hypot(y) / 12000.;
                    assert!(
                        (amp - 0.125 * level).abs() < 0.009,
                        "{freq} Hz amplitude {amp}, gain {level}"
                    );
                }
            }
        };
        let mixed = export_clip(&input, &json!({"from":0.25,"to":1.25,"gains":[50,150]})).unwrap();
        check(&mixed, [0.5, 1.5]);
        let edited = export_clip(
            &mixed,
            &json!({"from":0,"to":1,"whole":true,"gains":[50,100]}),
        )
        .unwrap();
        check(&edited, [0.25, 0.75]);
        let muted = export_clip(
            &input,
            &json!({"from":0,"to":2,"whole":true,"gains":[200,0]}),
        )
        .unwrap();
        check(&muted, [2., 0.]);
        assert_eq!(fs::read(&input).unwrap(), original);
        for path in [input, mixed, edited, muted] {
            fs::remove_file(path).unwrap();
        }
        fs::remove_dir(dir).unwrap();
    }
    #[test]
    fn range_for_seeking() {
        let r = Request::builder()
            .header("Range", "bytes=2-5")
            .body(Vec::new())
            .unwrap();
        let v = stream(&r, Path::new("Cargo.toml")).unwrap();
        assert_eq!(v.status(), 206);
        assert_eq!(v.body(), &fs::read("Cargo.toml").unwrap()[2..6]);
        let r = Request::builder()
            .header("Range", "bytes=9999999-")
            .body(Vec::new())
            .unwrap();
        assert_eq!(stream(&r, Path::new("Cargo.toml")).unwrap().status(), 416);
    }
}

// Serialize thumbnail misses so two WebViews never decode the same clip in parallel.
// Clip identifiers include modification time. The cache is RAM-only.
struct ThumbCache {
    entries: std::collections::VecDeque<(String, Vec<u8>)>,
    bytes: usize,
}
impl ThumbCache {
    const LIMIT: usize = 8 * 1024 * 1024;
    const fn new() -> Self {
        Self {
            entries: std::collections::VecDeque::new(),
            bytes: 0,
        }
    }
    fn get(&mut self, id: &str) -> Option<Vec<u8>> {
        let idx = self.entries.iter().position(|(key, _)| key == id)?;
        let entry = self.entries.remove(idx)?;
        let result = entry.1.clone();
        self.entries.push_front(entry);
        Some(result)
    }
    fn put(&mut self, id: &str, b: &[u8]) {
        if b.is_empty() || b.len() > Self::LIMIT {
            return;
        }
        while self.bytes + b.len() > Self::LIMIT || self.entries.len() >= 64 {
            if let Some((_, old)) = self.entries.pop_back() {
                self.bytes -= old.len();
            }
        }
        self.entries.push_front((id.into(), b.to_vec()));
        self.bytes += b.len();
    }
}
#[cfg(test)]
mod cache_tests {
    use super::*;
    #[test]
    fn bounded() {
        let mut c = ThumbCache::new();
        for i in 0..64 {
            c.put(&i.to_string(), &[3; 16]);
        }
        assert!(c.get("0").is_some());
        c.put("new", &[1, 2, 3]);
        assert!(c.get("1").is_none());
        c.put("big", &vec![0; ThumbCache::LIMIT]);
        assert_eq!(c.entries.len(), 1);
        assert_eq!(c.bytes, ThumbCache::LIMIT);
    }
    #[test]
    #[ignore = "Set DDCLIP_FIXTURES to a folder containing six test MP4s and place ffmpeg.exe next to the test binary"]
    fn gallery() {
        let lib = Library::default();
        let dir = std::env::var_os("DDCLIP_FIXTURES").unwrap();
        for (i, path) in fs::read_dir(dir)
            .unwrap()
            .flatten()
            .map(|e| e.path())
            .filter(|p| p.extension().is_some_and(|s| s == "mp4"))
            .take(6)
            .enumerate()
        {
            lib.lock().unwrap().insert(i.to_string(), path);
        }
        assert_eq!(lib.lock().unwrap().len(), 6);
        for round in 0..4 {
            let now = std::time::Instant::now();
            let mut bytes = 0;
            for i in 0..6 {
                let response = route(
                    Request::builder()
                        .uri(format!("/thumb/{i}"))
                        .body(vec![])
                        .unwrap(),
                    lib.clone(),
                );
                assert_eq!(response.status(), 200);
                bytes += response.body().len();
            }
            println!("gallery {round}: {:?} {bytes} bytes", now.elapsed());
        }
    }
}
