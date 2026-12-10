# Installation

## Requirements

- Windows 10 or Windows 11 (64-bit, `x64compatible`).
- No separate .NET Desktop Runtime is required for release builds, because releases are published as self-contained single-file executables.

## Installing with the setup executable

1. Download `AutoAudioSwitch-Setup-0.2.0.exe` from [Releases](https://github.com/droltr/auto-audio-switch/releases/latest).
2. Run the setup executable.
   - **Per-user install:** Installs into `%LocalAppData%\Programs\AutoAudioSwitch` (`PrivilegesRequired=lowest`), so no administrator rights are required.
   - **Languages:** The setup wizard supports English and Turkish.
   - **Autostart task:** By default, the installer enables the **Start with Windows** (`autostart`) task, which writes `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\AutoAudioSwitch`.
   - **Start Menu:** Creates a shortcut under Start Menu programs (`AutoAudioSwitch`).
   - **Running instance:** Before copying files (and before uninstalling) the installer first asks a running copy to exit cleanly (`AutoAudioSwitch.exe --exit`), then force-closes any remaining `AutoAudioSwitch.exe` process of the current user by process name (`taskkill /f /im`), including a portable copy started from another folder. The installer also writes an `installed.marker` file next to the executable; with that marker present the app leaves the autostart choice to the installer instead of enabling it on first run. At the end of interactive setup it offers to launch the app (not offered in silent mode).

## Verifying a download

Release files are built by the release workflow of this repository on GitHub, not on a personal computer.

- **Checksum:** each release has a `SHA256SUMS.txt` file. Compare it with the hash of your download:

  ```powershell
  Get-FileHash -Algorithm SHA256 .\AutoAudioSwitch-Setup-0.2.0.exe
  ```

- **Build provenance:** each file has a signed attestation that proves it was built from this repository by GitHub Actions. With the [GitHub CLI](https://cli.github.com/):

  ```powershell
  gh attestation verify .\AutoAudioSwitch-Setup-0.2.0.exe --repo droltr/auto-audio-switch
  ```

### SmartScreen warning

The setup executable is not code-signed. Windows Defender SmartScreen may display a "Windows protected your PC" prompt. Click **More info** and **Run anyway** if you want to proceed, and optionally verify the file's SHA-256 checksum against `SHA256SUMS.txt` from the release page.

### Silent installation (Inno Setup switches)

The installer is built with Inno Setup 6 and supports standard Inno Setup command-line switches:

```powershell
# Silent install with default options (includes autostart)
.\AutoAudioSwitch-Setup-0.2.0.exe /VERYSILENT /SUPPRESSMSGBOXES

# Silent install without the autostart task (not tested)
.\AutoAudioSwitch-Setup-0.2.0.exe /VERYSILENT /SUPPRESSMSGBOXES /MERGETASKS="!autostart"
```

- `/VERYSILENT`: Runs the installer without showing wizard pages or progress windows.
- `/SUPPRESSMSGBOXES`: Suppresses message boxes during silent installation.
- `/MERGETASKS="!autostart"`: Deselects the `autostart` task, so the installer does not create the registry entry. An installed copy respects this choice: with the `installed.marker` file present, the app does not enable autostart on its first run.

The silent switches follow the Inno Setup documentation and have not been tested with this installer.

## Portable ZIP

1. Download `AutoAudioSwitch-0.2.0-win-x64.zip` from [Releases](https://github.com/droltr/auto-audio-switch/releases/latest).
2. Extract `AutoAudioSwitch.exe` into a permanent folder (for example, `C:\Tools\AutoAudioSwitch`).
3. Run `AutoAudioSwitch.exe`. On first run, it enables autostart pointing to its current path. At every startup it also checks the `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\AutoAudioSwitch` value: if the value exists and points to another executable (for example after you moved the file), it is rewritten to the running executable. A missing value is left missing. This also applies to a portable copy started while the installed version's entry exists: the entry is then redirected to the portable copy.

## Updating

Download and run the newer `AutoAudioSwitch-Setup-<version>.exe`. It force-closes any running instance, replaces the installed files in `%LocalAppData%\Programs\AutoAudioSwitch`, and preserves your existing configuration in `%AppData%\AutoAudioSwitch`.

## Uninstalling

Uninstall through Windows **Settings > Apps > Installed apps**. The installer creates no Start Menu uninstall shortcut.

- **Removed:** The application binary in `%LocalAppData%\Programs\AutoAudioSwitch`, the Start Menu shortcut, and the `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\AutoAudioSwitch` registry value (removed unconditionally after uninstall, even if the app re-created or rewrote it).
- **Kept on disk:** `%AppData%\AutoAudioSwitch` (`settings.json` and `log.txt`) is intentionally kept so your device selections, custom game lists, and logs are not lost. Delete `%AppData%\AutoAudioSwitch` manually if you want a complete cleanup.
