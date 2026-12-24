# Building DDClip 0.29 Rust

[Русский](TECHNICAL.md) · **English** · [Home](../README.en.md) · [Changes](../CHANGELOG.en.md)

On Windows 11 x64, install stable Rust MSVC and Visual Studio Build Tools with Desktop development with C++ and Windows SDK. To run DDClip you need WebView2 Runtime and an NVIDIA GPU with H.264 NVENC.

Extract [DDClip.zip](https://github.com/gddlsd/DDClip/releases/download/v0.29/DDClip.zip) separately. From the repository root in PowerShell, point the script at the folder containing ffmpeg.exe.

```powershell
.\build.ps1 -Runtime 'C:\Downloads\DDClip' -Test
.\build\DDClip\DDClip.exe
```

The script compiles the EXE from source with Cargo.lock and copies FFmpeg, fonts, sound, artwork and license files from the runtime. Omit `-Test` to skip tests. For the Rust binary alone run `cargo build --release --locked`. The [C# version](https://github.com/gddlsd/DDClip/tree/v0.25) is archived. Cargo ignores the old DDClip.cs.

## How it works

- [main.rs](../src/main.rs) manages the Tao event loop and Wry windows. [ui.html](../src/ui.html) contains HTML, CSS and JavaScript. [native.rs](../src/native.rs) integrates with Windows.
- [engine.rs](../src/engine.rs) manages capture. FFmpeg uses DXGI Desktop Duplication with GDI fallback and H.264 NVENC. Replay and manual recording share one stream of one-second TS segments.
- [audio.rs](../src/audio.rs) captures Windows output and microphone input with CPAL/WASAPI. [media.rs](../src/media.rs) handles media operations. Recordings have two AAC tracks. Mix exports have one stereo AAC track at 48 kHz and 192 kbps. The microphone track is silent when disabled.
- Settings and diagnostics live in `%LOCALAPPDATA%\DDClipRust`. The startup entry is DDClipRust. Use `--tray` to launch minimized. Check logs for private data before sharing.
