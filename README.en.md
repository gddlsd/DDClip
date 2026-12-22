# DDClip 0.28.5

[Русский](README.md) · **English** · [All changes since 0.25](CHANGELOG.en.md) · [Guide](docs/GUIDE.en.md) · [Build](docs/TECHNICAL.en.md)

## [⬇ Download DDClip for Windows 11 x64 (ZIP)](https://github.com/gddlsd/DDClip/releases/latest/download/DDClip.zip)

Extract the entire folder and run `DDClip.exe`. Requires an NVIDIA GPU with H.264 NVENC and the Microsoft Edge WebView2 Runtime. [All releases](https://github.com/gddlsd/DDClip/releases)

**Record the match and save highlights as you play.** Replay starts automatically. Press Alt+F10 to save the last few seconds as an MP4 while the full recording keeps going.

![DDClip Home with replay and recent clips](docs/screenshots/home.en.png)

## What changed

- **No repeated footage.** Set a two-minute replay, save a clip and press the shortcut again 30 seconds later. The second file will be about 30 seconds long.
- **Alt+Z gives you a cursor.** It appears over the quick panel. Close the panel to return control to the game.
- **We moved the core from C# to Rust.** Pick one of three recording modes to suit your PC.
- **We reduced background work.** With both windows hidden, DDClip saves clips without scanning the entire library again. The panel and gallery share a thumbnail cache, and MP4 export runs on a separate thread.
- **F11 enlarges the video.** The background blurs around the clip. Seeking and both volume controls stay visible.

[Full changelog by version](CHANGELOG.en.md)

## Quick start

| Shortcut | Action |
| --- | --- |
| **Alt+F10** | Save a clip |
| **Alt+F9** | Start or stop recording |
| **Alt+Z** | Show or hide the quick panel |
| **F11 / Esc** | Expand the player / restore it |

Change the three global shortcuts in Settings → Capture & audio. If the NVIDIA overlay already uses Alt+Z, pick another combination. Borderless mode works best. Exclusive fullscreen games may minimize when the panel takes focus.

**Upgrading from 0.25?** Disable startup in the old app and exit from the tray. The Rust version uses a separate profile. Select your old clips folder to see existing videos without moving them.

> DDClip captures the selected display, Windows audio and, by default, your microphone. Closing the window hides it in the tray. Choose Exit from the tray to stop capture.

## Clips and player

Filter by game, search by name or sort clips by size. The three-dot menu lets you show a file in its folder, rename, trim or delete it.

![Clip library](docs/screenshots/clips.en.png)

Too loud on the mic? Turn it down or boost the game up to 200%. This only affects playback. Use the scissors to save a new file with both tracks intact.

![Trimming and separate volume controls](docs/screenshots/editor.en.png)

## Why I made this

Tired of ads in clipping apps? Same here. NVIDIA’s recorder kept stuttering or switching itself off at the worst possible time. Other apps made me choose between clipping and recording. I wanted to record the whole match without digging through an hour of footage for two good plays.

I built this for fun. Make it yours, from shortcuts to fonts. **COMPLETELY FREE**, no ads or sign-up. Open code, vibe coding and free for everyone 🤝 [Source](src/main.rs)

## Bugs and suggestions

**The app was coded by Codex Astra 6.3. Bugs happen!** Click the red bug or email me at [g1.switchh@gmail.com](mailto:g1.switchh@gmail.com). Include the game, GPU, display mode and what happened. Check attachments before sending.

_Screenshots show the 0.28.5 interface with demo data._
