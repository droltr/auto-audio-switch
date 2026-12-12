<p align="center"><img src="docs/images/logo.png" width="128" alt="AutoAudioSwitch logo"></p>

# AutoAudioSwitch

[![License: GPL-3.0-or-later](https://img.shields.io/github/license/droltr/auto-audio-switch)](LICENSE)
[![Latest Release](https://img.shields.io/github/v/release/droltr/auto-audio-switch)](https://github.com/droltr/auto-audio-switch/releases/latest)
[![Release workflow](https://github.com/droltr/auto-audio-switch/actions/workflows/release.yml/badge.svg)](https://github.com/droltr/auto-audio-switch/actions/workflows/release.yml)

A small Windows tray widget that switches the default audio output to headphones when a game starts and, after the game closes, asks in a screen corner (top right by default) which device to switch to. The user interface is available in English and Turkish.

> **Status:** first public release series (0.2.x). The installer and the portable ZIP are built by this repository's release workflow on GitHub, with SHA-256 checksums and a signed build provenance attestation (see [Verifying a download](docs/installation.md#verifying-a-download)). The files are not code-signed.

Contents: [Purpose](#purpose) | [Tested system](#tested-system) | [How it works](#how-it-works) | [Installation](#installation) | [Configuration](#configuration) | [Usage](#usage) | [Game detection](#game-detection) | [Testing](#testing) | [Building from source](#building-from-source) | [Links](#links) | [Documentation](#documentation) | [Contributing](#contributing) | [Security](#security) | [Privacy](#privacy) | [Acknowledgements](#acknowledgements) | [License](#license)

## Purpose

AutoAudioSwitch keeps audio on headphones while a game is running, even if you Alt-Tab to another window, because it monitors running game processes rather than window focus. When the last game process exits and a short close delay passes, a non-focus-stealing prompt appears on the screen (top right by default, selectable) so you can switch back to your previous device (or speakers) with a single click, or stay on headphones.

## Tested system

Reference system used for the hand verification on 2026-12-10 (see [Testing](#testing)):

| Component | Details |
| --- | --- |
| Operating system | Windows 11 Pro (Insider build 26300) |
| .NET | .NET SDK 10.0.404 / .NET Runtime 10.0.15 |
| Headphones | SteelSeries Arctis Nova Pro Wireless |
| Speakers | Realtek USB2.0 Audio |
| Game libraries | Steam libraries on two drives, `XboxGames` folder (no Epic game installed) |

## How it works

In short:

1. AutoAudioSwitch sits in the notification area (next to the clock) and checks the running programs about once a second.
2. A program counts as a game when its executable is inside a Steam, Epic Games, GOG Galaxy, Ubisoft Connect or Xbox (`XboxGames`) library folder, or when you added it yourself from the tray menu.
3. When a game starts, the app remembers the current output device and makes your headphones the Windows default output.
4. The headphones stay active for as long as any game is running, also when the game is in the background or minimized.
5. When the last game has closed (and stayed closed for a few seconds), a small window appears (top right by default) and asks where the sound should play. It never takes keyboard focus, and it closes by itself after 30 seconds, leaving the headphones active.
6. The tray icon shows a headphone or a speaker, depending on which device is active. A left click on it switches between the two at any time.

Nothing runs as a Windows service and no administrator rights are needed. The details are in [docs/how-it-works.md](docs/how-it-works.md) (data flow, detection rules, the audio interface used) and [docs/usage.md](docs/usage.md) (every menu item and the prompt).

The core state machine in `SwitchController` has three states (`Idle`, `InGame`, `Prompting`) and only changes the default audio device when a game starts or when you answer the prompt:

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> InGame : game process detected, remember previous device, switch to headphones
    InGame --> Prompting : no game for CloseDebounceSeconds and default output is still the headphones
    InGame --> Idle : no game for CloseDebounceSeconds and default output is not the headphones
    Prompting --> Idle : user picks a device or Stay on headphones, timeout, or device changed elsewhere
    Prompting --> InGame : new game process detected, prompt dismissed
    InGame --> Idle : paused
    Prompting --> Idle : paused, prompt dismissed
```

If no other output device is available when the prompt would appear, no prompt is shown and the state returns to `Idle` at once.

- While `InGame`, if you manually switch to another audio device, the app respects that change and does not force headphones back on.
- If headphones are disconnected when a game starts, the app waits and switches to them automatically as soon as they become active.
- The tray menu and prompt follow the Windows app theme (dark or light) and Windows accent color.

### Screenshots

| Tray menu (dark) | Tray menu (light) | Settings submenu (dark) |
| --- | --- | --- |
| ![Tray menu in dark theme](docs/images/menu-dark.png) | ![Tray menu in light theme](docs/images/menu-light.png) | ![Settings submenu in dark theme](docs/images/menu-settings-dark.png) |

| Prompt (dark) | Prompt (light) |
| --- | --- |
| ![Prompt in dark theme](docs/images/prompt-dark.png) | ![Prompt in light theme](docs/images/prompt-light.png) |

## Installation

### Requirements

- Windows 10 or Windows 11 (64-bit, `x64compatible`).
- No separate .NET installation is required for the release builds, which are published as self-contained single-file executables.

Release downloads (installer and portable ZIP) are available only once a release has been published on the [Releases](https://github.com/droltr/auto-audio-switch/releases) page. Before that, follow [Building from source](#building-from-source).

### Installer (recommended)

1. Download `AutoAudioSwitch-Setup-<version>.exe` (for example `AutoAudioSwitch-Setup-0.2.0.exe`) from [Releases](https://github.com/droltr/auto-audio-switch/releases/latest).
2. Run the setup executable. It installs per-user into `%LocalAppData%\Programs\AutoAudioSwitch` without administrator rights, creates a Start Menu shortcut, and registers autostart at logon (the "Start with Windows" task is selected by default and can be cleared).
3. Because the setup executable is not code-signed, Windows SmartScreen may show a "Windows protected your PC" warning. Choose **More info** and **Run anyway** if you trust the download, or verify its SHA-256 hash against `SHA256SUMS.txt` on the release page.

### Portable ZIP

Download `AutoAudioSwitch-<version>-win-x64.zip` from [Releases](https://github.com/droltr/auto-audio-switch/releases/latest), extract `AutoAudioSwitch.exe` into a permanent folder, and run it. If an autostart entry already exists and points to another path, the app rewrites it to the running executable at every startup.

### Updating and uninstalling

- **Update:** Download and run the newer setup executable. It force-closes every running `AutoAudioSwitch.exe` process of the current user (by process name) and replaces the files while keeping your settings.
- **Uninstall:** Use Windows **Settings > Apps > Installed apps**. Uninstalling removes the app, Start Menu shortcut, and the autostart registry entry, while keeping `%AppData%\AutoAudioSwitch` so your settings are preserved.

See [docs/installation.md](docs/installation.md) for silent install switches and full details.

## Configuration

Settings are stored in `%AppData%\AutoAudioSwitch\settings.json`. Everything you change in the tray menu is saved at once. If you edit the file by hand, the app notices the change and applies it automatically, without a restart and without a menu step; while the file is invalid or half-typed, the current settings stay in effect.

| Key | Default | Meaning |
| --- | --- | --- |
| `HeadphoneId` | `null` | MMDevice endpoint ID of the headphones. |
| `HeadphoneName` | `null` | Friendly name of the headphones, used to re-match if the device ID changes. |
| `SpeakerId` | `null` | MMDevice endpoint ID of the speakers. |
| `SpeakerName` | `null` | Friendly name of the speakers, used to re-match if the device ID changes. |
| `ExtraGameExes` | `[]` | Extra executables treated as games (full path or bare file name). |
| `ExtraGameFolders` | `[]` | Extra folders that are each treated as a single game. |
| `ExcludedExes` | `[]` | Executables never treated as games (full path or bare file name). |
| `ExcludedFolderNames` | `[]` | Folder names under a library root that are not games. |
| `AutoDetectGames` | `true` | Find installed games automatically (Steam, Epic Games, GOG Galaxy, Ubisoft Connect, Xbox). With `false` only `ExtraGameExes` and `ExtraGameFolders` count as games, and no library is read. |
| `CloseDebounceSeconds` | `3` | Seconds to wait after the last game process exits before showing the prompt (clamped to `0`..`300`). |
| `PromptTimeoutSeconds` | `30` | Seconds the prompt waits for an answer before closing and leaving headphones active (clamped to `5`..`600`). |
| `PollIntervalMs` | `1000` | Process scan interval in milliseconds (clamped to `500`..`30000`). |
| `SwitchCommunicationsRole` | `false` | Whether the Windows communications audio role (e.g., Discord) is switched along with console and multimedia roles. |
| `Paused` | `false` | Whether automatic switching is paused. |
| `DeviceBeforeGameId` | `null` | Device ID that was active before the current/last game; survives an app restart. |
| `Language` | `null` | UI language: `null` follows the Windows display language, `"en"` is English, `"tr"` is Turkish. An unknown value is treated as `null`. Also selectable in the tray menu (**Settings > Language / Dil**). |
| `IconStyle` | `"simple"` | Tray icon style: `"simple"` (plain headphones or speaker glyph), or the logo designs `"a"`, `"b"`, `"c"` (the active device in full white, the other dimmed, grey badge while paused). Case-insensitive; an unknown value is treated as `"simple"`. Also selectable in the tray menu (**Settings > Icon style**). |
| `PromptPosition` | `"top-right"` | Where the game-closed prompt appears on the primary screen: `"top-right"`, `"top-left"`, `"top-center"`, `"bottom-right"`, `"bottom-left"` or `"bottom-center"`. Case-insensitive; an unknown value is treated as `"top-right"`. Also selectable in the tray menu (**Settings > Prompt position**); an open prompt moves at once. |
| `FirstRunDone` | `false` | Whether the first-run autostart setup and welcome notification have already run. Devices that are not configured are guessed by name whenever their ID is empty. |

The log file is stored at `%AppData%\AutoAudioSwitch\log.txt` (rotated to `log.txt.old` when it exceeds 1 MB).

## Usage

The UI is available in English and Turkish. It follows the Windows display language (Turkish when Windows is set to Turkish, English otherwise); choose **Settings > Language / Dil** to override it (**Windows default**, **English**, **Türkçe**). Menu labels below are given in English, with the Turkish label in parentheses.

- **Tray icon:** Shows headphones, speakers, or a speaker with an X when another device (or none) is the default output. Drag it from the taskbar overflow area (`^`) onto the taskbar to keep it visible.
- **Left-click:** Toggles the default output between your configured headphones and speakers.
- **Right-click menu:**
  - Header (non-clickable): Displays the active output device and status (`Game running: ...`, `No game running` or `Automatic switching paused`; Turkish: `Oyun açık: ...`, `Oyun yok`, `Otomatik geçiş duraklatıldı`).
  - Output device list: Radio buttons for all active Windows audio output devices; click any device to make it the default.
  - **Pause automatic switching** (*Otomatik geçişi duraklat*): Pauses or resumes automatic game switching.
  - **Games** (*Oyunlar*):
    - **Add a running app as a game** (*Çalışan uygulamayı oyun olarak ekle*): Lists up to 25 running windowed applications (outside the Windows folder and not yet matched as games); click one to add it to `ExtraGameExes`.
    - **Add a game from a file…** (*Dosyadan oyun ekle…*): Opens a file dialog; the chosen program file is added to `ExtraGameExes`.
    - **Find installed games automatically** (*Kurulu oyunları otomatik bul*): On by default. Turn it off to follow only the games you added yourself (`AutoDetectGames`).
    - **Games you added (click to remove)** (*Eklediğiniz oyunlar*): Lists the `ExtraGameExes` and `ExtraGameFolders` entries; click one to remove it.
    - **Processes counted as games (click to ignore)** (*Oyun sayılan süreçler (yok saymak için tıklayın)*): Shown when games are running; click a process to add it to `ExcludedExes`.
  - **Settings** (*Ayarlar*):
    - **Headphone device** (*Kulaklık aygıtı*): Choose the headphone device.
    - **Speaker device** (*Hoparlör aygıtı*): Choose the speaker device.
    - **Prompt delay** (*Soru gecikmesi*): Choose the close delay (`Immediately (1 s)`, `3 s`, `5 s`, `10 s`; Turkish `Hemen (1 sn)`, `3 sn`, `5 sn`, `10 sn`).
    - **Also switch the communications device** (*İletişim aygıtını da değiştir*): Toggle `SwitchCommunicationsRole`.
    - **Start with Windows** (*Windows ile başlat*): Toggle starting with Windows (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`).
    - **Language / Dil**: Choose **Windows default** (*Windows varsayılanı*), **English** or **Türkçe**; applies at once and sets `Language`.
    - **Icon style** (*Simge stili*): Choose **Simple (active device)** (*Sade (etkin aygıt)*), **Logo A**, **Logo B** or **Logo C**; applies at once and sets `IconStyle`.
    - **Prompt position** (*Soru penceresinin yeri*): Choose **Top right**, **Top left**, **Top centre**, **Bottom right**, **Bottom left** or **Bottom centre** (*Sağ üst*, *Sol üst*, *Üst orta*, *Sağ alt*, *Sol alt*, *Alt orta*); applies at once and sets `PromptPosition`.
    - **Open log** (*Günlüğü aç*): Open `log.txt` in the default editor.
  - **Help** (*Yardım*): Shows the program version. **About AutoAudioSwitch** (*AutoAudioSwitch hakkında*) opens a small box with the version, a short description, the author, the license and the project page. **User guide** (*Kullanım kılavuzu*), **Project page on GitHub** (*GitHub'da proje sayfası*), **Download the latest version** (*Son sürümü indir*) and the author entry open in your default browser.
  - **Exit** (*Çıkış*): Exit the application.
- **Game-closed prompt:** Appears at the chosen `PromptPosition` (default top right) with title **Game closed** and subtitle **Where should the sound play?** (Turkish: *Oyun kapandı*, *Ses hangi aygıttan çıksın?*). It never takes keyboard focus. It offers up to 3 device buttons (starting with the pre-game device, then speakers, then other outputs) plus **Stay on headphones** (*Kulaklıkta kal*), and closes automatically after `PromptTimeoutSeconds` (default 30 seconds).

See [docs/usage.md](docs/usage.md) for a full walkthrough.

## Game detection

A running process is treated as a game if it is not in the exclusion lists and matches one of the following:

- Located under `steamapps\common\<game>` in any Steam library (Steam path from `HKCU\SOFTWARE\Valve\Steam` or, as a fallback, `HKLM\SOFTWARE\Valve\Steam` in the 32-bit registry view; further libraries from `libraryfolders.vdf`).
- Located inside an Epic Games `InstallLocation` read from `%ProgramData%\Epic\EpicGamesLauncher\Data\Manifests\*.item`.
- Located inside a GOG Galaxy or Ubisoft Connect install folder read from the registry (32-bit view: `HKLM\SOFTWARE\GOG.com\Games\<id>\path`, `HKLM\SOFTWARE\Ubisoft\Launcher\Installs\<id>\InstallDir`).
- Located under `<Drive>:\XboxGames\<game>` on any fixed drive.
- Added manually via `ExtraGameExes` or `ExtraGameFolders`.

Built-in exclusions ignore common non-game folders (`Steamworks Shared`, `Steam Controller Configs`, `wallpaper_engine`, `SteamVR`, `Soundpad`, `Lossless Scaling`) and helper executables (`UnityCrashHandler64.exe`, `UnityCrashHandler32.exe`, `CrashReportClient.exe`, `CrashReporter.exe`, `vc_redist.x64.exe`, `vc_redist.x86.exe`, `DXSETUP.exe`).

## Testing

- **Automated unit tests:** 90 tests, all passing (VDF and library parsing, game matching, settings, the switching state machine, autostart decisions, name migration, localization, settings file watching). The automated tests are not part of this repository.
- **Automated installer check:** the release workflow installs the setup executable silently on a clean GitHub Windows runner, checks the installed files and the autostart entry, uninstalls it and checks that both are gone.
- **Verified by hand (2026-12-10, reference system):** four items. The tray icon appears; left-click toggles headphones and speakers; first run picks both devices by name and adds the autostart entry; closing a Steam game shows the prompt.
- **Not tested:**
  - Windows 10
  - Epic Games and Xbox (`XboxGames`) game detection on a live system
  - More than two audio output devices
  - Bluetooth headphones that disconnect and reconnect
  - Multiple monitors and mixed DPI scaling
  - Light theme on a live desktop (verified only in offscreen renders)
  - The interactive installer wizard and an update over an existing installation (only silent install and uninstall are checked automatically)
  - Games protected by kernel anti-cheat
  - The `/MERGETASKS` silent-install switch
  - The portable ZIP
  - The autostart path refresh at startup on a live system (only the decision logic is unit tested)
  - Tray menu items, settings reload and the include/exclude lists on a live desktop
  - Pause, the communications role switch and the prompt timeout on a live system
  - The tray menu's working-area position fix (`KeepMenuInWorkingArea`) on a live desktop

## Building from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows (and Inno Setup 6.3 or newer to compile the installer).

```powershell
# Build the app
dotnet build src/AutoAudioSwitch.App/AutoAudioSwitch.App.csproj -c Release

# Build portable ZIP and installer (use -SkipInstaller if Inno Setup 6.3 or newer is not installed)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/build-installer.ps1
```

## Links

- Project page (source code and documentation): <https://github.com/droltr/auto-audio-switch>
- Downloads (installer and portable ZIP): <https://github.com/droltr/auto-audio-switch/releases/latest>
- Author: [droltr](https://github.com/droltr)

The same links are in the tray menu under **Help** (*Yardım*).

## Documentation

- [Installation guide](docs/installation.md)
- [Usage guide](docs/usage.md)
- [How it works](docs/how-it-works.md)
- [Hardware and device matching](docs/hardware.md)
- [Troubleshooting](docs/troubleshooting.md)

## Contributing

This repository is published as source and releases. Issues and pull requests are not enabled. Security reports go through the private vulnerability reporting form (see [SECURITY.md](SECURITY.md)).

## Security

See [SECURITY.md](SECURITY.md) for supported versions and how to report vulnerabilities privately.

## Privacy

- **No network access and no telemetry:** AutoAudioSwitch makes zero network calls. The **Help** menu links only hand a fixed address to your default browser when you click one. A text search of `src/` and `tools/` found no HTTP, socket, or telemetry APIs, and the two app projects have no NuGet package references.
- **Local storage only:** All state is stored locally in `%AppData%\AutoAudioSwitch\settings.json` and `%AppData%\AutoAudioSwitch\log.txt`, plus the optional logon entry in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.

## Acknowledgements

See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for third-party components, test dependencies, and references used for the undocumented `IPolicyConfig` COM interface (`Sunshine` and `com-policy-config` 0.6.0).

## License

Copyright (C) droltr. Licensed under the [GPL-3.0-or-later](LICENSE) license.
