// SPDX-License-Identifier: GPL-3.0-or-later
namespace AutoAudioSwitch.Core;

/// <summary>An output device as the resolver sees it.</summary>
public readonly record struct DeviceInfo(string Id, string Name);

/// <param name="Id">Device id to store, or null when no device is assigned.</param>
/// <param name="Name">Device name to store.</param>
/// <param name="Changed">The stored values differ from the input and must be saved.</param>
/// <param name="RematchedByName">The stored id no longer exists and another device with the same name took its place.</param>
public readonly record struct ResolvedDevice(string? Id, string? Name, bool Changed, bool RematchedByName);

/// <summary>Name fragments that tell headphones from speakers (English and Turkish device names).</summary>
public static class DeviceHints
{
    public static readonly IReadOnlyList<string> Headphone = new[] { "kulakl", "headphone", "headset", "earphone" };

    public static readonly IReadOnlyList<string> Speaker = new[] { "hoparl", "speaker" };

    public static bool LooksLikeHeadphones(string? name) => Matches(name, Headphone);

    public static bool Matches(string? name, IReadOnlyList<string> hints) =>
        name is not null && hints.Any(h => name.Contains(h, StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// Keeps an assigned device (id plus name) in step with the devices Windows reports (pure logic, no audio calls).
/// </summary>
public static class DeviceResolver
{
    /// <param name="id">Stored device id, or null/empty when nothing is assigned.</param>
    /// <param name="name">Stored device name.</param>
    /// <param name="activeDevices">Devices that are connected and active right now.</param>
    /// <param name="hints">Name fragments used to guess an unassigned device.</param>
    /// <param name="idStillExists">
    /// Whether Windows still knows the stored id (for example an unplugged or disabled device). Such a device is only
    /// away for now and must keep its id; a device whose id is gone (driver reinstall) is looked up by name.
    /// </param>
    public static ResolvedDevice Resolve(
        string? id,
        string? name,
        IReadOnlyList<DeviceInfo> activeDevices,
        IReadOnlyList<string> hints,
        Func<string, bool> idStillExists)
    {
        if (!string.IsNullOrEmpty(id))
        {
            foreach (DeviceInfo device in activeDevices)
            {
                if (string.Equals(device.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return new ResolvedDevice(device.Id, device.Name, device.Name != name, false);
                }
            }

            if (name is not null && !idStillExists(id))
            {
                List<DeviceInfo> byName = activeDevices.Where(d => d.Name == name).ToList();
                if (byName.Count == 1)
                {
                    return new ResolvedDevice(byName[0].Id, byName[0].Name, true, true);
                }
            }

            return new ResolvedDevice(id, name, false, false);
        }

        List<DeviceInfo> guesses = activeDevices.Where(d => DeviceHints.Matches(d.Name, hints)).ToList();
        if (guesses.Count == 1)
        {
            return new ResolvedDevice(guesses[0].Id, guesses[0].Name, true, false);
        }

        return new ResolvedDevice(null, null, id is not null || name is not null, false);
    }
}
