# DDClip 0.29 Rust · User guide

[Русский](GUIDE.md) · **English** · [DDClip](../README.en.md) · [Changelog](../CHANGELOG.en.md)

## First steps

Extract [DDClip.zip](https://github.com/gddlsd/DDClip/releases/latest/download/DDClip.zip) and run DDClip.exe. Replay starts immediately. At 42 / 60 s you can already save 42 seconds. Videos go to `%USERPROFILE%\Videos\DDClips`.

Save important footage first. Changing display, resolution, frame rate, bitrate, mode or microphone can clear replay. Choose a folder to save on another drive. Existing files stay where they are.

![Capture and audio](screenshots/capture.en.png)

Alt+F9 toggles a long recording. Alt+F10 saves a highlight while recording continues. The next clip begins after the last one and respects the replay limit. With a 120-second limit, waiting 30 seconds gives roughly 30 seconds. Waiting three minutes gives 120. Saving waits for the current second to finish.

In Capture & audio, click a shortcut and press a new combination. Esc cancels. System audio follows the Windows default output. A game routed to another headset might be missing. Pick a microphone or turn it off to leave the second track silent. You can also choose a save sound, preview it and adjust its volume.

## If game FPS drops

![Three recording modes](screenshots/modes.en.png)

| Mode | NVENC | Recording rate |
| --- | --- | --- |
| Standard | P4 | Selected rate |
| Gaming | P2 | Up to 60 FPS |
| Economy | P2 | Up to 30 FPS |

Start with Gaming at native resolution. Try Economy if needed. P2 is faster but may lose detail at the same bitrate. Compare the same scene with and without DDClip, including the moment you save. Hide the window in the tray and try hiding the indicator. These limits apply to video. DDClip does not cap game FPS.

## Panel and overlay

Alt+Z opens the left panel and places the cursor over it. Check the replay buffer, settings and microphone level, or play one of your three latest clips. Press Alt+Z again to return. Try borderless mode if your game minimizes.

![Quick panel](screenshots/panel.en.png)

A light icon means ready, yellow means waiting or reconnecting. Red pulses during recording. Green confirms a save. Choose one of nine positions, opacity, rotation and whether to include the icon in clips.

![Overlay](screenshots/overlay.en.png)

## Clips

Filter by folder, search by name or change sorting. Folders use the foreground window and process name, which can differ from the game title. The three-dot menu offers rename, delete, trim and Show in folder. Rename and delete affect the actual file.

![Library](screenshots/clips.en.png)

Space pauses playback. F11 expands the player and Esc restores it. Use ← and → to browse. Open Edit, select a range and adjust system and mic levels independently from 0 to 200%. Preview it, then click Save copy. The new Mix MP4 has one stereo track. The original keeps both tracks.

- Drag the two handles, mark the current playback position or enter times in seconds. Check the duration, preview the selected range or reset to the full clip and original levels.
- Adjust system and microphone levels separately from 0 to 200%. Save copy creates a Mix MP4 alongside the original with one stereo AAC track. A limiter controls loud peaks. Your original keeps its separate tracks.
- Audio-only edits copy the video without re-encoding. Trimming uses H.264 NVENC. Export runs in the background at below-normal priority.
- Reopen a Mix copy to trim it or adjust its combined volume. Use the original to rebalance the two sources.

![Player and trim controls](screenshots/editor.en.png)

## Appearance

Choose colors, a background image, dimming and panel opacity. The language switch sits next to the red bug.

![Colors and wallpaper](screenshots/appearance.en.png)

Choose from eight fonts, adjust text size or use custom TTF or OTF files for Latin and Cyrillic.

![Fonts](screenshots/fonts.en.png)

## Reporting an issue

Click the red bug to open email or the log folder. Include Windows version, game, display mode, GPU and time of the issue. Logs are not sent automatically. Review them before emailing [g1.switchh@gmail.com](mailto:g1.switchh@gmail.com).

![Report a bug](screenshots/report.en.png)
