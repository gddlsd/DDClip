use crate::*;
use cpal::{traits::*, SampleFormat, Stream};
use std::{
    collections::VecDeque,
    io::Write,
    process::ChildStdin,
    sync::{
        atomic::{AtomicBool, Ordering},
        Arc, Mutex,
    },
    thread,
    time::{Duration, Instant},
};
type Queue = Arc<Mutex<VecDeque<[f32; 2]>>>;
pub fn devices() -> Vec<String> {
    cpal::default_host()
        .input_devices()
        .map(|d| d.filter_map(|v| v.name().ok()).collect())
        .unwrap_or_default()
}
struct Feed {
    q: Queue,
    stream: Option<Stream>,
    name: String,
    failed: Arc<AtomicBool>,
}
impl Feed {
    fn new() -> Self {
        Self {
            q: Default::default(),
            stream: None,
            name: String::new(),
            failed: Default::default(),
        }
    }
    fn sync(&mut self, render: bool, c: &Config) {
        let host = cpal::default_host();
        let device = if render {
            host.default_output_device()
        } else if !c.mic {
            None
        } else if c.device.is_empty() {
            host.default_input_device()
        } else {
            host.input_devices()
                .ok()
                .and_then(|mut d| d.find(|v| v.name().ok().as_ref() == Some(&c.device)))
        };
        let name = device
            .as_ref()
            .and_then(|v| v.name().ok())
            .unwrap_or_default();
        if self.stream.is_some() && self.name == name && !self.failed.load(Ordering::Relaxed) {
            return;
        }
        self.stream = None;
        let Some(dev) = device else { return };
        let Ok(fmt) = (if render {
            dev.default_output_config()
        } else {
            dev.default_input_config()
        }) else {
            return;
        };
        let cfg = fmt.config();
        let ch = cfg.channels as usize;
        let rate = cfg.sample_rate.0 as u64;
        let q: Queue = Default::default();
        self.q = q.clone();
        self.name = name;
        self.failed = Default::default();
        let error = self.failed.clone();
        let mut phase = 0u64;
        let stream = dev.build_input_stream_raw(
            &cfg,
            fmt.sample_format(),
            move |data, _| {
                let mut buf = q.lock().unwrap();
                let mut push = |l: f32, r: f32| {
                    phase += 48000;
                    while phase >= rate {
                        phase -= rate;
                        if buf.len() >= 9600 {
                            buf.pop_front();
                        }
                        buf.push_back([l, r]);
                    }
                };
                match data.sample_format() {
                    SampleFormat::F32 => {
                        for a in data.as_slice::<f32>().unwrap().chunks_exact(ch) {
                            push(a[0], a[1.min(ch - 1)])
                        }
                    }
                    SampleFormat::I16 => {
                        for a in data.as_slice::<i16>().unwrap().chunks_exact(ch) {
                            push(a[0] as f32 / 32768., a[1.min(ch - 1)] as f32 / 32768.)
                        }
                    }
                    SampleFormat::I32 => {
                        for a in data.as_slice::<i32>().unwrap().chunks_exact(ch) {
                            push(
                                a[0] as f32 / 2147483648.,
                                a[1.min(ch - 1)] as f32 / 2147483648.,
                            )
                        }
                    }
                    _ => {}
                }
            },
            move |_| error.store(true, Ordering::Relaxed),
            None,
        );
        if let Ok(s) = stream {
            if s.play().is_ok() {
                self.stream = Some(s);
            }
        }
    }
}
pub fn start(
    mut pipe: ChildStdin,
    c: Config,
    stop: Arc<AtomicBool>,
    levels: Arc<Mutex<[f32; 2]>>,
    synthetic: bool,
) {
    thread::spawn(move || {
        let (mut pc, mut mic) = (Feed::new(), Feed::new());
        let mut bytes = Vec::with_capacity(11520);
        let mut next = Instant::now() + Duration::from_millis(100);
        for tick in 0u64.. {
            if stop.load(Ordering::Relaxed) {
                break;
            }
            if tick % 100 == 0 && !synthetic {
                pc.sync(true, &c);
                mic.sync(false, &c);
            }
            thread::sleep(next.saturating_duration_since(Instant::now()));
            next += Duration::from_millis(20);
            let mut peak = [0f32; 2];
            bytes.clear();
            {
                let mut p = pc.q.lock().unwrap();
                let mut m = mic.q.lock().unwrap();
                for i in 0..960 {
                    let [mut l, mut r] = p.pop_front().unwrap_or_default();
                    let [x, y] = m.pop_front().unwrap_or_default();
                    let mut v = (x + y) * 0.5;
                    if synthetic {
                        l = (i as f32 * std::f32::consts::TAU / 96.).sin() * 0.1;
                        r = l;
                        v = (i as f32 * std::f32::consts::TAU / 48.).sin() * 0.1
                    }
                    peak[0] = peak[0].max(l.abs()).max(r.abs());
                    peak[1] = peak[1].max(v.abs());
                    for f in [l, r, v] {
                        bytes.extend_from_slice(&f.to_le_bytes());
                    }
                }
            }
            *levels.lock().unwrap() = peak;
            if pipe.write_all(&bytes).is_err() {
                break;
            }
        }
    });
}
