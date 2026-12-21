# Using DDClip 0.25

[Русский](GUIDE.md) · **English** | [Home](../README.en.md) · [Technical notes](TECHNICAL.en.md)

## 1. Reading the home screen

**18 / 60 s** means you have 18 seconds of a one-minute replay. Press **F8** now to save those 18 seconds. No need to wait for the bar to fill.

Below the counter you'll see the encoder, resolution, FPS and bitrate. On the right you can check the last shortcut, see system and mic levels in dB and open your folder. The three newest videos appear at the bottom.

- **F8** saves an MP4. Press twice in a row and DDClip waits for fresh footage before saving again.
- **F9** starts or stops a full recording. F8 still works. If a previous export is finishing, your next command may take a moment.
- **Ctrl + Shift + F8** toggles the quick panel while DDClip is running. After quitting, launch the EXE again.
- Closing the window hides it. Double-click the tray icon to reopen it. Right-click to save a clip, start or stop recording, or exit.
- Enable startup in the tray to start capturing when you sign in. If you move the app, switch startup off and back on to update the path.

## What's new in 0.25

Press **Ctrl + Shift + F8** to slide out the quick panel on the left. Watch one of your last three clips, check how much replay time you have or start recording the match. Press again to hide it. If you changed the old tray shortcut, your binding carries over.

![The quick panel slides in from the left and back out](screenshots/panel.gif)

Found a bug? Click the red bug next to the language switch. You'll get an email template with your DDClip version and capture settings. Review it and send it yourself. Logs aren't attached automatically.

![Report a bug button between Settings and the language switch](screenshots/report.png)

**Fixes since 0.23**

- The shortcut no longer pulls the main window into the foreground. The panel and quick player open without taking focus from the game. Click **Open DDClip** for the full window.
- Pressing the shortcut again mid-animation reverses the panel from its current position without snapping back to the edge.

Borderless mode works best. Exclusive fullscreen may hide the panel, and some games lock the cursor.

## 2. Capture & audio

![Display, FPS, bitrate, resolution, microphone and shortcuts](screenshots/capture.png)

| Setting | Options | Default |
| --- | --- | --- |
| Display | Detected monitors | First available |
| Replay length | 15, 30, 60, 120, 180, 300 seconds | 60 seconds |
| Resolution | Native, 480p, 720p, 1080p, 1440p, 2160p | Native |
| FPS | 24, 30, 50, 60, 90, 120, 144 | 60 |
| Video bitrate | 10, 15, 25, 40, 60, 80, 100 Mbps | 25 Mbps |
| Mic | Windows default, specific device or off | Windows default, on |
| Save sound | On/off, custom file, 0-100% volume | On, 100% |
| Windows startup | On/off | Off |

### Using an ultrawide?

On a 2560×1080 display, native and 1080p both keep the full frame. At 720p you get 1706×720. Width scales with height and rounds to an even number. Choosing 2160p still keeps the original 1080 lines. A 200 Hz screen can record at 60 FPS.

### When does replay reset?

Save anything important before changing display, resolution, FPS or bitrate, or quitting the app. Those actions clear the buffer. Switching from one minute to five takes four more minutes to fill.

### Where are my files?

Open the DDClip folder under Videos. Choosing a new folder changes where future clips go and which folder the library shows. Existing files stay put. Keep free space on the Windows profile drive too, since temporary recordings live there.

### Changing shortcuts

Click the shortcut for clipping, recording or toggling the quick panel. Press a key alone or with Ctrl, Alt, Shift or Win. Each action needs its own shortcut. If another app uses it, try a different combination. Esc keeps the previous setting.

### Recording game audio and voice

1. **System** records everything on the default Windows output. If your game uses headphones while the default is speakers, you may miss game audio. Check voice chat routing too.
2. **Microphone** uses its own track. Pick a device or follow Windows. Disabling or disconnecting the chosen mic leaves that track silent.

DDClip tries to reconnect devices while video keeps rolling. Check both meters before playing. If another player only plays one track, open the file in DDClip to hear both.

### Save sound

Choose an MP3, WAV, FLAC, OGG, M4A, AAC, Opus or WMA file. DDClip makes a local WAV copy. Preview it, adjust notification volume or reset to the built-in sound. This slider only affects the notification.

## 3. The spinning icon

![Nine positions and opacity settings](screenshots/overlay.png)

In **Settings → Overlay**, click one of nine positions. The icon moves immediately. It starts at the top left at 85% opacity. Choose 5-100% in steps of 5% or hide it.

| Color | Meaning |
| --- | --- |
| Light | New footage is coming in |
| Yellow | Connecting, paused, recovering or having trouble saving |
| Flashing red | Manual recording in progress |
| Briefly green | File saved |

Saving a clip during manual recording keeps the icon red. You can include it in clips and screenshots. By default DDClip asks Windows to exclude it. Screenshot tools may behave differently.

## 4. Finding a clip

![Game filter and search results](screenshots/clips.png)

DDClip checks which foreground window fills the display when it assembles a clip or starts a manual recording. Folders use process names, which can differ from game titles. Some browsers and system windows are ignored. Press the shortcut in-game. If you switched away or played in a window, check Desktop or Рабочий стол. Capture always uses your selected display.

Pick a game or all games. Search any part of a file or folder name across all pages, regardless of case. Esc clears the search. Sort by name, newest, oldest or largest. Reset shows all games, newest first.

Check the matching count, space used and free space below the filters. The folder button opens the selected game or library root. Taller windows show more rows. Previews stay in memory, so no extra JPG files appear.

Right-click a card or use **⋯** to trim, rename the actual file (MP4 extension added automatically), select it in Explorer or delete after confirmation. Deletion uses the Recycle Bin where supported.

The library includes **every MP4** in the selected folder and its immediate subfolders, including other apps' videos. For deeper folders, select them directly in settings.

## 5. Watching and trimming

Click a thumbnail or play button. Click the timeline to jump or drag to scrub. Dragging pauses playback and releasing resumes it if it was playing.

- System and mic each go from 0 to 200%. The mark shows 100%, amber means boost. Click the number to reset. A limiter controls peaks.
- Volume changes only affect playback. Copies keep the original levels. Files without two usable tracks may open with one volume control.
- Press **F11** or click the button beside the timeline to expand. Controls fit on one row and Windows may blur the margins. Press **Esc** to return and access editing.

![Previewing a selection from 1.250 to 8.750 seconds](screenshots/editor.png)

1. Choose **⋯ → Trim** or click the scissors.
2. Seek to the first frame you want and set the start.
3. Set the end. Check both times and the duration below the buttons. Minimum length is 0.1 seconds.
4. Preview the range. Playback returns to its start when finished. Reset selects the whole clip.
5. Save a copy under an unused name and wait for export. The new MP4 appears beside the original. Video and audio are re-encoded with separate tracks. The original stays intact.

## 6. Appearance and language

Use **EN / RU** to switch languages. The interface scales with the window and tab transitions follow Windows animation preferences.

![Colors, light theme, background and panels](screenshots/appearance.png)

In **Settings → Appearance**, click a swatch to change the background, panels, buttons, primary or secondary text, accent or text on the accent. Try the light theme or restore defaults. Use PNG, JPEG or BMP backgrounds. Adjust background dimming and panel opacity independently.

![Built-in and custom fonts](screenshots/fonts.png)

**Settings → Fonts** includes Erin Mono, IBM Plex Mono, Play, Russo One, Montserrat Alternates, Cousine, Kurale and Underdog. Load a TTF or OTF for everything or separate fonts for Cyrillic and Latin. Scale text from 90 to 110% in 5% steps. Reset restores Erin Mono at 100%. Keep custom fonts and backgrounds at their original paths.

## 7. Troubleshooting

| Problem | Try this |
| --- | --- |
| Yellow after Alt+Tab | Wait for recovery. Completed segments are kept while DDClip tries GDI. A gap is possible |
| One game stops capture | Try windowed mode. Display mode and game restrictions affect capture and overlays |
| Missing clip | Check the counter and both drives. During interruptions a request can wait up to 15 seconds |
| Missing game sound | Match the game's output to the Windows default and check System in DDClip |
| Window won't open | Click Open DDClip in the quick panel or double-click the tray icon. A second instance is blocked |
| Unusable interface | Exit completely. Hold Shift while launching and confirm the appearance reset. A backup is kept |

Still stuck? Email [g1.switchh@gmail.com](mailto:g1.switchh@gmail.com) with your version, game, window mode, capture settings and approximate failure time. Find `ui.log` and `log.txt` in `%LOCALAPPDATA%\DDClip`. Remove private paths and filenames before sharing excerpts.
