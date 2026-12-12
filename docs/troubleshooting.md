# Troubleshooting

## Where the log is

The log file is located at:

```text
%AppData%\AutoAudioSwitch\log.txt
```

You can open it directly from the tray menu: **Settings > Open log** (*Ayarlar > Günlüğü aç*). When `log.txt` exceeds 1 MB, it is rotated to `log.txt.old`.

## Game is not detected

1. **Check the tray menu status:** Right-click the tray icon while the game is running. The second line of the header shows `Game running: <name>` (Turkish: `Oyun açık: <name>`) if detected, or `No game running` (`Oyun yok`) if not.
2. **Add the running app manually:** If the game has a visible window, open **Games > Add a running app as a game** (*Oyunlar > Çalışan uygulamayı oyun olarak ekle*) and click the game process. This adds its executable path to `ExtraGameExes`.
3. **Check library locations:** Automatic detection checks:
   - Steam libraries from `HKCU\SOFTWARE\Valve\Steam` (fallback: `HKLM\SOFTWARE\Valve\Steam`, 32-bit view) and `libraryfolders.vdf` (`steamapps\common\<game>`).
   - Epic Games manifests in `%ProgramData%\Epic\EpicGamesLauncher\Data\Manifests\*.item`.
   - GOG Galaxy and Ubisoft Connect install folders from the registry (`HKLM\SOFTWARE\GOG.com\Games\<id>\path`, `HKLM\SOFTWARE\Ubisoft\Launcher\Installs\<id>\InstallDir`, 32-bit view).
   - `<Drive>:\XboxGames\<game>` on fixed drives.
   If your game is in a custom folder (EA app, Battle.net, standalone, etc.), add the folder to `ExtraGameFolders` or the executable to `ExtraGameExes` in `settings.json`, and save the file; the app applies it automatically.
4. **Kernel anti-cheat or elevated processes:** AutoAudioSwitch runs without administrator rights and reads process paths using `PROCESS_QUERY_LIMITED_INFORMATION`. Games protected by kernel anti-cheat or running with restricted access may return no path and cannot be detected (this scenario is untested).

## Tray icon is hidden in the overflow area

Windows hides new notification area icons in the overflow menu (`^`) by default. Click `^` on the taskbar and drag the AutoAudioSwitch icon onto the taskbar next to the clock.

## Device does not switch

1. **Verify configured devices:** Right-click the tray icon and check **Settings > Headphone device** and **Settings > Speaker device** (*Ayarlar > Kulaklık aygıtı*, *Ayarlar > Hoparlör aygıtı*) to ensure both devices are selected.
2. **Check if automatic switching is paused:** If **Pause automatic switching** (*Otomatik geçişi duraklat*) is checked, uncheck it.
3. **Device disconnected:** If the headphones are not active when the game starts, you will see a notification (`Headphones not found. Sound will move to them when they connect.`; Turkish: `Kulaklık bulunamadı. Bağlanınca ses kulaklığa alınacak.`) and the app will switch once the device connects.
4. **Check `log.txt`:** Look for `SetDefaultEndpoint failed:` or `IPolicyConfig is unavailable:` messages.
5. **Discord / voice chat still on speakers:** Enable **Settings > Also switch the communications device** (*Ayarlar > İletişim aygıtını da değiştir*) (`SwitchCommunicationsRole: true`) so the Windows Communications audio role is switched too.

## Prompt is not shown when the game closes

1. **Close delay has not elapsed:** Wait for `CloseDebounceSeconds` (default `3` seconds, configurable under **Settings > Prompt delay** (*Ayarlar > Soru gecikmesi*)).
2. **Audio was already switched away from headphones:** If you manually switched to speakers (or another device) while the game was running, the app respects that choice and does not show the prompt when the game exits.
3. **No other output device available:** If only the headphone device is active, there is nothing else to switch to, so no prompt is shown.
4. **Another game process is still running:** Check **Games > Processes counted as games** (*Oyunlar > Oyun sayılan süreçler*) in the tray menu. If a background helper process inside the same game folder is still running, click it to ignore it (`ExcludedExes`).
