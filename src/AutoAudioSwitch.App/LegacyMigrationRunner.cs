// SPDX-License-Identifier: GPL-3.0-or-later
using AutoAudioSwitch.Core;
using Microsoft.Win32;

namespace AutoAudioSwitch.App;

/// <summary>Runs the one-time migration from the pre-release name (decisions live in <see cref="LegacyMigration"/>).</summary>
internal static class LegacyMigrationRunner
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>Call once at startup, before the settings are loaded.</summary>
    public static void Run()
    {
        MigrateSettings();
        MigrateAutostart();
    }

    private static void MigrateSettings()
    {
        try
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string oldFile = Path.Combine(appData, LegacyMigration.OldName, "settings.json");
            string newFile = Path.Combine(Log.DataFolder, "settings.json");
            if (LegacyMigration.ShouldCopySettings(File.Exists(newFile), File.Exists(oldFile)))
            {
                Directory.CreateDirectory(Log.DataFolder);
                File.Copy(oldFile, newFile, overwrite: false);
                Log.Write("Settings copied from the old " + LegacyMigration.OldName + " folder.");
            }
        }
        catch (Exception ex)
        {
            Log.Write("Could not migrate the settings: " + ex.Message);
        }
    }

    private static void MigrateAutostart()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key is null)
            {
                return;
            }

            object? raw = key.GetValue(LegacyMigration.OldName);
            string? oldValue = raw is null ? null : raw as string ?? string.Empty;

            AutostartMigration plan = LegacyMigration.DecideAutostart(oldValue, Environment.ProcessPath ?? string.Empty);
            if (plan.DeleteOldValue)
            {
                key.DeleteValue(LegacyMigration.OldName, throwOnMissingValue: false);
                if (plan.NewValue is not null)
                {
                    key.SetValue("AutoAudioSwitch", plan.NewValue, RegistryValueKind.String);
                }

                Log.Write("Startup entry moved from the old " + LegacyMigration.OldName + " name.");
            }
        }
        catch (Exception ex)
        {
            Log.Write("Could not migrate the startup entry: " + ex.Message);
        }
    }
}
