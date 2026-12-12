# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.5.0] - 2026-12-12

### Added

- **Help** menu in the tray menu: program version, an About box (short description, author, license, project page), user guide, project page on GitHub, download page of the latest version and the author's GitHub profile. The links open in the default browser only when clicked.
- **Games > Find installed games automatically** (new `AutoDetectGames` setting, on by default). Turn it off to follow only the games you added yourself; no game library is read then.
- **Games > Add a game from a file…** adds a program file as a game without starting it first.
- **Games > Games you added (click to remove)** lists your own games and removes one with a click.
- Games installed with GOG Galaxy and Ubisoft Connect are detected automatically (install folders from the registry).

### Changed

- `SteamVR`, `Soundpad` and `Lossless Scaling` are no longer counted as games (built-in folder exclusions). They keep running after a game closes, so the game-closed prompt never appeared.

### Fixed

- An unplugged or switched-off device (for example Bluetooth headphones) is no longer replaced by another device that has the same name. The name is only used when the stored device id no longer exists in Windows (driver reinstall).
- A `settings.json` that is not valid JSON at startup is copied to `settings.json.invalid` before defaults are used; before, the app overwrote it with defaults and the hand-edited settings were lost.
- The Epic Games manifests are read from `%ProgramData%` instead of a fixed `C:\ProgramData` path.
- Games with an executable path longer than 1024 characters are detected.
- The close delay no longer depends on the system clock, so a time change or time sync cannot shorten or stretch it.
- The tray menu shows the headphones glyph for the device chosen as headphones even when its name does not say so.

## [0.4.0] - 2026-12-10

### Added

- Selectable position of the game-closed prompt under **Settings > Prompt position** (new `PromptPosition` setting: `"top-right"`, `"top-left"`, `"top-center"`, `"bottom-right"`, `"bottom-left"`, `"bottom-center"`). The default `"top-right"` keeps the previous place. The choice is saved at once and a prompt that is open moves immediately.

### Changed

- The game-closed prompt is smaller (about 300 x 188 pixels at 100% scaling instead of 380 x 232), with smaller paddings and fonts; all texts stay readable in English and Turkish.

## [0.3.0] - 2026-12-10

### Added

- Selectable tray icon style under **Settings > Icon style** (new `IconStyle` setting: `"simple"`, `"a"`, `"b"`, `"c"`). The three logo designs A, B and C can now be used as the tray icon: the active device is full white, the other one is dimmed, and a grey badge shows that automatic switching is paused. The default `"simple"` keeps the previous icon.

### Changed

- Logo and program icon: design C (headphones whose right side is a speaker).

## [0.2.1] - 2026-12-10

### Changed

- Logo and program icon: headphones, two-way arrows and a speaker in one row, so the arrows sit between the two devices.

## [0.2.0] - 2026-12-10

First public release of AutoAudioSwitch.


### Added

- The user interface is available in English and Turkish. It follows the Windows display language, with a manual override under **Settings > Language / Dil** (new `Language` setting: `null` follows Windows, `"en"`, `"tr"`). All texts live in one `Strings` class (`AutoAudioSwitch.Core`), one table per language; unsupported languages fall back to English.

### Changed

- Removed **Settings > Open settings file** and **Settings > Reload settings from file** from the tray menu. Menu changes were already saved at once; hand edits of `settings.json` are now picked up automatically (file watcher, about 500 ms debounce, no balloon, one log line). An invalid or half-typed file keeps the current settings.
- The prompt's countdown sentence wraps to two lines when it is longer than the window.
- README screenshots are now English.
- Logo: headphones and a speaker with two-way arrows between them.
- Release files are built by GitHub Actions with `SHA256SUMS.txt` and a build provenance attestation; the workflow smoke-tests the installer (silent install and uninstall).

Earlier notes for this version:


### Added

- Automatic audio output switching to configured headphones when a game process starts, remembering the previous output device (`DeviceBeforeGameId`).
- Top-right, non-focus-stealing prompt (`PromptForm`) after the last game exits and the close debounce elapses, offering up to 3 output devices plus staying on headphones.
- Windows 11 style tray menu (`TrayMenu`) and prompt following the Windows dark or light app theme and accent color, with a dynamically rendered tray icon matching the taskbar theme.
- Left-click on the tray icon to toggle between headphones and speakers.
- Automatic game library discovery for Steam (`libraryfolders.vdf`), Epic Games Launcher (`.item` manifests), and Xbox (`XboxGames` folders on fixed drives), plus manual include/exclude lists via the tray menu or `settings.json`.
- First-run device guessing by name (`kulakl`/`headphone`/`headset`/`earphone` and `hoparl`/`speaker`) and automatic HKCU Run autostart setup (with startup path refresh when moved).
- Configurable close delay (`1`, `3`, `5`, `10` seconds in the menu), optional switching of the Windows communications audio role, pause toggle, and file logging in `%AppData%\AutoAudioSwitch\log.txt`.
- Settings from pre-release builds named GameAudioSwitcher are migrated.
- Per-user Inno Setup 6 installer (`AutoAudioSwitch-Setup-0.2.0.exe`), portable self-contained ZIP (`AutoAudioSwitch-0.2.0-win-x64.zip`), and GitHub Actions CI/release workflows.
