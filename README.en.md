# DDClip

[Русский](README.md) · **English**

## [⬇ Download the latest DDClip for Windows 11 x64 (ZIP)](https://github.com/gddlsd/DDClip/releases/latest/download/DDClip.zip)

Extract the whole ZIP and run `DDClip.exe`. [All releases](https://github.com/gddlsd/DDClip/releases)

**Instant replay and screen recording for Windows 11 x64** · v0.25 · RU / EN

## What's new in 0.25

Press **Ctrl + Shift + F8** to slide out the quick panel on the left. Watch one of your last three clips, check how much replay time you have or start recording the match. Press again to hide it. If you changed the old tray shortcut, your binding carries over.

![The quick panel slides in from the left and back out](docs/screenshots/panel.gif)

Found a bug? Click the red bug next to the language switch. You'll get an email template with your DDClip version and capture settings. Review it and send it yourself. Logs aren't attached automatically.

![Report a bug button between Settings and the language switch](docs/screenshots/report.png)

**Fixes since 0.23**

- The shortcut no longer pulls the main window into the foreground. The panel and quick player open without taking focus from the game. Click **Open DDClip** for the full window.
- Pressing the shortcut again mid-animation reverses the panel from its current position without snapping back to the edge.

Borderless mode works best. Exclusive fullscreen may hide the panel, and some games lock the cursor.

Tired of ads in clipping apps? Ever had your recorder start lagging right when you needed every frame you could get?

Same here. That's why I made DDClip.

✅ Your NVIDIA GPU handles video encoding with NVENC.  
✅ Customize everything from shortcuts to the sound you hear when a clip saves.  
✅ **COMPLETELY FREE.** No ads, no sign-up.

## Why I made this

This started as a side project. NVIDIA's recorder kept stuttering or switching itself off at the worst possible time. Usually right before I finally did something worth saving.

I tried other apps. Some were packed with ads. Others made me choose between instant replay and recording the whole match. I wanted to do both so I wouldn't have to dig through an hour of footage for two good plays.

Hit **F9** to start recording the match. Just pulled off something ridiculous? Hit **F8**. The last minute goes into its own MP4 while the match recording keeps going. If all you want is clips, you can skip F9 entirely.

Vibe-coded, free to use, and [the code's right here](src/DDClip.cs) 🤝

![DDClip home screen with recent clips](docs/screenshots/home.png)

## First run

You'll need **Windows 11 x64**, **.NET Framework 4.8** and **an NVIDIA GPU with H.264 NVENC support**.

1. Extract the entire ZIP. Keep the files together with `DDClip.exe`.
2. Run `DDClip.exe`. Instant replay starts right away. Click **EN** if the app opens in Russian.
3. Open **Settings → Capture & audio** and choose your display, microphone and clips folder.
4. Wait a few seconds, press **F8**, then open **Clips**. Check that you can hear both yourself and the game.

> **Heads up:** DDClip captures the entire selected display, including messages and notifications. The mic is on by default. Closing the window keeps capture running in the system tray. To stop completely, finish any manual recording, wait for it to save and choose **Exit** from the tray menu.

## Shortcuts

| Key | What it does |
| --- | --- |
| **F8** | Save the last 15 seconds to 5 minutes, depending on your settings |
| **F9** | Start recording, then press again to stop and save |
| **Ctrl + Shift + F8** | Show or hide the quick panel |
| **F11** in the player | Toggle expanded view with a small margin |
| **Esc** in the player | Leave expanded view |

Change the first three under **Settings → Capture & audio → Replay and shortcuts**. Click a shortcut, press your new combination or hit **Esc** to cancel.

## Find that one play

Open **Clips**, pick a game and type any part of the name. Search covers every page. Sort by newest, oldest, largest or name. Click **⋯** on a card to rename, reveal, trim or delete the file.

![Clips filtered to the Orbit folder](docs/screenshots/clips.png)

## When your mic is louder than the entire game

Been there. Turn down the mic or boost game audio up to 200%. Click the number above either slider to return to 100%.

Just want the ending? Click the scissors, set the start and end, preview the selection and save a copy. You keep the original and both audio tracks. The sliders only affect playback.

![Player with separate audio tracks and a trim selection](docs/screenshots/editor.png)

## Make it yours

- Choose resolution, FPS, bitrate and replay length. Defaults are native resolution, 60 FPS and 25 Mbps.
- Move the spinning icon, change its opacity or hide it.
- Pick a custom save sound and adjust its volume.
- Change colors, wallpaper, fonts and language. English and Russian are available.
- Start DDClip in the tray when you sign in to Windows.

[Settings and troubleshooting](docs/GUIDE.en.md) · [How it works and how to build it](docs/TECHNICAL.en.md)

## A note from the creator

**Codex Astra 6.3 wrote all the app code. Bugs happen!**

Found a bug or have an idea? Send it to [g1.switchh@gmail.com](mailto:g1.switchh@gmail.com). Tell me which game you were playing, what you pressed and what happened. Screenshots and short clips help. Check for private details before sharing.

_Screenshots show DDClip 0.23 and 0.25 with sample videos and the Russian UI. Folder names, audio levels and disk usage are examples._
