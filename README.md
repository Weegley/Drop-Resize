# Drop&Resize — Free Batch Image Resizer for Windows

[![Build status](https://github.com/Weegley/Drop-Resize/actions/workflows/BuildAndReleaseDropResize.yml/badge.svg)](https://github.com/Weegley/Drop-Resize/actions/workflows/BuildAndReleaseDropResize.yml)

**[Windows installer](https://github.com/Weegley/Drop-Resize/releases/latest/download/DropResize-Setup.exe)** (recommended) · **[Portable ZIP](https://github.com/Weegley/Drop-Resize/releases/latest/download/DropResize-Windows.zip)** · **[Website](https://weegley.github.io/Drop-Resize/)** · **[Русский](README_RU.md)**

Guides: [How to batch resize photos on Windows](https://weegley.github.io/Drop-Resize/batch-photo-resize/).

Drop&Resize is a fast, free, open-source batch image resizer for Windows — an alternative to QPR, TinyPic, and similar photo resizing tools. Resize multiple photos locally with drag and drop, reusable size profiles, and parallel processing.

It is designed for a simple workflow: choose a resize profile, drag original images into the window, and drag the resized results back out to Explorer, Outlook, or another application.

Released under the [MIT license](LICENSE.txt). No subscription or account is required. Image processing happens on your computer; photos are not uploaded to a cloud service.

## Features

- Drag and drop images from Windows Explorer
- Immediate batch resizing after drop
- One current batch only — new dropped files replace the previous results
- Result cards with thumbnail preview, dimensions, file size, and status
- Multi-select result cards and drag them out as normal files
- Resize profiles with custom width, height, JPEG quality, output format, suffix, and “do not enlarge” option
- Built-in profiles can be edited or reset to defaults
- Custom user profiles can be added, edited, and deleted
- Parallel image processing in separate worker processes with selectable worker count and memory-aware concurrency
- Basic protection against dropping generated files back into the app

## Supported formats

Input:

- JPG / JPEG
- PNG
- BMP
- GIF
- TIFF

Output:

- JPEG
- PNG
- BMP

Animated GIF and multi-page TIFF handling is basic; the app is intended for quick photo resizing, not advanced image editing.

## Install or run portable

- **Installer** adds Drop&Resize to the Start menu for your Windows account. You can change the folder and opt into a desktop shortcut. No administrator rights are needed for the default location.
- **Portable ZIP** contains the EXE and MIT license. Extract it and run `Drop&Resize.exe`. You can also choose **Unpack portable** in Setup and select a new or empty folder. Neither option registers an installation or creates shortcuts.

Keep the copies in separate folders. Both use the same executable and release version. They share resize profiles in `%APPDATA%\Drop&Resize`. Uninstalling preserves your settings and profiles.

## How it works

1. Select a resize profile.
2. Drop image files into the main window.
3. Drop&Resize creates resized files in a temporary batch folder.
4. Completed images appear as cards.
5. Select one or more cards and drag them out to Explorer, Outlook, or another target application.

Generated files are real temporary files, so standard Windows file drag-and-drop is used.

Click a card to focus it, Ctrl-click to toggle individual cards, or use Ctrl+A to select all completed results.
Shift-click selects a range from the last anchor card. Shift+arrow keys extend or shrink that range across rows;
Ctrl+Shift keeps other selected cards. Press Delete to remove selected cards from the list.
Double-click a card or press Enter on the current card to open its resized file in the default application.

## Requirements

- Windows 10 or newer recommended
- The app uses Russian when the Windows display language is Russian and English otherwise.
- .NET Framework 4.8
- Visual Studio 2022 for building from source

## Project structure

- `Drop&Resize` — main Windows Forms application
- `Drop&Resize.Worker` — background worker executable used for image processing
- `WorkerProcessPool.cs` — process scheduling, memory limits, progress, and cancellation
- `ImageResizeService.cs` — image loading, resizing, and saving logic
- `EmbeddedExecutableCache.cs` — atomic extraction and reuse of embedded tools
- `ResizeProfile.cs` and `ProfileStore.cs` — profile model and storage
- `ImageCardControl.cs` — result card UI
- `TempBatchManager.cs` — temporary output batch folders

## Build

Open `Drop&Resize.sln` in Visual Studio and build the solution. See [packaging and installer tests](Build/README.md) to create both downloads.

The project targets .NET Framework 4.8 and uses standard .NET / Windows Forms components. No external NuGet packages are required for the current version.

The worker selector controls the maximum number of simultaneous image processing processes. Auto leaves a logical CPU available on multi-core machines, with a ceiling of 32 processes. The actual count is also limited by batch size and an estimate of image memory requirements using half of currently available physical memory. Workers run at BelowNormal priority.

Small previews are created during processing and sent to the UI with each result. Full output bitmaps are not retained by result cards.

Both copies check the same GitHub Release. Portable copies update through the ZIP. An installed copy verifies the installer's SHA-256 and version and runs Setup silently. Both restart after a successful in-app update and restore the window position. Save your resized files before updating. The updater cleans downloaded files from `%TEMP%\DropResize\updates` after success, cancellation or failure.
The empty `updates` and `DropResize` parent folders are removed once no downloads remain.

Run functional regression tests with `powershell -NoProfile -ExecutionPolicy Bypass -File .\Tests\RunTests.ps1`. The runner reports CPU load and restricts itself and its child processes to one available logical CPU. It does not run large-image performance tests.

## Notes

Drop&Resize focuses on speed and simplicity. It does not include image editing, history, project management, cloud upload, RAW/WebP/HEIC/AVIF support, or GPU acceleration.

## Screenshot

![Drop&Resize batch photo resizing: size profiles, parallel workers, and completed image cards](docs/assets/drop-resize-screenshot.png)

## License

Drop&Resize is free and open source under the [MIT license](LICENSE.txt). You can inspect, modify, and redistribute the source under its terms.

## Changelog

See [CHANGELOG.md](CHANGELOG.md) and [GitHub Releases](https://github.com/Weegley/Drop-Resize/releases).

## Release workflow

Application changes pushed to `master` build and test the exact commit. The workflow verifies the version, tests the installer and publishes `DropResize-Setup.exe` and `DropResize-Windows.zip` in one release. Version numbers combine `BaseVersion` in the project file with the workflow run number. Manual runs on other branches build and test without publishing.

The bilingual [GitHub Pages website](https://weegley.github.io/Drop-Resize/) is published separately from `master:/docs`. Website and documentation edits are excluded from application releases. See [website publication and Search Console setup](docs/PUBLISHING.md).

Release notes use only the current application version section in CHANGELOG.md. Keep website changes in the history of docs/. Existing tags must resolve to the tested source commit before a release can be updated.
