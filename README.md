<p align="center"><img src="assets/framehawk-256.png" width="128" alt="FrameHawk icon"></p>

# FrameHawk

A free 2D animation app for Windows from **Bytehawk Studio**, part of the Hawk suite. It's meant to do the job of Adobe Animate: vector drawing with pressure-sensitive brushes, symbols (movie clips, graphics and buttons) in a Library, a frame-based timeline with keyframes, classic, motion and shape tweens, frame-by-frame animation with onion skins, character rigging with layer parenting and bones, a virtual camera, sound and lip sync, JavaScript interactivity, and publishing to HTML5 Canvas, video, GIFs and sprite sheets. It uses Bytehawk's Hawkline look (the same left sidebar as GuardHawk, LedgerHawk, ClipHawk, FlowHawk and the other Hawk apps).

> **Preview (0.1.0): this is the shell.** Four sample documents open in an Animate-style workspace: you can look through their stages (with onion skins), timelines, Libraries and properties, and pick tools from the Tools panel. Drawing, playback, animating and publishing are marked **coming soon**.

## What's in the shell

- **Hawkline sidebar:** New document, search, Home, Stage, Documents, Drawing & paint, Symbols & library, Tweens & easing, Frame-by-frame, Character rigging, Camera & depth, Sound & lip sync, Interactivity & code, Publish & export, recent documents, light/dark mode and Settings.
- **Stage:** document tabs with Test and Publish; a two-column Tools panel with 21 tools and Animate's single-key shortcuts (Selection V, Subselection A, Free Transform Q, Asset Warp W, Lasso L, Pen P, Text T, Line N, Rectangle R, Oval O, Pencil Shift+Y, Paint Brush Y, Fluid Brush B, Width U, Bone M, Paint Bucket K, Ink Bottle S, Eyedropper I, Eraser E, Camera C, Hand H, Zoom Z) plus stroke and fill colors; the scene bar; the stage on its pasteboard with onion skins (earlier frames blue, later green), the motion guide and the selected object's transform box; Properties with Object, Frame and Doc tabs; the Library with a symbol preview, folders and use counts; and the timeline with playback controls, frame rate and elapsed time, onion-skin range, layer types (folders, guides, masks, camera, sound, actions and labels), eye/lock/outline switches, layer parenting, the frame grid, filled and blank keyframes, classic/motion/shape tweens with eases, property keyframes, frame labels, actions, sound waveforms and the playhead.
- **Documents:** every sample document with its stage and filters (starred, shared, Character, Lesson, Banner, Interactive), plus presets for new documents (character animation, the classic 550 × 400 HTML5 Canvas, web banners and leaderboards, square posts, 9:16 stories, GIF stickers, browser games and 4K video).
- **Home:** recent documents, new-document presets, what's in this preview and what's coming.
- A "coming soon" page for every planned section, listing what it will do.
- Light and dark mode.

## Sample documents

| Document | Type | Stage | Frames |
|---|---|---|---|
| Pip the fox: walk cycle (parented rig, frame-by-frame legs) | HTML5 Canvas | 1920 × 1080 · 24 fps | 96 |
| Bouncing ball lesson (squash and stretch) | Video & GIF | 1280 × 720 · 24 fps | 48 |
| Lumen Bakery web banner | HTML5 Canvas | 300 × 250 · 24 fps | 120 |
| Rocket Ranger title menu (interactive) | HTML5 Canvas | 1280 × 720 · 30 fps | 60 |

The characters, people, places and businesses are made up.

## Planned

- Vector drawing: paint and fluid brushes with pressure and tilt, art and pattern brushes, pen, pencil, shapes, the width tool, gradients, swatches; import from VectorHawk, PixelHawk, SVG and PSD
- Symbols: movie clips, graphics with frame pickers, buttons; Library folders, shared libraries and an Assets panel
- Classic, motion and shape tweens, ease presets and custom eases, motion editor, motion guides
- Frame-by-frame: keyframes and blank keyframes (F6/F7), onion skin, light table, animating on ones/twos/threes
- Character rigging: layer parenting, bones with inverse kinematics, Asset Warp, auto lip-sync
- Virtual camera, layer depth and 3D rotation
- Sound layers with stream and event sync; send to and from WaveHawk
- JavaScript actions, code snippets, components and Test Movie
- Publish to HTML5 Canvas, MP4, animated GIF and WebP, PNG sequences, sprite sheets, SVG, Lottie and WebGL glTF; send to ClipHawk and FlowHawk
- Opening Animate (FLA/XFL) documents

## Run it

- **Installer:** `FrameHawk-<version>-Setup.exe` from Releases (or through the Bytehawk Studio Launcher).
- **From source:** install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), then double-click `run.bat`.
- **Build the exe, zip and installer:** `.\build.ps1` (needs Inno Setup 6: `winget install JRSoftware.InnoSetup`).

## Project layout

| Path | What |
|---|---|
| `src/FrameHawk.Desktop` | WPF (.NET 8) app |
| `src/FrameHawk.Desktop/Models` | Sample documents (layers, frame spans, Library), sidebar sections, tools, icon names |
| `src/FrameHawk.Desktop/Views` | Home, Stage, Documents and "coming soon" pages; `FrameArt` draws the sample stages and onion skins |
| `src/FrameHawk.Desktop/Services` | Settings, theme, self-test and screenshots (used by CI) |
| `installer/FrameHawk.iss` | Inno Setup installer |
| `tools/` | Icon, icon-font and installer-image generators |

## Releasing

Change `<Version>` in `src/FrameHawk.Desktop/FrameHawk.Desktop.csproj` and push to `main`. GitHub Actions builds the app, runs the self-test and the installer test, takes screenshots, and publishes GitHub Release `v<version>` with the Setup .exe and a portable zip. The Bytehawk Studio Launcher installs and updates FrameHawk from that release.

© 2026 Bytehawk Studio
