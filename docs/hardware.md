# Hardware and Device Matching

## Reference system

Reference system for the hand verification on 2026-12-10 (see the Testing section of the [README](../README.md#testing)):

| Component | Value |
| --- | --- |
| Operating system | Windows 11 Pro (Insider build 26300) |
| .NET | .NET SDK 10.0.404 / .NET Runtime 10.0.15 |
| Headphones | SteelSeries Arctis Nova Pro Wireless |
| Speakers | Realtek USB2.0 Audio |
| Game libraries | Steam libraries on two drives, `XboxGames` folder |

## How devices are matched when their ID changes

Windows Core Audio identifies each playback endpoint by a string ID (`MMDevice.GetId`). A driver reinstall, Windows update, or moving a USB audio device to another port can assign a new endpoint ID while keeping the friendly name (`PKEY_Device_FriendlyName`).

To survive ID changes, `AppSettings` stores both the ID and the friendly name (`HeadphoneId` + `HeadphoneName`, `SpeakerId` + `SpeakerName`). When `TrayContext.ResolveDevices()` runs (at startup and on audio device change events):

1. If the stored `Id` is found among active output devices, it keeps that `Id` and updates the stored `Name` if the friendly name changed.
2. If the stored `Id` is **not** among the active devices but Windows still knows it (the device is unplugged, switched off or disabled), nothing changes: the device is only away. If Windows no longer knows the `Id` at all (for example after a driver reinstall), it searches active output devices for an exact match on the stored `Name`. If **exactly one** active device has that name, it updates the stored `Id` to the new ID, saves `settings.json`, and logs `Device id changed; matched by name: <name>`. (A Bluetooth device that was paired again can get a new ID while Windows keeps the old one as unplugged; choose it again in the tray menu then.)
3. If `Id` is `null` (for example on first run, or after you cleared it), it looks for active devices whose name contains any hint:
   - Headphone hints: `kulakl`, `headphone`, `headset`, `earphone`
   - Speaker hints: `hoparl`, `speaker`
   If **exactly one** device matches, it selects that device automatically.
4. If headphones and speakers end up pointing to the same ID, `SpeakerId` and `SpeakerName` are cleared so the two roles stay distinct.

## Other hardware

- **More than two output devices:** Supported by the code (`TrayMenu` lists all active outputs; `PromptForm` offers up to 3 devices), but **not yet tested** on a live system with more than two devices.
- **Disconnecting Bluetooth or wireless headsets:** When configured headphones are disconnected when a game starts, `SwitchController` waits in `InGame` with a pending switch and switches as soon as the device becomes active again. This behavior is covered by unit tests (`Missing_headphones_are_switched_to_when_they_appear`) but **not yet tested** on live Bluetooth hardware.
- **Multiple monitors and mixed DPI:** `Program.cs` sets `HighDpiMode.PerMonitorV2`, and `PromptForm` positions itself on the primary screen's working area. Multi-monitor and mixed-DPI setups are **not yet tested**.
