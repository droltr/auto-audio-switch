// SPDX-License-Identifier: GPL-3.0-or-later
using AutoAudioSwitch.Core;
using Microsoft.Win32;

namespace AutoAudioSwitch.App;

/// <summary>Start at logon through the HKCU Run key. Needs no administrator rights.</summary>
internal static class Autostart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "AutoAudioSwitch";

    public static bool IsEnabled()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(ValueName) is string value &&
                   value.Contains(Environment.ProcessPath ?? "\0", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// When autostart is on but points to another executable (for example after the app was moved or
    /// reinstalled), rewrites it to the running executable. A missing value is left alone.
    /// </summary>
    public static void RefreshPath()
    {
        try
        {
            if (Environment.ProcessPath is not string exe)
            {
                return;
            }

            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            string? stored = key?.GetValue(ValueName) as string;
            string? updated = AutostartPolicy.RefreshedValue(stored, exe);
            if (key is not null && updated is not null)
            {
                key.SetValue(ValueName, updated, RegistryValueKind.String);
                Log.Write("Startup entry updated to the running executable.");
            }
        }
        catch (Exception ex)
        {
            Log.Write("Could not refresh the startup entry: " + ex.Message);
        }
    }

    public static void Set(bool enabled)
    {
        try
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled && Environment.ProcessPath is string exe)
            {
                key.SetValue(ValueName, "\"" + exe + "\"", RegistryValueKind.String);
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }
        }
        catch (Exception ex)
        {
            Log.Write("Could not change the startup entry: " + ex.Message);
        }
    }
}
