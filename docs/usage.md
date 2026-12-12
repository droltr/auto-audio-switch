# Usage

The user interface (tray menu, notifications, and game-closed prompt) is available in English and Turkish. It follows the Windows display language (Turkish when Windows is set to Turkish, English otherwise). To override it, open **Settings > Language / Dil** and choose **Windows default**, **English** or **Türkçe**; the choice is stored in the `Language` setting and applies at once. Menu labels in this guide are given in English, with the Turkish label in parentheses.

## Tray icon and left-click

- When the app starts, it places an icon in the Windows notification area (system tray). If Windows hides it in the overflow menu (`^`), drag it onto the taskbar to keep it visible.
- The icon shape reflects the currently active default output device:
  - **Headphones:** Active default device matches your configured `HeadphoneId`.
  - **Speaker:** Active default device matches your configured `SpeakerId`.
  - **Speaker with X:** Active default device is neither of the two (or no output device is active).
- The icon color adapts to the Windows taskbar theme (`SystemUsesLightTheme`).
- **Left-clicking** the tray icon immediately toggles the default output device between your configured headphones and speakers. If either device is not configured or not currently connected, a tray notification explains why it could not switch.

## First run and device selection

On first run (`FirstRunDone` is `false`) the app sets up autostart (portable copy; an installed copy leaves this to the installer) and shows a welcome notification. Device guessing is not limited to the first run: whenever a headphone or speaker ID is empty, the app tries to fill it by name:

1. The app inspects active Windows output devices and selects:
   - **Headphones** if exactly one device name contains `kulakl`, `headphone`, `headset`, or `earphone`.
   - **Speakers** if exactly one device name contains `hoparl` or `speaker`.
2. On first run a portable copy enables **Start with Windows** (*Windows ile başlat*, autostart at logon); an installed copy keeps the choice made in the setup wizard.
3. On first run it shows a tray balloon summarizing the selected devices.

To set or change devices manually at any time:

- Right-click the tray icon and open **Settings > Headphone device** (*Ayarlar > Kulaklık aygıtı*) to pick your headphones.
- Open **Settings > Speaker device** (*Ayarlar > Hoparlör aygıtı*) to pick your speakers.

## Tray menu reference

Right-click the tray icon to open the menu:

| Label (English / Turkish) | Meaning |
| --- | --- |
| Header (top, non-clickable) | Shows the active output device name and current status: `Game running: <names>`, `No game running` or `Automatic switching paused` (Turkish: `Oyun açık: <names>`, `Oyun yok`, `Otomatik geçiş duraklatıldı`). |
| Device list (radio items) | Lists all active Windows playback devices. Click any device to set it as the default output immediately. |
| `Pause automatic switching` / `Otomatik geçişi duraklat` | Pauses or resumes automatic switching. While paused, running games do not trigger switches, and any open prompt is dismissed. |
| `Games` / `Oyunlar` | Submenu for managing detected games and running apps. |
| `Games > Add a running app as a game` / `Oyunlar > Çalışan uygulamayı oyun olarak ekle` | Lists up to 25 running windowed apps (excluding Windows system folders and already-matched games). Click an app to add its executable path to `ExtraGameExes`. |
| `Games > Add a game from a file…` / `Oyunlar > Dosyadan oyun ekle…` | Opens a file dialog. The chosen program file is added to `ExtraGameExes`. |
| `Games > Find installed games automatically` / `Oyunlar > Kurulu oyunları otomatik bul` | On by default. When off, only the games you added yourself are followed (`AutoDetectGames` is `false`) and no game library is read. |
| `Games > Games you added (click to remove)` / `Oyunlar > Eklediğiniz oyunlar` | Lists your `ExtraGameExes` and `ExtraGameFolders` entries. Click one to remove it. |
| `Games > Processes counted as games (click to ignore)` / `Oyunlar > Oyun sayılan süreçler (yok saymak için tıklayın)` | Shown only while games are running. Lists detected game processes; click one to add its path to `ExcludedExes`. |
| `Settings` / `Ayarlar` | Submenu for device assignment and behavior. |
| `Settings > Headphone device` / `Ayarlar > Kulaklık aygıtı` | Radio list to assign the headphone device (`HeadphoneId` / `HeadphoneName`). |
| `Settings > Speaker device` / `Ayarlar > Hoparlör aygıtı` | Radio list to assign the speaker device (`SpeakerId` / `SpeakerName`). |
| `Settings > Prompt delay` / `Ayarlar > Soru gecikmesi` | Sets `CloseDebounceSeconds`: `Immediately (1 s)`, `3 s`, `5 s` or `10 s` (Turkish: `Hemen (1 sn)`, `3 sn`, `5 sn`, `10 sn`). |
| `Settings > Also switch the communications device` / `Ayarlar > İletişim aygıtını da değiştir` | Toggles `SwitchCommunicationsRole` (also switch the Windows Communications audio role). |
| `Settings > Start with Windows` / `Ayarlar > Windows ile başlat` | Toggles the `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\AutoAudioSwitch` entry. |
| `Settings > Language / Dil` | Choose `Windows default` (`Windows varsayılanı`), `English` or `Türkçe`; sets `Language` and applies at once. |
| `Settings > Icon style` / `Ayarlar > Simge stili` | Choose the tray icon: `Simple (active device)` (`Sade (etkin aygıt)`), `Logo A`, `Logo B` or `Logo C`; sets `IconStyle` and applies at once. The logo styles show the active device in full white and the other one dimmed; a grey badge means automatic switching is paused. |
| `Settings > Prompt position` / `Ayarlar > Soru penceresinin yeri` | Choose where the game-closed prompt appears: `Top right`, `Top left`, `Top centre`, `Bottom right`, `Bottom left`, `Bottom centre` (`Sağ üst`, `Sol üst`, `Üst orta`, `Sağ alt`, `Sol alt`, `Alt orta`); sets `PromptPosition` and applies at once. |
| `Settings > Open log` / `Ayarlar > Günlüğü aç` | Opens `%AppData%\AutoAudioSwitch\log.txt` in your default editor. |
| `Help` / `Yardım` | Shows the program version. `About AutoAudioSwitch` (`AutoAudioSwitch hakkında`) shows the version, a short description, the author, the license and the project page; `User guide` (`Kullanım kılavuzu`) opens this guide on GitHub. `Project page on GitHub` (`GitHub'da proje sayfası`), `Download the latest version` (`Son sürümü indir`) and the author entry open the public repository, its latest release and the author's GitHub profile in your default browser. |
| `Exit` / `Çıkış` | Exits AutoAudioSwitch. |

## Saving and editing settings

Every change you make in the tray menu is saved at once. You can also edit `%AppData%\AutoAudioSwitch\settings.json` by hand in any editor: the app watches the file and applies a saved edit automatically (a short note is written to the log). If the file is not valid JSON at that moment, for example while you are still typing, the current settings are kept.

## Adding and ignoring games

- **Add a running app:** Start the app/game so it has a visible window, then choose **Games > Add a running app as a game** (*Oyunlar > Çalışan uygulamayı oyun olarak ekle*) and click it. Its full path is added to `ExtraGameExes` (and removed from `ExcludedExes` if present).
- **Ignore a false positive:** While the process is running, open **Games** (*Oyunlar*) and click the process under **Processes counted as games (click to ignore)** (*Oyun sayılan süreçler (yok saymak için tıklayın)*). Its full path is added to `ExcludedExes` (and removed from `ExtraGameExes` if present).
- **Bulk rules:** Edit `ExtraGameFolders`, `ExcludedFolderNames`, or file-name-only entries in `settings.json`, and save the file. The app applies the change automatically within a second or so.

## Game-closed prompt

When the last running game exits and `CloseDebounceSeconds` (default `3` seconds) elapses while audio is still on headphones:

- A compact window appears on the primary screen's working area, in the top-right corner by default. Choose another place (top left, top centre, bottom right, bottom left, bottom centre) under **Settings > Prompt position**; the choice is saved at once, and a prompt that is already open moves immediately.
- It uses `ShowWithoutActivation`, `WS_EX_NOACTIVATE`, and `MA_NOACTIVATE` so it never steals keyboard focus from whatever you are doing.
- Title: **Game closed**; subtitle: **Where should the sound play?** (Turkish: *Oyun kapandı*, *Ses hangi aygıttan çıksın?*).
- Up to 3 device buttons are shown: first the device that was active before the game (`DeviceBeforeGameId`), then your configured speakers (`SpeakerId`), then other active output devices.
- The headphones themselves are never offered as a device button.
- Below the device buttons is **Stay on headphones** (*Kulaklıkta kal*).
- If no other output device is available, no prompt is shown.
- A progress bar counts down `PromptTimeoutSeconds` (default `30` seconds). If no button is clicked before the timer ends, the prompt closes and audio remains on headphones.
- If a new game starts or you change the default audio device through Windows while the prompt is open, the prompt closes automatically.
