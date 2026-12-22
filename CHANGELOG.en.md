# DDClip 0.28.5

[Русский](CHANGELOG.md) · **English** · [Home](README.en.md)

Changes since [0.25](https://github.com/gddlsd/DDClip/releases/tag/v0.25). Intermediate version numbers refer to test builds.

## 0.28.5 - consecutive clips and in-game cursor

- The replay counter starts over after a clip. With a 120-second limit, your first clip can be two minutes long. Save again 30 seconds later and the second clip contains just those 30 seconds. Wait three minutes and you get the most recent two.
- Manual recording keeps running. If MP4 export fails, the counter rolls back to the available footage. Cuts follow one-second segments.
- Alt+Z temporarily gives the panel focus and puts the pointer over it. Press it again or click × to restore focus and pointer position. If you switched apps yourself, DDClip leaves the new app in focus. Esc closes the player or panel.
- The panel remembers which game to use for the output folder.

## 0.28.4 - less background work

- Saving with both windows hidden skips the full library scan and thumbnail generation. Minimizing pauses the main window logo and meter updates.
- The library and panel share an in-memory cache of up to 64 thumbnails or 8 MB. No JPG files are saved alongside clips.
- The overlay reuses rotation frames until its color or display scale changes.
- MP4 preparation runs on a separate thread. FFmpeg reads completed segments directly from the buffer. DDClip keeps them until export finishes. Normal saves no longer require a temporary copy or hard link for every second of video.
- Thumbnail and export processes run below normal priority. This does not lower your recording FPS setting.

## 0.28.3 - larger player and smoother panel

- F11 gives video more room. Seeking, pause and both volume sliders fit in one row. Windows blurs the margins around the video. Esc restores the previous size.
- The panel slides inside a stationary transparent window. Removed the flashing outline. Pressing the shortcut mid-animation reverses it from its current position.
- Save notifications sit above the playback controls.

## 0.28.2 - familiar layout

- Restored the C# layout, palette, tabs, clip cards, font settings and trimming controls.
- Removed the system border around the overlay. Adjusted panel spacing and positioning. Reopening the panel keeps unchanged thumbnails in place.
- Quick playback opens in the center of the screen again.

## 0.28.1 - overlay fixes

- Win32 now draws the 30 × 30 icon at 100% scaling. Restored transparency, rotation and recording states. Rotation no longer clips the edges.
- Closing the panel hides its native window so it no longer leaves a white rectangle behind.

## 0.28 - from C# to Rust

- Rewrote the core, replay management, export, library, shortcuts and window handling in Rust. WebView2 with HTML, CSS and JavaScript replaces WPF. Running the app no longer requires .NET or NAudio.
- CPAL and WASAPI capture system output and microphone audio. MP4 files retain two AAC tracks. Fixed microphone seeking in the player.
- FFmpeg and NVIDIA NVENC still handle capture and encoding. Manual recording and replay share one stream. Saving waits for the current one-second segment to finish.
- The new profile lives in `%LOCALAPPDATA%\DDClipRust`. Settings from 0.25 are not imported automatically. Choose your old folder to see existing clips. The two versions have separate startup entries.
- The new default keys are Alt+F10, Alt+F9 and Alt+Z. Defaults are Gaming, 60 FPS, 20 Mbps and 60 seconds of replay. Settings now allow up to 240 FPS and ten minutes of replay.

## 0.27 - easier mode selection

- Added a Modes tab and a shortcut on Home. See the effective recording cap and NVENC preset.
- Optionally hide the replay indicator in the tray. Recording and save indicators still appear if the overlay is enabled.
- The C# test build warned about older startup entries. Check the old entry manually when switching to Rust.

## 0.26 - first performance profiles

- Added Standard with NVENC P4, Gaming with P2 up to 60 FPS and Economy with P2 up to 30 FPS. Lower settings are respected and your selected rate is remembered.
- Optionally stop the overlay from rotating.
- DDClip retries DXGI before switching to GDI. Fallback captures up to 30 unique frames per second and repeats frames as needed. Capture diagnostics are in `capture.log`.

Performance depends on the game, resolution and GPU. We don't have a controlled cross-PC gaming benchmark yet.
