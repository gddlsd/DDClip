use crate::*;
use std::ptr::{null, null_mut};
use windows_sys::Win32::{
    Foundation::*,
    Graphics::Gdi::*,
    System::Threading::*,
    UI::{Input::KeyboardAndMouse::*, Shell::*, WindowsAndMessaging::*},
};
fn wide(s: &str) -> Vec<u16> {
    s.encode_utf16().chain([0]).collect()
}
fn hwnd(w: &Window) -> HWND {
    w.hwnd() as _
}
pub fn unique() -> bool {
    unsafe {
        let handle = CreateMutexW(null(), 1, wide("Local\\DDClip_Main").as_ptr());
        if handle.is_null() || GetLastError() == ERROR_ALREADY_EXISTS {
            MessageBoxW(
                null_mut(),
                wide("Сначала выйдите из DDClip в трее.\nPlease exit DDClip from the tray first.")
                    .as_ptr(),
                wide("DDClip Rust").as_ptr(),
                MB_OK,
            );
            return false;
        }
        true
    }
}
pub fn game() -> String {
    unsafe {
        let h = GetForegroundWindow();
        let mut rect = RECT::default();
        let mut mi = MONITORINFO::default();
        mi.cbSize = size_of::<MONITORINFO>() as _;
        let mut pid = 0;
        GetWindowThreadProcessId(h, &mut pid);
        if pid == std::process::id()
            || GetWindowRect(h, &mut rect) == 0
            || GetMonitorInfoW(MonitorFromWindow(h, MONITOR_DEFAULTTONEAREST), &mut mi) == 0
        {
            return String::new();
        }
        let m = mi.rcMonitor;
        if rect.right - rect.left < (m.right - m.left) * 8 / 10
            || rect.bottom - rect.top < (m.bottom - m.top) * 8 / 10
        {
            return String::new();
        }
        let p = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, 0, pid);
        if p.is_null() {
            return String::new();
        }
        let mut path = [0u16; 2048];
        let mut len = 2048;
        let ok = QueryFullProcessImageNameW(p, 0, path.as_mut_ptr(), &mut len);
        CloseHandle(p);
        if ok == 0 {
            return String::new();
        }
        let name = Path::new(&String::from_utf16_lossy(&path[..len as usize]))
            .file_stem()
            .unwrap_or_default()
            .to_string_lossy()
            .to_string();
        if matches!(
            name.to_lowercase().as_str(),
            "explorer"
                | "chrome"
                | "firefox"
                | "msedge"
                | "discord"
                | "steam"
                | "applicationframehost"
                | "msedgewebview2"
                | "searchhost"
                | "."
                | ".."
        ) {
            String::new()
        } else {
            name
        }
    }
}
const TRAY: u32 = WM_APP + 334;
fn tray(w: &Window) -> NOTIFYICONDATAW {
    let mut n = NOTIFYICONDATAW::default();
    n.cbSize = size_of::<NOTIFYICONDATAW>() as _;
    n.hWnd = hwnd(w);
    n.uID = 280;
    n
}
unsafe extern "system" fn callback(
    h: HWND,
    msg: u32,
    a: usize,
    b: isize,
    _id: usize,
    _ref: usize,
) -> isize {
    let event = match msg {
        WM_HOTKEY => match a {
            1 => "save",
            2 => "record",
            3 => "toggle",
            _ => "",
        },
        TRAY => match b as u32 {
            WM_LBUTTONUP | NIN_BALLOONUSERCLICK => "show",
            WM_RBUTTONUP => {
                let mut pt = POINT::default();
                GetCursorPos(&mut pt);
                let menu = CreatePopupMenu();
                AppendMenuW(menu, MF_STRING, 1, wide("DDClip").as_ptr());
                AppendMenuW(menu, MF_STRING, 3, wide("Клип / Save clip").as_ptr());
                AppendMenuW(menu, MF_STRING, 4, wide("Запись / Record").as_ptr());
                AppendMenuW(menu, MF_STRING, 2, wide("Выход / Exit").as_ptr());
                SetForegroundWindow(h);
                let id = TrackPopupMenu(
                    menu,
                    TPM_RETURNCMD | TPM_RIGHTBUTTON,
                    pt.x,
                    pt.y,
                    0,
                    h,
                    null(),
                );
                DestroyMenu(menu);
                match id {
                    1 => "show",
                    2 => "quit",
                    3 => "save",
                    4 => "record",
                    _ => "",
                }
            }
            _ => "",
        },
        _ => "",
    };
    if !event.is_empty() {
        if let Some(p) = PROXY.get() {
            send(
                p,
                json!({"event":event,"binding":if msg==WM_HOTKEY{a}else{0}}),
            );
        }
        return 0;
    }
    DefSubclassProc(h, msg, a, b)
}
pub fn install(w: &Window) {
    unsafe {
        SetWindowSubclass(hwnd(w), Some(callback), 1, 0);
        let mut n = tray(w);
        n.uFlags = NIF_MESSAGE | NIF_TIP | NIF_ICON;
        n.uCallbackMessage = TRAY;
        n.hIcon = LoadImageW(
            null_mut(),
            wide(&home().join("DDClip.ico").to_string_lossy()).as_ptr(),
            IMAGE_ICON,
            32,
            32,
            LR_LOADFROMFILE,
        );
        let text = wide("DDClip 0.29 Rust");
        n.szTip[..text.len()].copy_from_slice(&text);
        Shell_NotifyIconW(NIM_ADD, &n);
        DestroyIcon(n.hIcon);
    }
}
pub fn notify(w: &Window, v: &Value, c: &Config) {
    unsafe {
        let mut n = tray(w);
        n.uFlags = NIF_INFO;
        n.dwInfoFlags = NIIF_NOSOUND;
        let title = wide(if c.en {
            "Clip saved"
        } else {
            "Клип сохранён"
        });
        n.szInfoTitle[..title.len()].copy_from_slice(&title);
        let name = wide(v["name"].as_str().unwrap_or("DDClip"));
        n.szInfo[..name.len()].copy_from_slice(&name);
        Shell_NotifyIconW(NIM_MODIFY, &n);
    }
}
pub fn uninstall(w: &Window) {
    unsafe {
        Shell_NotifyIconW(NIM_DELETE, &tray(w));
        RemoveWindowSubclass(hwnd(w), Some(callback), 1);
    }
}
pub fn bind(w: &Window, c: &Config) -> Vec<String> {
    unsafe {
        let mut errors = vec![];
        for i in 1..=3 {
            UnregisterHotKey(hwnd(w), i);
        }
        for (i, (mods, key, label)) in c.keys.iter().enumerate() {
            if RegisterHotKey(hwnd(w), i as i32 + 1, mods | MOD_NOREPEAT, *key) == 0 {
                errors.push(label.clone());
            }
        }
        errors
    }
}
pub fn place(q: &Window, h: &Window, include: bool) {
    unsafe {
        for t in [q, h] {
            let handle = hwnd(t);
            let style = (GetWindowLongW(handle, GWL_EXSTYLE) as u32 & !WS_EX_NOACTIVATE)
                | WS_EX_TOOLWINDOW
                | if t.id() == h.id() {
                    WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_NOACTIVATE
                } else {
                    0
                };
            let old = GetWindowLongW(handle, GWL_STYLE) as u32;
            let clean = (old & !(WS_OVERLAPPEDWINDOW | WS_BORDER | WS_DLGFRAME)) | WS_POPUP;
            SetWindowLongW(handle, GWL_STYLE, clean as _);
            SetWindowLongW(
                handle,
                GWL_EXSTYLE,
                (style
                    & !(WS_EX_CLIENTEDGE
                        | WS_EX_WINDOWEDGE
                        | WS_EX_STATICEDGE
                        | WS_EX_DLGMODALFRAME)) as _,
            );
            use windows_sys::Win32::Graphics::Dwm::DwmSetWindowAttribute;
            for (attr, val) in [(33, 1u32), (34, 0xfffffffe), (2, 1)] {
                let hr = DwmSetWindowAttribute(handle, attr, (&val as *const u32).cast(), 4);
                if test() && t.id() == h.id() {
                    log_smoke("dwm", &json!({"attr":attr,"result":hr}));
                }
            }
            SetWindowPos(
                handle,
                null_mut(),
                0,
                0,
                0,
                0,
                SWP_FRAMECHANGED | SWP_NOACTIVATE | SWP_NOZORDER | SWP_NOMOVE | SWP_NOSIZE,
            );
            SetWindowDisplayAffinity(
                handle,
                if test() || (include && t.id() == h.id()) {
                    0
                } else {
                    0x11
                },
            );
        }
    }
}

#[derive(Default)]
pub struct Cinema {
    old: Option<(PhysicalPosition<i32>, PhysicalSize<u32>, bool)>,
    layers: Vec<HWND>,
    last: Option<([i32; 4], [i32; 4], i32, i32)>,
}
fn workarea(handle: HWND) -> RECT {
    unsafe {
        let mut mi = MONITORINFO::default();
        mi.cbSize = size_of::<MONITORINFO>() as _;
        GetMonitorInfoW(MonitorFromWindow(handle, MONITOR_DEFAULTTONEAREST), &mut mi);
        mi.rcWork
    }
}
fn subtract(rects: Vec<[i32; 4]>, [l, t, r, b]: [i32; 4]) -> Vec<[i32; 4]> {
    let mut result = vec![];
    for [x, y, u, v] in rects {
        let (a, d, e, f) = (l.max(x), t.max(y), r.min(u), b.min(v));
        if a >= e || d >= f {
            result.push([x, y, u, v]);
            continue;
        }
        for q in [[x, y, u, d], [x, f, u, v], [x, d, a, f], [e, d, u, f]] {
            if q[0] < q[2] && q[1] < q[3] {
                result.push(q)
            }
        }
    }
    result
}
#[repr(C)]
struct AccentData {
    attr: i32,
    ptr: *const u32,
    len: usize,
}
unsafe fn margin(owner: HWND, [x, y, r, b]: [i32; 4]) -> Option<HWND> {
    use windows_sys::Win32::{Graphics::Dwm::DwmSetWindowAttribute, System::LibraryLoader::*};
    let addr = GetProcAddress(
        GetModuleHandleW(wide("user32.dll").as_ptr()),
        c"SetWindowCompositionAttribute".as_ptr().cast(),
    )?;
    let apply: unsafe extern "system" fn(HWND, *const AccentData) -> i32 =
        std::mem::transmute(addr);
    let class = wide("DDClipPlayerMargin");
    let inst = GetModuleHandleW(null());
    let wc = WNDCLASSW {
        lpfnWndProc: Some(DefWindowProcW),
        hInstance: inst,
        lpszClassName: class.as_ptr(),
        ..Default::default()
    };
    RegisterClassW(&wc);
    let layer = CreateWindowExW(
        WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOREDIRECTIONBITMAP,
        class.as_ptr(),
        null(),
        WS_POPUP,
        x,
        y,
        r - x,
        b - y,
        owner,
        null_mut(),
        inst,
        null(),
    );
    if layer.is_null() {
        return None;
    }
    for (attr, val) in [(33, 1u32), (34, 0xfffffffe)] {
        DwmSetWindowAttribute(layer, attr, (&val as *const u32).cast(), 4);
    }
    let policy = [3u32, 0, 0x22141010, 0];
    if apply(
        layer,
        &AccentData {
            attr: 19,
            ptr: policy.as_ptr(),
            len: size_of_val(&policy),
        },
    ) == 0
    {
        DestroyWindow(layer);
        return None;
    }
    SetWindowPos(
        layer,
        HWND_TOP,
        x,
        y,
        r - x,
        b - y,
        SWP_SHOWWINDOW | SWP_NOACTIVATE,
    );
    let mut actual = RECT::default();
    GetWindowRect(layer, &mut actual);
    if [actual.left, actual.top, actual.right, actual.bottom] != [x, y, r, b] {
        DestroyWindow(layer);
        return None;
    }
    Some(layer)
}
impl Cinema {
    pub fn clear(&mut self) {
        for layer in self.layers.drain(..) {
            unsafe {
                DestroyWindow(layer);
            }
        }
        self.last = None;
    }
    pub fn set(&mut self, w: &Window, on: bool) {
        if on == self.old.is_some() {
            return;
        }
        let h = hwnd(w);
        if let Some((pos, size, max)) = self.old.take() {
            self.clear();
            unsafe {
                SetWindowRgn(h, null_mut(), 1);
            }
            w.set_decorations(true);
            w.set_outer_position(pos);
            w.set_inner_size(size);
            w.set_maximized(max);
        } else if let Some(m) = w.current_monitor() {
            let max = w.is_maximized();
            w.set_maximized(false);
            self.old = Some((
                w.outer_position().unwrap_or(m.position()),
                w.inner_size(),
                max,
            ));
            let a = workarea(h);
            let (width, height) = (a.right - a.left, a.bottom - a.top);
            let gap = 8.max(width.min(height) / 90);
            w.set_decorations(false);
            w.set_undecorated_shadow(false);
            unsafe {
                SetWindowPos(
                    h,
                    null_mut(),
                    a.left + gap,
                    a.top + gap,
                    width - 2 * gap,
                    height - 2 * gap,
                    SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED,
                );
            }
        }
    }
    pub fn mask(&mut self, w: &Window, v: &Value) {
        unsafe {
            if self.old.is_none() {
                return;
            }
            let h = hwnd(w);
            if IsIconic(h) != 0 {
                return;
            }
            let mut client = RECT::default();
            GetClientRect(h, &mut client);
            let mut win = RECT::default();
            GetWindowRect(h, &mut win);
            let mut origin = POINT::default();
            ClientToScreen(h, &mut origin);
            let (width, height) = (client.right, client.bottom);
            let Some([vw, vh]) = serde_json::from_value::<[f64; 2]>(v["viewport"].clone()).ok()
            else {
                return;
            };
            if vw <= 0. || vh <= 0. || ((width as f64 / vw) - (height as f64 / vh)).abs() > 0.025 {
                return;
            }
            let xy = |name: &str| -> Option<[i32; 4]> {
                let [l, t, r, b] = serde_json::from_value::<[f64; 4]>(v[name].clone()).ok()?;
                if l < -1. || t < -1. || r > vw + 1. || b > vh + 1. || r - l < 10. || b - t < 10. {
                    return None;
                }
                let x = |n: f64| origin.x + (n * width as f64 / vw).round() as i32;
                let y = |n: f64| origin.y + (n * height as f64 / vh).round() as i32;
                Some([x(l), y(t), x(r), y(b)])
            };
            let (Some(frame), Some(bar)) = (xy("frame"), xy("bar")) else {
                return;
            };
            let key = (frame, bar, win.left, win.top);
            if self.last == Some(key) {
                return;
            }
            self.clear();
            let region = |[l, t, r, b]: [i32; 4]| {
                CreateRectRgn(l - win.left, t - win.top, r - win.left, b - win.top)
            };
            let a = region(frame);
            let b = region(bar);
            let valid = CombineRgn(a, a, b, RGN_OR) != 0;
            DeleteObject(b);
            if !valid || SetWindowRgn(h, a, 1) == 0 {
                DeleteObject(a);
                return;
            }
            let area = workarea(h);
            let parts = subtract(
                subtract(vec![[area.left, area.top, area.right, area.bottom]], frame),
                bar,
            );
            for rect in &parts {
                if let Some(layer) = margin(h, *rect) {
                    self.layers.push(layer);
                }
            }
            self.last = Some(key);
            if test() {
                log_smoke(
                    "cinema",
                    &json!({"frame":frame,"bar":bar,"parts":parts.len(),"layers":self.layers.len()}),
                );
            }
        }
    }
}
#[cfg(test)]
mod cinema_test {
    use super::*;
    #[test]
    fn no_blur_on_video_or_controls() {
        for frame in [
            [12, 12, 2548, 996],
            [420, 12, 2140, 996],
            [12, 180, 2548, 840],
        ] {
            let bar = [660, 996, 1900, 1068];
            let area = |a: [i32; 4]| (a[2] - a[0]) * (a[3] - a[1]);
            let screen = [0, 0, 2560, 1080];
            let parts = subtract(subtract(vec![screen], frame), bar);
            assert_eq!(
                parts.iter().copied().map(area).sum::<i32>() + area(frame) + area(bar),
                area(screen)
            );
            for q in parts {
                assert_eq!(subtract(vec![q], frame), [q]);
                assert_eq!(subtract(vec![q], bar), [q]);
            }
        }
    }
}

pub fn choose(v: &Value) -> Option<String> {
    let dlg = rfd::FileDialog::new();
    match v["field"].as_str()? {
        "root" => dlg.pick_folder(),
        "latin" | "cyr" | "custom" => dlg.add_filter("Font", &["ttf", "otf"]).pick_file(),
        "wall" => dlg
            .add_filter("Image", &["jpg", "png", "jpeg", "webp"])
            .pick_file(),
        "tone" => dlg
            .add_filter("Audio", &["wav", "mp3", "ogg", "m4a"])
            .pick_file(),
        _ => None,
    }
    .map(|p| p.display().to_string())
}
pub fn mail(c: &Config) {
    let url=format!("mailto:g1.switchh@gmail.com?subject=DDClip%200.29%20Rust%20Rust&body={}x{}%20%7C%20{}%20FPS%20%7C%20{}%20Mbps%20%7C%20{}%20s%0D%0A%0D%0A",c.bounds[2],c.bounds[3],c.out(),c.rate,c.seconds);
    unsafe {
        ShellExecuteW(
            null_mut(),
            wide("open").as_ptr(),
            wide(&url).as_ptr(),
            null(),
            null(),
            SW_SHOWNORMAL,
        );
    }
}
pub fn startup(on: bool) -> bool {
    let mut cmd = Command::new("reg.exe");
    cmd.creation_flags(0x08000000).args([
        if on { "add" } else { "delete" },
        r"HKCU\Software\Microsoft\Windows\CurrentVersion\Run",
        "/v",
        "DDClipRust",
        "/f",
    ]);
    if on {
        cmd.args([
            "/d",
            &format!("\"{}\" --tray", std::env::current_exe().unwrap().display()),
        ]);
    }
    cmd.status().is_ok_and(|s| s.success())
}
// Called on a new media worker thread. Give the shell a single absolute
// item, avoiding Explorer's command-line parsing of spaces and commas.
pub fn reveal_clip(path: &Path) -> bool {
    use std::os::windows::ffi::OsStrExt;
    use windows_sys::Win32::System::Com::{CoInitialize, CoTaskMemFree, CoUninitialize};

    let Ok(path) = std::path::absolute(path) else {
        return false;
    };
    if !path.is_file() {
        return false;
    }
    let name: Vec<u16> = path.as_os_str().encode_wide().chain([0]).collect();
    unsafe {
        if CoInitialize(null()) < 0 {
            return false;
        }
        let mut item = null_mut();
        let parsed = SHParseDisplayName(name.as_ptr(), null_mut(), &mut item, 0, null_mut());
        let opened = parsed >= 0 && !item.is_null()
            && SHOpenFolderAndSelectItems(item, 0, null(), 0) >= 0;
        CoTaskMemFree(item.cast());
        CoUninitialize();
        opened
    }
}

#[cfg(test)]
mod reveal_tests {
    use super::*;

    #[test]
    fn missing_clip_does_not_open_an_unrelated_folder() {
        assert!(!reveal_clip(Path::new("missing directory/Клип, 01.mp4")));
    }

    #[test]
    #[ignore = "Opens Explorer with DDCLIP_REVEAL_FIXTURE selected"]
    fn selects_clip_in_explorer() {
        let file = std::env::var_os("DDCLIP_REVEAL_FIXTURE").unwrap();
        assert!(reveal_clip(Path::new(&file)));
    }
}

pub fn recycle(path: &Path) -> bool {
    unsafe {
        let mut text = wide(&path.to_string_lossy());
        text.push(0);
        let mut op = SHFILEOPSTRUCTW::default();
        op.wFunc = FO_DELETE;
        op.pFrom = text.as_ptr();
        op.fFlags = (FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_NOERRORUI) as _;
        SHFileOperationW(&mut op) == 0 && op.fAnyOperationsAborted == 0
    }
}

use std::time::{Duration, Instant};
pub struct Hud {
    frames: IconCache,
    epoch: Instant,
    next: Instant,
    flash: Option<Instant>,
    dirty: bool,
}
impl Hud {
    pub fn new() -> Self {
        let now = Instant::now();
        Self {
            frames: IconCache::default(),
            epoch: now,
            next: now,
            flash: None,
            dirty: true,
        }
    }
    pub fn invalidate(&mut self) {
        self.dirty = true;
    }
    pub fn saved(&mut self) {
        self.flash = Some(Instant::now() + Duration::from_millis(1500));
        self.invalidate();
    }
    pub fn frame(
        &mut self,
        w: &Window,
        c: &Config,
        visible: bool,
        (live, rec): (bool, bool),
    ) -> Option<Instant> {
        let now = Instant::now();
        if self.flash.is_some_and(|t| t <= now) {
            self.flash = None;
            self.dirty = true;
        }
        let show = c.opacity > 0 && (visible || !c.quiet || rec || self.flash.is_some());
        let animate = rec || c.spin;
        if self.dirty || (animate && now >= self.next) {
            self.dirty = false;
            if show {
                let sec = self.epoch.elapsed().as_secs_f32();
                let color = if rec {
                    [255, 0, 0]
                } else if !live {
                    [255, 215, 0]
                } else if self.flash.is_some() {
                    [144, 238, 144]
                } else {
                    [245; 3]
                };
                let opacity = c.opacity as f32
                    * 2.55
                    * if rec {
                        0.62 + 0.38 * (sec * std::f32::consts::TAU / 2.5).cos()
                    } else {
                        1.
                    };
                let angle = if c.spin {
                    sec * std::f32::consts::TAU / 12.
                } else {
                    0.
                };
                let ok = unsafe {
                    draw_logo(w, c, color, opacity.round() as u8, angle, &mut self.frames)
                };
                if !ok {
                    let _ = fs::write(
                        data().join("hud.log"),
                        std::io::Error::last_os_error().to_string(),
                    );
                }
            } else {
                unsafe {
                    ShowWindow(hwnd(w), SW_HIDE);
                }
            }
            self.next = now + Duration::from_millis(50);
        }
        if show && animate {
            Some(self.next)
        } else {
            self.flash
        }
    }
}
// The original emblem occupies 30 DIP inside a transparent 46 DIP square.
fn raster(scale: f32, color: [u8; 3], angle: f32, size: i32) -> Vec<u8> {
    let src = include_bytes!("logo.rgba");
    let (sin, cos) = angle.sin_cos();
    let mut out = vec![0; (size * size * 4) as usize];
    for y in 0..size {
        for x in 0..size {
            let mut sum = [0u32; 4];
            for j in 0..3 {
                for i in 0..3 {
                    let dx = (x as f32 - size as f32 / 2. + (i as f32 + 0.5) / 3.) * 3. / scale;
                    let dy = (y as f32 - size as f32 / 2. + (j as f32 + 0.5) / 3.) * 3. / scale;
                    let u = (45. + dx * cos + dy * sin).floor() as i32;
                    let v = (45. + dy * cos - dx * sin).floor() as i32;
                    if !(0..90).contains(&u) || !(0..90).contains(&v) {
                        continue;
                    }
                    let p = &src[((v * 90 + u) * 4) as usize..];
                    let a = p[3] as u32;
                    sum[3] += a;
                    for k in 0..3 {
                        sum[2 - k] += (color[k] as u32 * 72 + p[k] as u32 * 28) * a / 25500;
                    }
                }
            }
            let idx = ((y * size + x) * 4) as usize;
            for k in 0..4 {
                out[idx + k] = (sum[k] / 9) as u8;
            }
        }
    }
    out
}
unsafe fn draw_logo(
    w: &Window,
    c: &Config,
    color: [u8; 3],
    opacity: u8,
    angle: f32,
    frames: &mut IconCache,
) -> bool {
    let scale = w.scale_factor() as f32;
    let n = (46. * scale).round() as i32;
    let [x, y, width, height] = c.bounds;
    let dest = POINT {
        x: x + 18 + (width - n - 36) * (c.position % 3) as i32 / 2,
        y: y + 18 + (height - n - 36) * (c.position / 3) as i32 / 2,
    };
    let mut info = BITMAPINFO::default();
    let head = &mut info.bmiHeader;
    head.biSize = size_of::<BITMAPINFOHEADER>() as u32;
    head.biWidth = n;
    head.biHeight = -n;
    head.biPlanes = 1;
    head.biBitCount = 32;
    let dc = CreateCompatibleDC(null_mut());
    if dc.is_null() {
        return false;
    }
    let mut ptr = null_mut();
    let bmp = CreateDIBSection(dc, &info, DIB_RGB_COLORS, &mut ptr, null_mut(), 0);
    if bmp.is_null() {
        DeleteDC(dc);
        return false;
    }
    let pixels = frames.get(scale, color, angle, n);
    std::ptr::copy_nonoverlapping(pixels.as_ptr(), ptr.cast(), pixels.len());
    let prev = SelectObject(dc, bmp);
    let blend = BLENDFUNCTION {
        BlendOp: AC_SRC_OVER as u8,
        BlendFlags: 0,
        SourceConstantAlpha: opacity,
        AlphaFormat: AC_SRC_ALPHA as u8,
    };
    let ok = UpdateLayeredWindow(
        hwnd(w),
        null_mut(),
        &dest,
        &SIZE { cx: n, cy: n },
        dc,
        &POINT::default(),
        0,
        &blend,
        ULW_ALPHA,
    ) != 0;
    SelectObject(dc, prev);
    DeleteObject(bmp);
    DeleteDC(dc);
    if ok && IsWindowVisible(hwnd(w)) == 0 {
        ShowWindow(hwnd(w), SW_SHOWNOACTIVATE);
    }
    ok
}

#[derive(Default)]
pub struct Slide {
    deadline: Option<Instant>,
}
impl Slide {
    pub fn hide(&mut self, w: &Window) {
        self.deadline = None;
        unsafe {
            ShowWindow(hwnd(w), SW_HIDE);
        }
    }
    pub fn toggle(&mut self, w: &Window, c: &Config, on: bool) {
        self.deadline = if on {
            if unsafe { IsWindowVisible(hwnd(w)) } == 0 {
                quick_bounds(w, c, false, true);
            }
            None
        } else {
            Some(Instant::now() + Duration::from_millis(255))
        };
    }
    pub fn frame(&mut self, w: &Window) -> Option<Instant> {
        if self.deadline.is_some_and(|t| t <= Instant::now()) {
            self.hide(w)
        }
        self.deadline
    }
}
#[cfg(test)]
mod overlay_tests {
    use super::*;
    #[test]
    fn logo_fits() {
        for n in [46, 69, 92] {
            for step in 0..12 {
                let data = raster(n as f32 / 46., [245; 3], step as f32 * 0.52, n);
                assert!(data.chunks_exact(4).any(|p| p[3] > 200));
                for (i, p) in data.chunks_exact(4).enumerate() {
                    let x = i as i32 % n;
                    let y = i as i32 / n;
                    if x == 0 || x == n - 1 || y == 0 || y == n - 1 {
                        assert_eq!(p[3], 0)
                    }
                    if step == 0
                        && (x < n * 8 / 46
                            || x >= n * 38 / 46
                            || y < n * 8 / 46
                            || y >= n * 38 / 46)
                    {
                        assert_eq!(p[3], 0)
                    }
                }
            }
        }
    }
}

pub fn panel_check(win: &Window, quick: &Window, hud: &Window) {
    unsafe {
        SetWindowSubclass(hwnd(win), Some(callback), 1, 0);
    }
    let (main, q, h) = (win.hwnd(), quick.hwnd(), hud.hwnd());
    thread::spawn(move || unsafe {
        use std::io::Write;
        let mut log = fs::File::create(data().join("panel.log")).unwrap();
        let wait = |ms| thread::sleep(Duration::from_millis(ms));
        wait(900);
        let mut original = POINT::default();
        GetCursorPos(&mut original);
        for (num, delay) in [600, 500, 60, 500, 500, 50, 500, 500]
            .into_iter()
            .enumerate()
        {
            PostMessageW(main as _, WM_HOTKEY, 3, 1 | (90 << 16));
            wait(delay);
            let mut ci = CURSORINFO::default();
            ci.cbSize = size_of::<CURSORINFO>() as _;
            GetCursorInfo(&mut ci);
            let mut bounds = RECT::default();
            GetWindowRect(q as _, &mut bounds);
            let pt = ci.ptScreenPos;
            let _ = writeln!(
                log,
                "cursor visible={} panel_focus={} main_focus={} inside={} restored={}",
                ci.flags == CURSOR_SHOWING,
                GetForegroundWindow() == q as _,
                GetForegroundWindow() == main as _,
                PtInRect(&bounds, pt) != 0,
                pt.x == original.x && pt.y == original.y
            );
            let mut rect = RECT::default();
            GetWindowRect(h as _, &mut rect);
            let style = GetWindowLongW(h as _, GWL_STYLE) as u32;
            let mut border = 0u32;
            let result = windows_sys::Win32::Graphics::Dwm::DwmGetWindowAttribute(
                h as _,
                37,
                (&mut border as *mut u32).cast(),
                4,
            );
            let _ = writeln!(
                log,
                "frame={} dwm={} thickness={}",
                style & (WS_THICKFRAME | WS_BORDER | WS_DLGFRAME),
                result,
                border
            );
            let _ = writeln!(
                log,
                "{} delay={} panel={} hud={} size={}x{}",
                num,
                delay,
                IsWindowVisible(q as _),
                IsWindowVisible(h as _),
                rect.right - rect.left,
                rect.bottom - rect.top
            );
        }
    });
}

pub fn disk_free(root: &str) -> u64 {
    let mut free = 0;
    unsafe {
        windows_sys::Win32::Storage::FileSystem::GetDiskFreeSpaceExW(
            wide(root).as_ptr(),
            &mut free,
            null_mut(),
            null_mut(),
        );
    }
    free
}

pub fn quick_bounds(q: &Window, c: &Config, player: bool, show: bool) {
    let [x, y, w, h] = c.bounds;
    let width = if player { 920. } else { 404. };
    let scale = q
        .scale_factor()
        .min((w - 32) as f64 / width)
        .min((h - 32) as f64 / 580.);
    let (cx, cy) = (
        (width * scale).round() as i32,
        (580. * scale).round() as i32,
    );
    let left = if player { x + (w - cx) / 2 } else { x };
    unsafe {
        let handle = hwnd(q);
        SetWindowRgn(handle, null_mut(), 0);
        SetWindowPos(
            handle,
            HWND_TOPMOST,
            left,
            y + (h - cy) / 2,
            cx,
            cy,
            SWP_NOACTIVATE | if show { SWP_SHOWWINDOW } else { SWP_HIDEWINDOW },
        );
    }
}

// At 20 Hz one revolution has 240 distinct frames. Keep one colour/DPI at a time.
// The blink uses SourceConstantAlpha and therefore needs no extra images.
#[derive(Default)]
struct IconCache {
    key: Option<(u32, [u8; 3], i32)>,
    frames: Vec<Vec<u8>>,
}
impl IconCache {
    fn get(&mut self, scale: f32, color: [u8; 3], angle: f32, n: i32) -> &[u8] {
        let key = (scale.to_bits(), color, n);
        let count = (8 * 1024 * 1024 / (n as usize * n as usize * 4)).clamp(1, 240);
        if self.key != Some(key) {
            self.frames = vec![vec![]; count];
            self.key = Some(key);
        }
        let i = ((angle / std::f32::consts::TAU * count as f32).round() as usize) % count;
        if self.frames[i].is_empty() {
            self.frames[i] = raster(
                scale,
                color,
                i as f32 * std::f32::consts::TAU / count as f32,
                n,
            );
        }
        &self.frames[i]
    }
}
#[cfg(test)]
mod hud_cache_tests {
    use super::*;
    #[test]
    fn colour_and_size() {
        let mut c = IconCache::default();
        for color in [[245; 3], [255, 0, 0], [255, 215, 0]] {
            assert_eq!(c.get(1., color, 0., 46), raster(1., color, 0., 46));
        }
        assert_eq!(c.get(2., [245; 3], 0., 92).len(), 92 * 92 * 4);
    }
    #[test]
    #[ignore = "Release microbenchmark"]
    fn rotations() {
        let mut c = IconCache::default();
        for pass in 0..3 {
            let t = Instant::now();
            for i in 0..2400 {
                let angle = (i % 240) as f32 * std::f32::consts::TAU / 240.;
                if pass == 0 {
                    std::hint::black_box(raster(1., [245; 3], angle, 46));
                } else {
                    std::hint::black_box(c.get(1., [245; 3], angle, 46));
                }
            }
            println!("2400 icon frames, pass {pass}: {:?}", t.elapsed());
        }
    }
}

// Only transfer input while the quick panel owns the foreground. In particular,
// never restore a game over a different program the user switched to.
#[derive(Default)]
pub struct PanelInput {
    previous: Option<(HWND, u32, POINT)>,
    title: String,
    shown: i32,
}
impl PanelInput {
    pub fn remember(&mut self, q: &Window) {
        unsafe {
            let prev = GetForegroundWindow();
            if prev == hwnd(q) {
                return;
            }
            self.title = game();
            let mut pid = 0;
            GetWindowThreadProcessId(prev, &mut pid);
            let mut pos = POINT::default();
            self.previous = (GetCursorPos(&mut pos) != 0).then_some((prev, pid, pos));
        }
    }
    pub fn title(&self, q: &Window) -> String {
        if unsafe { GetForegroundWindow() == hwnd(q) } {
            self.title.clone()
        } else {
            game()
        }
    }
    pub fn enter(&mut self, q: &Window) -> bool {
        unsafe {
            let h = hwnd(q);
            SetForegroundWindow(h);
            if GetForegroundWindow() != h {
                return false;
            }
            SetFocus(h);
            let mut rect = RECT::default();
            if self.previous.is_some() && GetWindowRect(h, &mut rect) != 0 {
                // Avoid a button under the pointer on entry.
                SetCursorPos(
                    (rect.left + rect.right) / 2,
                    rect.top + (rect.bottom - rect.top) * 13 / 100,
                );
            }
            SetCursor(LoadCursorW(null_mut(), IDC_ARROW));
            let mut ci = CURSORINFO::default();
            ci.cbSize = size_of::<CURSORINFO>() as _;
            if GetCursorInfo(&mut ci) != 0 && ci.flags == 0 {
                // ShowCursor has a per-input-queue counter. Balance only our calls.
                for _ in 0..16 {
                    self.shown += 1;
                    if ShowCursor(1) >= 0 {
                        break;
                    }
                }
            }
        }
        true
    }
    pub fn leave(&mut self, q: &Window, restore: bool) {
        unsafe {
            for _ in 0..self.shown {
                ShowCursor(0);
            }
            self.shown = 0;
            let prev = self.previous.take();
            self.title.clear();
            if !restore || GetForegroundWindow() != hwnd(q) {
                return;
            }
            if let Some((h, pid, pos)) = prev {
                let mut actual = 0;
                GetWindowThreadProcessId(h, &mut actual);
                if pid != 0 && pid == actual && IsWindowVisible(h) != 0 {
                    SetCursorPos(pos.x, pos.y);
                    if IsIconic(h) != 0 {
                        ShowWindowAsync(h, SW_RESTORE);
                    }
                    SetForegroundWindow(h);
                }
            }
        }
    }
}
