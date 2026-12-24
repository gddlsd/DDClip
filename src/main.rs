#![windows_subsystem = "windows"]
mod audio;
mod engine;
mod media;
mod native;
use engine::Cmd;
use native::*;
use serde::{Deserialize, Serialize};
use serde_json::{json, Value};
use std::{
    fs,
    os::windows::process::CommandExt,
    path::{Path, PathBuf},
    process::{Command, Stdio},
    sync::{mpsc, Arc, Mutex, OnceLock},
    thread,
};
use tao::{
    dpi::{LogicalSize, PhysicalPosition, PhysicalSize},
    event::{Event, WindowEvent},
    event_loop::{ControlFlow, EventLoopBuilder},
    platform::windows::{IconExtWindows, WindowBuilderExtWindows, WindowExtWindows},
    window::{Icon, Window, WindowBuilder},
};
use wry::WebViewBuilder;
type Proxy = tao::event_loop::EventLoopProxy<Value>;
static PROXY: OnceLock<Proxy> = OnceLock::new();
fn send(p: &Proxy, v: Value) {
    let _ = p.send_event(v);
}
fn err(e: impl ToString) -> String {
    e.to_string()
}
fn home() -> PathBuf {
    std::env::current_exe()
        .unwrap()
        .parent()
        .unwrap()
        .to_owned()
}
fn test() -> bool {
    std::env::args().any(|a| a == "--smoke")
}
fn data() -> PathBuf {
    if test() {
        home().join("smoke")
    } else {
        PathBuf::from(std::env::var_os("LOCALAPPDATA").unwrap()).join("DDClipRust")
    }
}
fn ffmpeg() -> Command {
    let mut cmd = Command::new(home().join("ffmpeg.exe"));
    cmd.creation_flags(0x08000000)
        .args(["-hide_banner", "-loglevel", "error", "-nostdin", "-y"]);
    cmd
}
#[derive(Clone, Debug, Serialize, Deserialize)]
#[serde(default)]
struct Config {
    root: String,
    device: String,
    mic: bool,
    en: bool,
    bounds: [i32; 4],
    screen: usize,
    height: i32,
    seconds: u64,
    cap: u32,
    fps: u32,
    rate: u32,
    sound: bool,
    volume: u32,
    keys: [(u32, u32, String); 3],
    colors: [String; 5],
    font: String,
    position: usize,
    opacity: u32,
    muted: String,
    ink: String,
    shade: u32,
    panels: u32,
    textsize: u32,
    latin: String,
    cyr: String,
    includehud: bool,
    spin: bool,
    tone: String,
    wall: String,
    auto: bool,
    quiet: bool,
}
impl Default for Config {
    fn default() -> Self {
        Self {
            root: PathBuf::from(std::env::var_os("USERPROFILE").unwrap())
                .join("Videos/DDClips")
                .display()
                .to_string(),
            device: String::new(),
            mic: true,
            en: false,
            bounds: [0; 4],
            screen: 0,
            height: 0,
            seconds: 60,
            cap: 60,
            fps: 60,
            rate: 20,
            sound: true,
            volume: 60,
            keys: [
                (1, 121, "Alt+F10".into()),
                (1, 120, "Alt+F9".into()),
                (1, 90, "Alt+Z".into()),
            ],
            colors: ["#101011", "#1e1e1f", "#323233", "#c9827c", "#f3f0ed"].map(String::from),
            font: "erin-mono".into(),
            position: 0,
            opacity: 85,
            muted: "#b6b4b2".into(),
            ink: "#150f0e".into(),
            shade: 70,
            panels: 95,
            textsize: 100,
            latin: String::new(),
            cyr: String::new(),
            includehud: false,
            spin: true,
            tone: String::new(),
            wall: String::new(),
            auto: false,
            quiet: false,
        }
    }
}
impl Config {
    fn out(&self) -> u32 {
        if self.cap == 0 {
            self.fps
        } else {
            self.cap.min(self.fps)
        }
    }
    fn capture_key(&self) -> impl PartialEq {
        (
            self.screen,
            self.height,
            self.out(),
            self.cap,
            self.rate,
            self.mic,
            self.device.clone(),
            self.bounds,
        )
    }
    fn validate(&mut self, mon: &[[i32; 4]]) {
        if self.screen >= mon.len() {
            self.screen = 0
        }
        self.bounds = mon[self.screen];
        self.seconds = self.seconds.clamp(5, 600);
        self.rate = self.rate.clamp(2, 150);
        self.fps = self.fps.clamp(15, 240);
        self.height = self.height.clamp(0, 4320) & !1;
        self.opacity = self.opacity.min(100);
        self.position = self.position.min(8);
        self.volume = self.volume.min(100);
        if !matches!(self.cap, 0 | 30 | 60) {
            self.cap = 60
        }
    }
}
fn main() {
    fs::create_dir_all(data()).unwrap();
    std::panic::set_hook(Box::new(|e| {
        let _ = fs::write(data().join("panic.txt"), e.to_string());
    }));
    let smoke = test();
    if !smoke && !unique() {
        return;
    }
    if !home().join("ffmpeg.exe").is_file() {
        rfd::MessageDialog::new().set_title("DDClip").set_description("Распакуйте архив целиком. Не найден ffmpeg.exe.\nExtract all files. Missing ffmpeg.exe.").show();
        return;
    }
    let el = EventLoopBuilder::<Value>::with_user_event().build();
    let proxy = el.create_proxy();
    let _ = PROXY.set(proxy.clone());
    let win = WindowBuilder::new()
        .with_title("DDClip 0.29 Rust")
        .with_inner_size(LogicalSize::new(1090., 740.))
        .with_min_inner_size(LogicalSize::new(760., 530.))
        .with_window_icon(Icon::from_path(home().join("DDClip.ico"), None).ok())
        .with_visible(false)
        .build(&el)
        .unwrap();
    let mut monitors = win
        .available_monitors()
        .map(|m| {
            [
                m.position().x,
                m.position().y,
                m.size().width as i32,
                m.size().height as i32,
            ]
        })
        .collect::<Vec<_>>();
    if monitors.is_empty() {
        monitors.push([0, 0, 1920, 1080])
    }
    let config = data().join("settings.json");
    let mut c: Config = fs::read(&config)
        .ok()
        .and_then(|b| serde_json::from_slice(&b).ok())
        .unwrap_or_default();
    if c.colors == ["#101012", "#202023", "#363638", "#c9827c", "#f5f3ed"] {
        c.colors = Config::default().colors;
    }
    if smoke {
        c.root = data().join("clips").display().to_string();
        c.fps = 30;
        c.rate = 4;
        c.seconds = 5;
        c.sound = false
    }
    c.validate(&monitors);
    let panel = |w, h| {
        WindowBuilder::new()
            .with_inner_size(LogicalSize::new(w, h))
            .with_focused(false)
            .with_focusable(w == 404.)
            .with_decorations(false)
            .with_skip_taskbar(true)
            .with_always_on_top(true)
            .with_transparent(w == 404.)
            .with_undecorated_shadow(false)
            .with_visible(false)
            .build(&el)
            .unwrap()
    };
    let quick = panel(404., 580.);
    let hud = panel(46., 46.);
    let lib = media::Library::default();
    let mut ctx = wry::WebContext::new(Some(data().join("WebView")));
    let mut views = vec![];
    for (i, w) in [&win, &quick].iter().enumerate() {
        let p = proxy.clone();
        let files = lib.clone();
        let role = ["main", "quick"][i];
        let view = WebViewBuilder::new_with_web_context(&mut ctx)
            .with_transparent(i == 1)
            .with_background_color(if i == 1 {
                (0, 0, 0, 0)
            } else {
                (32, 32, 35, 255)
            })
            .with_url(format!("ddclip://localhost/{role}"))
            .with_new_window_req_handler(|_, _| wry::NewWindowResponse::Deny)
            .with_navigation_handler(|url| {
                url.starts_with("http://ddclip.localhost/")
                    || url.starts_with("ddclip://localhost/")
            })
            .with_asynchronous_custom_protocol("ddclip".into(), move |_, req, res| {
                let l = files.clone();
                thread::spawn(move || res.respond(media::route(req, l)));
            })
            .with_ipc_handler(move |req| {
                if let Ok(mut v) = serde_json::from_str::<Value>(req.body()) {
                    if v.is_object() {
                        v["window"] = json!(i);
                        send(&p, v)
                    }
                }
            })
            .build(*w)
            .unwrap_or_else(|e| {
                rfd::MessageDialog::new()
                    .set_title("DDClip · WebView2")
                    .set_description(e.to_string())
                    .show();
                std::process::exit(1)
            });
        views.push(view);
    }
    let mut visible = !smoke && !std::env::args().any(|v| v == "--tray");
    let mut dirty = true;
    let mut minimized = false;
    let mut side = false;
    let mut input = PanelInput::default();
    let mut floating = false;
    let mut slide = Slide::default();
    let mut icon = Hud::new();
    let mut key_errors = vec![];
    if !smoke {
        install(&win);
        key_errors = bind(&win, &c);
        place(&quick, &hud, c.includehud);
        icon.invalidate();
    }
    let check = smoke && std::env::args().any(|a| a == "--panel-check");
    if check {
        place(&quick, &hud, c.includehud);
        panel_check(&win, &quick, &hud);
    }
    let cursor_test = check && std::env::args().any(|a| a == "--cursor-check");
    let cinema_test = check && std::env::args().any(|a| a == "--cinema-check");
    win.set_visible(visible || cinema_test || cursor_test);
    if cursor_test {
        win.set_focus();
    }
    let (tx, rx) = mpsc::channel();
    let cfg = c.clone();
    let pp = proxy.clone();
    let mut worker = Some(thread::spawn(move || engine::run(cfg, rx, pp, smoke)));
    let mut status =
        json!({"event":"status","available":0,"manual":null,"live":false,"levels":[0,0]});
    let mut library = json!({"event":"files","items":[]});
    let mut ready = [false; 2];
    if smoke {
        let p = proxy.clone();
        thread::spawn(move || {
            thread::sleep(std::time::Duration::from_secs(18));
            send(&p, json!({"event":"quit"}));
        });
    }
    let mut cinema = Cinema::default();
    let mut smoke_stage = 0;
    let mut generation = 0u64;
    let pp = proxy.clone();
    let refresh = move |c: &Config, gen: u64| {
        let p = pp.clone();
        let root = c.root.clone();
        thread::spawn(move || media::scan(root, p, gen));
    };
    if visible || smoke {
        refresh(&c, generation);
        dirty = false;
    }
    let mut devices = audio::devices();
    let mut last_hud = (false, false);
    el.run(move |e, _, flow| {
        *flow = ControlFlow::Wait;
        let resize_player = || {
            let size = win.inner_size();
            if size.width > 0 && size.height > 0 {
                let _ = views[0].set_bounds(wry::Rect {
                    position: wry::dpi::PhysicalPosition::new(0,0).into(),
                    size: wry::dpi::PhysicalSize::new(size.width,size.height).into(),
                });
                let _ = views[0].evaluate_script("requestAnimationFrame(scheduleMask)");
            }
        };
        let emit = |i: usize, v: &Value| {
            let _ = views[i].evaluate_script(&format!("receive({v})"));
        };
        let mut update = false;
        let mut reload = false;
        match e {
Event::WindowEvent{event:WindowEvent::Resized(size),window_id,..} if window_id==win.id()&&visible=>{
resize_player();let now=size.width==0||size.height==0||win.is_minimized();if now!=minimized{minimized=now;icon.invalidate();emit(0,&json!({"event":"background","on":now}));if !now{emit(0,&status);if dirty{reload=true}else{emit(0,&library)}}}}
            Event::WindowEvent {
                event: WindowEvent::CloseRequested,
                window_id,
                ..
            } => {
                if window_id == win.id(){send(&proxy,json!({"event":"hide"}))}else if window_id==quick.id() && side{send(&proxy,json!({"event":"toggle"}))}
            }
            Event::UserEvent(v) => {
                let i = v["window"].as_u64().unwrap_or(0) as usize;
                let event = v["event"].as_str().unwrap_or("");
                if smoke {
                    log_smoke(event, &v);
                }
                if let Some(k)=v["binding"].as_u64().and_then(|n|n.checked_sub(1)).and_then(|n|c.keys.get(n as usize)){
emit(0,&json!({"event":"shortcut","key":k.2}));}
match event {
                    "ready" => {
                        ready[i] = true;
                        update = true;
                        emit(i, &status);
                        if i==1&&side {emit(1,&json!({"event":"slide","on":true}));emit(1,&json!({"event":"files","items":library["items"].as_array().unwrap().iter().take(3).collect::<Vec<_>>()}));}if i==0&&!visible&&!smoke {emit(0,&json!({"event":"background","on":true}));}if i == 0 && (visible || smoke) {
                            emit(i, &library);
                        }
                    }
                    "status" => {
                        status = v.clone();
                        for (j, on) in [(visible&&!minimized)||smoke, side].iter().enumerate() {
                            if *on && ready[j] {
                                emit(j, &v)
                            }
                        }
                        let h = (v["live"] == true, !v["manual"].is_null());
                        if h != last_hud {
                            icon.invalidate();last_hud = h;
                        }
                        if smoke {
                            let n = v["available"].as_u64().unwrap_or_default();
                            if smoke_stage == 0 && n >= 1 {
                                let _ = tx.send(Cmd::Record(input.title(&quick)));
                                smoke_stage = 1
                            } else if smoke_stage == 1 && n >= 4 {
                                let _ = tx.send(Cmd::Save(input.title(&quick)));
                                smoke_stage = 2
                            } else if smoke_stage==2 && n==0 {smoke_stage=3
} else if smoke_stage==3 && n==2{let _=tx.send(Cmd::Save(String::new()));smoke_stage=4
} else if smoke_stage==4 && n==0{
                                let _ = tx.send(Cmd::Record(input.title(&quick)));
                                smoke_stage = 5
                            }
                        }
                    }
                    "save" => {
                        let _ = tx.send(Cmd::Save(input.title(&quick)));
                    }
                    "record" => {
                        let _ = tx.send(Cmd::Record(input.title(&quick)));
                    }
                    "quit" => {input.leave(&quick,true);cinema.clear();
                        for file in ["player.m4a", "player.id"] {
                            let _ = fs::remove_file(data().join(file));
                        }
                        let _ = tx.send(Cmd::Quit);
                        if let Some(h) = worker.take() {
                            let _ = h.join();
                        }
                        if !smoke {
                            uninstall(&win);
                        }
                        *flow = ControlFlow::Exit;
                    }
                    "hide" => {
                        emit(0, &json!({"event":"stop"}));
                        cinema.set(&win,false);visible = false;emit(0,&json!({"event":"background","on":true}));
                        win.set_visible(false);
                        if !smoke {
                            place(&quick,&hud,c.includehud);icon.invalidate();
                        }
                    }
                    "show" | "play" => {
                        emit(1, &json!({"event":"stop"}));
                        input.leave(&quick,false);side = false;floating=false;
                        slide.hide(&quick);
                        visible = true;minimized=false;emit(0,&json!({"event":"background","on":false}));
                        win.set_visible(true);
                        win.set_minimized(false);
                        win.set_focus();
                        emit(1, &json!({"event":"slide","on":false}));
                        emit(0, &status);
                        emit(0, &v);
                        reload = true;
                        place(&quick,&hud,c.includehud);icon.invalidate();
                    }
                    "toggle" => {
                        side = !side;
if !smoke||cursor_test {if side{input.remember(&quick)}else{input.leave(&quick,true)}}
if floating{floating=false;slide.hide(&quick);quick_bounds(&quick,&c,false,false);}
else{slide.toggle(&quick,&c,side);}
                        if side {
 if (!smoke||cursor_test)&&input.enter(&quick){let _=views[1].focus();}
 if dirty{reload=true;}
 emit(1, &status);
                            emit(1,&json!({"event":"files","items":library["items"].as_array().unwrap().iter().take(3).collect::<Vec<_>>()}));
                        }
                        emit(1, &json!({"event":"slide","on":side}));
                    }
                    "floating" if i==1&&side=>{floating=v["on"]==true;slide=Slide::default();quick_bounds(&quick,&c,floating,true);},
"expand" if i==0 => {cinema.set(&win,v["on"]==true);resize_player();},"mask" if i==0=>cinema.mask(&win,&v),
                    "refresh" => reload = true,
                    "devices" => {
                        devices = audio::devices();
                        update = true;
                    }
                    "files" => {
                        if v["generation"] == generation {
                            media::set_paths(&lib, &v);
                            library = json!({"event":"files","items":v["items"]});
                            if visible&&!minimized || smoke {
                                emit(0, &library);
                            }
                            if side{emit(1,&json!({"event":"files","items":library["items"].as_array().unwrap().iter().take(3).collect::<Vec<_>>()}));}
                        }
                    }
                    "exported" => {
                        emit(0, &v);
                        if v["ok"] == true { reload = true; }
                    }
                    "saved" | "error" | "empty" => {
                        emit(0, &v);
                        if side{emit(1, &v);}
                        if event == "saved" && v["ok"] == true {
                            reload = true;
                            if !smoke {
                                icon.saved();notify(&win, &v, &c);
                            }
                        }
                    }
                    "settings" | "pick" => {
                        let mut next = c.clone();
                        if event == "pick" {
                            if let Some(path) = choose(&v) {
                                match v["field"].as_str() {
                                    Some("root") => next.root = path,
                                    Some("tone") => next.tone = path,
                                    Some("wall") => next.wall = path,
Some("custom")=>{next.latin=path.clone();next.cyr=path;},
Some("latin")=>next.latin=path,Some("cyr")=>next.cyr=path,
                                    _ => {}
                                }
                            }
                        } else if let Ok(mut n) = serde_json::from_value::<Config>(v["config"].clone())
                        {
                            n.root = c.root.clone();if !n.latin.is_empty(){n.latin=c.latin.clone()}if !n.cyr.is_empty(){n.cyr=c.cyr.clone()}
                            if !n.tone.is_empty() {
                                n.tone = c.tone.clone()
                            }
                            if !n.wall.is_empty() {
                                n.wall = c.wall.clone()
                            }
                            next = n;
                        }
                        next.validate(&monitors);
                        if !status["manual"].is_null() && next.capture_key() != c.capture_key() {
                            emit(0, &json!({"event":"error","msg":"Stop recording first"}));
                        } else if !smoke {
                            if next.auto != c.auto && !startup(next.auto) {
                                next.auto = c.auto;
                                emit(0, &json!({"event":"error","msg":"Windows startup error"}));
                            }
                            if next.keys != c.keys {
                                key_errors = bind(&win, &next);
                            }
                            reload = c.root != next.root;
                            c = next;
                            let _ = tx.send(Cmd::Config(c.clone()));
                            if let Err(e) = fs::write(&config, serde_json::to_vec_pretty(&c).unwrap()) {
                                emit(0, &json!({"event":"error","msg":e.to_string()}));
                            }
                            place(&quick,&hud,c.includehud);icon.invalidate();
                        }
                        update = true;
                    }
                    "bug" => mail(&c),
                    "uiError" => {
                        use std::io::Write;
                        if let Ok(mut f) = fs::OpenOptions::new()
                            .append(true)
                            .create(true)
                            .open(data().join("ui.log"))
                        {
                            let _ = writeln!(f, "{} {v}", chrono::Local::now());
                        }
                    }
                    "logs" => {
                        let _ = Command::new("explorer.exe").arg(data()).spawn();
                    }
                    "folder" => {
                        let _ = fs::create_dir_all(&c.root);
                        let _ = Command::new("explorer.exe").arg(&c.root).spawn();
                    }
                    "trim" | "rename" | "delete" | "reveal" => media::action(&v, &lib, &proxy, c.en),
                    _ => {}
                }
            }
            _ => {}
        }
        if update {
            let init = json!({"event":"init","config":c,"monitors":monitors,"devices":devices,"errors":key_errors,"smoke":smoke,"cinemaTest":cinema_test,"free":disk_free(&c.root)});
            for j in 0..2 {
                if ready[j] {
                    emit(j, &init)
                }
            }
        }
        if (!smoke || check) && !matches!(*flow, ControlFlow::ExitWithCode(_)) {
            let a = slide.frame(&quick);
            let b = icon.frame(&hud, &c, visible&&!minimized, last_hud);
            if let Some(deadline) = a.into_iter().chain(b).min() {
                *flow = ControlFlow::WaitUntil(deadline);
            }
        }
        if reload {
 generation+=1;dirty=!smoke&&!side&&(!visible||minimized);
 if !dirty{refresh(&c,generation);}
        }
    });
}

fn log_smoke(event: &str, v: &Value) {
    use std::io::Write;
    let mut log = fs::OpenOptions::new()
        .create(true)
        .append(true)
        .open(data().join("test.log"))
        .unwrap();
    let value = if event == "files" {
        json!(v["items"].as_array().unwrap().len())
    } else {
        v.clone()
    };
    let _ = writeln!(log, "{event} {value}");
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn fps_caps() {
        let mut c = Config {
            fps: 144,
            ..Config::default()
        };
        assert_eq!(c.out(), 60);
        c.cap = 30;
        assert_eq!(c.out(), 30);
        c.fps = 24;
        assert_eq!(c.out(), 24);
        c.cap = 0;
        c.fps = 144;
        assert_eq!(c.out(), 144);
    }
    #[test]
    fn theme_does_not_reset_buffer() {
        let a = Config::default();
        let mut b = a.clone();
        b.en = true;
        b.volume = 10;
        b.opacity = 0;
        b.seconds = 180;
        assert!(a.capture_key() == b.capture_key());
        b.height = 720;
        assert!(a.capture_key() != b.capture_key());
    }
    #[test]
    fn removed_screen() {
        let mut c = Config {
            screen: 3,
            seconds: 0,
            ..Config::default()
        };
        c.validate(&[[0, 0, 2560, 1080]]);
        assert_eq!(c.screen, 0);
        assert_eq!(c.bounds[2], 2560);
        assert!(c.seconds > 0);
    }
}
