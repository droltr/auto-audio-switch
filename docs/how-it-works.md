# How It Works

## Data flow

1. **Startup (`Program.cs`, `TrayContext.cs`):**
   - Acquires a single-instance mutex (`Local\AutoAudioSwitch.SingleInstance`). If another instance is already running, the new process exits immediately.
   - Loads `%AppData%\AutoAudioSwitch\settings.json` via `SettingsStore.Load` (invalid JSON or unreadable files fall back to defaults, and an invalid file is first copied to `settings.json.invalid` so it is not lost; numeric settings are clamped). Every menu change is saved at once. While running, the app watches the settings file (`FileSystemWatcher`, debounced about 500 ms) and applies a hand edit silently, with one log line; its own writes are ignored, and an empty or invalid file keeps the current settings.
   - Initializes `AudioService` (Core Audio `IMMDeviceEnumerator` + `IMMNotificationClient`), `SwitchController`, and `LibraryScanner.BuildMatcher`.
   - Before the UI starts, `Autostart.RefreshPath()` rewrites an existing autostart entry that points to another executable.
   - Resolves configured device IDs (matching by name if an endpoint ID no longer exists), guesses unset headphones/speakers by name, and on first run enables autostart (portable copy only; an installed copy, marked by `installed.marker` next to the executable, leaves that choice to the installer).
2. **Polling (`_pollTimer`):**
   - Runs every `PollIntervalMs` milliseconds (default `1000` ms).
   - `ProcessWatcher.Scan` enumerates running PIDs and resolves executable paths for newly seen processes (plus re-checking known game PIDs on every scan to handle Windows PID reuse).
   - `GameMatcher.Match` maps each path to a `GameMatch(Key, Name)` or `null`.
   - Distinct game keys are passed to `SwitchController.Update(keys, DateTime.UtcNow)`.
   - Every 150 polls, `LibraryScanner.BuildMatcher` refreshes the library roots and folders in case new games were installed.
3. **Audio notifications (`_audioTimer`):**
   - Core Audio `IMMNotificationClient` callbacks arrive on Windows threads and marshal to the UI thread, debounced by 300 ms.
   - `TrayContext.HandleAudioChanged` refreshes the device list, runs `ResolveDevices()`, notifies `SwitchController.OnDevicesChanged()`, and updates the tray icon.

## State machine

`SwitchController` (`src/AutoAudioSwitch.Core/SwitchController.cs`) has three states:

- **`Idle`:** No game is running. When `runningGames.Count > 0`, transitions to `InGame`, saves the current default output device as `DeviceBeforeGameId` (if it is not already the headphones; an earlier record is kept otherwise), and switches to `HeadphoneId` (or sets `_pendingHeadphones = true` if the headphones are currently disconnected).
- **`InGame`:** At least one game is running, or the last game exited less than `CloseDebounceSeconds` ago.
  - Manual device changes made by the user during `InGame` are respected (the controller does not force headphones back on).
  - If `_pendingHeadphones` is true and headphones become available (detected on poll or `OnDevicesChanged`), it switches to headphones.
  - When `nowUtc - _lastGameSeenUtc >= CloseDebounceSeconds` and no games are running: if the current default output is still `HeadphoneId`, transitions to `Prompting` and shows `PromptForm`; otherwise transitions to `Idle` without prompting.
- **`Prompting`:** Waiting for the user to choose a device or click **Stay on headphones** (*Kulaklıkta kal*) (`OnPromptAnswered`), or for the timeout.
  - If a new game starts, the prompt is dismissed and state returns to `InGame`.
  - If the user switches away from headphones outside the app, `OnDevicesChanged` dismisses the prompt and returns to `Idle`.
  - If `Paused` becomes `true`, the prompt is dismissed and state returns to `Idle`.
  - If no other output device is available, `TrayContext` answers the prompt at once (no window) and the state returns to `Idle`.

## Game detection rules

`GameMatcher.Match(exePath)` normalizes slashes to `\` and compares case-insensitively in this order:

1. **Exclusions win first:** If the full path or file name matches `ExcludedExes` or `DefaultExcludedExeNames` (`UnityCrashHandler64.exe`, `UnityCrashHandler32.exe`, `CrashReportClient.exe`, `CrashReporter.exe`, `vc_redist.x64.exe`, `vc_redist.x86.exe`, `DXSETUP.exe`), return `null`.
2. **User includes:** If the full path or file name matches `ExtraGameExes`, return a match keyed by the full path.
3. **Single-game folders:** If the path is under an Epic `InstallLocation`, a GOG Galaxy or Ubisoft Connect install folder (registry, 32-bit view: `HKLM\SOFTWARE\GOG.com\Games\<id>\path`, `HKLM\SOFTWARE\Ubisoft\Launcher\Installs\<id>\InstallDir`) or an `ExtraGameFolders` entry, return a match keyed by that folder.
4. **Library roots:** If the path is under a Steam `steamapps\common` folder or a `<Drive>:\XboxGames` folder, take the immediate subfolder name as the game folder. Steam's own folder is always a library root, plus the libraries listed in `config\libraryfolders.vdf` (or `steamapps\libraryfolders.vdf` if that is missing). If that folder name is in `ExcludedFolderNames` or `DefaultExcludedFolderNames` (`Steamworks Shared`, `Steam Controller Configs`, `wallpaper_engine`, `SteamVR`, `Soundpad`, `Lossless Scaling`), return `null`; otherwise return a match keyed by `<root>\<gameFolder>`. (Files sitting directly in a root without a subfolder are ignored.)

With `AutoDetectGames` set to `false`, steps 3 and 4 use only the `ExtraGameFolders` entries: no Steam, Epic, GOG, Ubisoft or Xbox library is read, so only the user's own games count (the exclusions of step 1 still apply).

Because all processes under the same game folder share the same `Key`, a launcher handing off to a game binary inside the same library game folder does not trigger a false exit. (`ExcludedFolderNames` applies only to library roots, not to Epic, GOG, Ubisoft or `ExtraGameFolders` folders.)

## Undocumented `IPolicyConfig` interface and risk

Windows Core Audio provides documented APIs (`IMMDeviceEnumerator`) to list endpoints, read the default endpoint, and subscribe to change notifications, but **no documented public API to change the system default audio output device**.

Like other Windows audio utilities, `AutoAudioSwitch` uses the undocumented `IPolicyConfig` COM interface (`CLSID 870AF99C-171D-4F9E-AF0D-E63DF40C2BC9`, `IID F8679F50-850A-41CF-9C72-430F290290C8`) in `src/AutoAudioSwitch.App/Audio/CoreAudioInterop.cs` to call `SetDefaultEndpoint(deviceId, role)` for `ERole.Console`, `ERole.Multimedia`, and optionally `ERole.Communications`.

**Risk:** Because `IPolicyConfig` is undocumented, a future Windows update could change its vtable layout or remove it. If `PolicyConfigClientComObject` or `IPolicyConfig` becomes unavailable or returns an error `HRESULT`, `AudioService.SetDefaultOutput` catches `COMException` / `InvalidCastException` / `UnauthorizedAccessException`, logs the error, and returns `false` without crashing.

## Process access rights

`ProcessWatcher` enumerates process IDs using `EnumProcesses` (`psapi.dll`) and opens each process with `OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, ...)` (`0x1000`) to call `QueryFullProcessImageNameW`.

- No administrator privileges are requested.
- Game memory is never read or written.
- Protected processes (such as some kernel anti-cheat or system processes) that deny `PROCESS_QUERY_LIMITED_INFORMATION` return `null` from `ProcessPath.TryGet` and are skipped.

## Error handling

- Unhandled UI thread and AppDomain exceptions are caught in `Program.cs` and written to `%AppData%\AutoAudioSwitch\log.txt` without showing modal error dialogs that could steal focus from a game.
- Periodic polling, menu building, audio callbacks, and file writes are wrapped in `Guard(...)` or targeted `try/catch` blocks so transient failures (such as a process exiting mid-scan or a locked file) are logged or ignored rather than crashing the tray app.

## Source layout

- `src/AutoAudioSwitch.Core/`: Platform-independent logic (`AppSettings.cs`, `SwitchController.cs`, `GameMatcher.cs`, `AutostartPolicy.cs`, `LegacyMigration.cs`, `Strings.cs`, `Vdf.cs`, `GameLibraries.cs`).
- `src/AutoAudioSwitch.App/`: Windows Forms tray application:
  - `Program.cs`, `Autostart.cs`, `LegacyMigrationRunner.cs`, `Log.cs`
  - `Audio/`: `AudioService.cs`, `CoreAudioInterop.cs`
  - `Games/`: `LibraryScanner.cs`, `ProcessWatcher.cs`
  - `Ui/`: `TrayContext.cs`, `TrayMenu.cs`, `PromptForm.cs`, `FluentMenu.cs`, `Theme.cs`, `IconRenderer.cs`
- `installer/`: Inno Setup 6 script (`AutoAudioSwitch.iss`, built by `tools/build-installer.ps1`).
