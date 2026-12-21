# How DDClip 0.25 works

[Русский](TECHNICAL.md) · **English** | [README](../README.en.md) · [Guide](GUIDE.en.md) · [Source](../src/DDClip.cs)

By the time you press F8, DDClip has already captured your screen in short segments. It joins the latest ones into an MP4. That's why you can save a highlight while recording a whole match.

The app lives in one C# file targeting .NET Framework. The main `DD` class manages the WPF window and implements `System.Windows.Forms.IWin32Window` for native dialogs. The nested `ClipMix` class mixes voice and system audio during playback.

## Components

| Component | Role |
| --- | --- |
| C# and .NET Framework x64 | Processes, files, background threads and tasks |
| WPF | Pages, cards, themes, animations, overlay and player. Most controls are built in C# with some inline XAML templates |
| Windows Forms and System.Drawing | Tray menu, color and folder dialogs, screens and icons |
| Win32, DXGI and DWM via P/Invoke | Displays, window bounds, foreground process, shortcuts, visibility and blur |
| FFmpeg 9.1 essentials (Gyan) | Separate process for capture, encoding, MP4 assembly, trimming, audio extraction and thumbnails |
| NVIDIA NVENC | Hardware H.264 encoding via `h264_nvenc` |
| NAudio 1.10.0, WASAPI and Media Foundation | Audio capture, resampling, decoding and playback |
| Microsoft.VisualBasic.FileIO | Recycle Bin support |

Versions refer to 0.25. Processing is local. DDClip requires no account and doesn't upload clips.

## Build from source

Get the source, [PowerShell script](../build.ps1) and [DDClip 0.25 runtime ZIP](https://github.com/gddlsd/DDClip/releases/download/v0.25/DDClip.zip). Extract the ZIP. The script reuses dependencies and assets missing from the source archive and rebuilds the executable from `src/DDClip.cs`.

On Windows 11 x64 with .NET Framework 4.8, open PowerShell at the repository root. Replace the example path with the folder containing NAudio.dll and ffmpeg.exe.

```powershell
.\build.ps1 -Runtime 'D:\Apps\DDClip'
```

Look in `build` for the executable and runtime files. The script doesn't launch the app. Quit the old copy through the tray before testing. Both copies share settings.

The script calls `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe` with `/target:winexe /platform:x64 /codepage:65001`. References include PresentationCore, PresentationFramework, WindowsBase, System.Xaml, Microsoft.VisualBasic and NAudio. No Visual Studio solution or MSBuild project is required.

| Runtime files | Purpose |
| --- | --- |
| ffmpeg.exe, LICENSE | Media processing and license |
| NAudio.dll, NAudio-License.txt | Audio and license |
| DDClip.ico, logo.png | Window, tray and overlay icons |
| lichess-beep.wav | Default save sound |
| erin-mono.ttf, Kurale-Regular.ttf, Fonts folder and accompanying TXT files | Fonts and notices |

## From display to MP4

1. **Startup.** A named mutex prevents a second instance in the same Windows session. DDClip loads settings and creates the window, tray icon and overlay. A WPF timer calls Tick every 350 ms to monitor capture.
2. **Display.** Screens enumerates outputs on the first DXGI adapter. FFmpeg uses ddagrab to capture the chosen display and cursor. Lower resolutions trigger proportional scaling and NV12 conversion. Native size skips that step.
3. **Audio.** WasapiLoopbackCapture reads the default Windows output. WasapiCapture reads the mic separately. Audio is resampled to 48 kHz and queued in 20 ms blocks, up to 150 blocks to absorb brief FFmpeg delays.
4. **Encoding.** FFmpeg receives three float32 PCM channels. System left and right form a stereo track and the mic forms a mono track, each AAC at 160 kbps. NVENC uses H.264 preset P4, constant FPS, a keyframe every second and no B-frames.
5. **Replay.** Numbered MPEG-TS files on disk last roughly one second each. DDClip keeps the configured interval plus a small margin. F9 also retains every segment from the start of manual recording.
6. **Saving.** DDClip stages completed segments using temporary hard links or copies. FFmpeg joins them with concat, corrects timestamps and writes MP4 with `-c copy` to avoid re-encoding.
7. **Recovery.** Completed segments survive reconnection attempts alternating between DXGI and GDI (gdigrab). Gaps can occur. GDI still needs NVENC. F8 waits up to 15 seconds for usable footage.

## Other features

- **Shortcuts.** RegisterHotKey delivers WM_HOTKEY. GetAsyncKeyState also checks clip and recording keys. The quick panel only polls if registration fails to avoid toggling twice.
- **Game folders.** Game uses the foreground process name when its window covers the display, skipping some browsers and system windows. This changes filing only.
- **Library.** MP4 indexing runs in the background. Search uses the existing index. FFmpeg sends 480-pixel-wide PNG previews through stdout into memory, up to two at a time.
- **Playback.** WPF MediaElement renders video. FFmpeg extracts two temporary M4A files. ClipMix adjusts gain, limits peaks and sends audio to WaveOutEvent. A timer maintains sync. If extraction fails, MediaElement attempts playback with a single volume control.
- **Expanded view.** F11 uses Win32 to show video and controls with separate blur regions around the edges. Results depend on Windows settings.
- **Trimming.** CutFile passes start and duration via `-ss` and `-t`. It re-encodes the first video stream with NVENC and all audio tracks as AAC. CPU libx264 is the fallback for trimming. The completed export receives the chosen name. Allow time and free space.

## Where to look in [DDClip.cs](../src/DDClip.cs)

| Feature | Search terms |
| --- | --- |
| Startup and navigation | Main, DD(), Build, Navigate, Section, Open |
| Settings | Options, LoadUI, SaveUI, Appearance, FontPage, ToneUI |
| Overlay | Hud, Pin, PositionPicker, HudVisibility |
| Shortcuts | KeyPicker, Bind, Hook, PollKeys, Hot |
| Capture | Screens, Start, Tick, Recover, Stop, AudioLoop, SyncDevices |
| Saving | SaveClip, ToggleRecord, PendingActions, Export, Game |
| Library | Library, Filters, RenderLibrary, Preview, ClipCard, RenameFile, RemoveClip |
| Player and editing | Play, ClipMix, GainSlider, ExpandButton, CutFile |

## Local storage

Finished MP4 files default to Videos under DDClip, grouped by process name or Desktop. Other files live in `%LOCALAPPDATA%\DDClip`.

| File | Contents |
| --- | --- |
| settings | Replay duration, shortcuts, mic, notification and startup toggles |
| capture.txt | Output folder, display index, FPS, bitrate and height limit |
| microphone.txt | Input device ID |
| style9.txt | Colors, language, overlay, background, fonts, text scale and notification volume |
| overlay-position.txt, show-hud | Icon position and inclusion in recordings |
| notification.wav, notification-name.txt | Custom sound copy and original name |
| ui.log, log.txt | UI, audio and FFmpeg diagnostics |
| Temporary files and folders | TS segments, concat lists, M4A tracks and appearance backups |

Startup uses the DDClip value under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. Use `/tray` to hide the window or `/reset-ui` to request an appearance reset with confirmation and backup. Holding Shift at launch also offers a reset.

## Limits in 0.25

Capture uses a fixed codec, the entire monitor and the default output mix. You can't isolate one game's audio. FPS is a target. Actual smoothness depends on load, resolution, encoder and capture method. Leave room for both temporary segments and the final MP4.

## Quick panel and reports

PrepareFloating sets WS_EX_NOACTIVATE. NonActivatingHook handles WM_MOUSEACTIVATE for the panel and player. SlideQuick uses WPF keyframes and respects Windows animation preferences. ReportBug opens a local draft via mailto or lets you copy the text and address. Logs are optional and must be attached manually.
