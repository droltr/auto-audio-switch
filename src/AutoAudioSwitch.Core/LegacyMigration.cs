// SPDX-License-Identifier: GPL-3.0-or-later
namespace AutoAudioSwitch.Core;

/// <summary>What to do with the autostart entry of a pre-release build named GameAudioSwitcher.</summary>
/// <param name="DeleteOldValue">Delete the old Run value.</param>
/// <param name="NewValue">Command to store under the new Run value name, or null when nothing must be written.</param>
public readonly record struct AutostartMigration(bool DeleteOldValue, string? NewValue);

/// <summary>
/// One-time migration decisions for users of pre-release builds named GameAudioSwitcher
/// (pure logic, no file or registry access).
/// </summary>
public static class LegacyMigration
{
    /// <summary>Old data folder name under %AppData%.</summary>
    public const string OldName = "GameAudioSwitcher";

    /// <summary>Copy the old settings file only when the new one does not exist yet and the old one does.</summary>
    public static bool ShouldCopySettings(bool newSettingsExist, bool oldSettingsExist)
    {
        return !newSettingsExist && oldSettingsExist;
    }

    /// <summary>
    /// When the old Run value exists it is deleted and the new value is created for the running executable,
    /// so autostart is kept. When the old value is missing nothing changes (a missing value means autostart is off).
    /// </summary>
    public static AutostartMigration DecideAutostart(string? oldRunValue, string currentExePath)
    {
        if (oldRunValue is null)
        {
            return new AutostartMigration(false, null);
        }

        string? newValue = string.IsNullOrWhiteSpace(currentExePath) ? null : "\"" + currentExePath + "\"";
        return new AutostartMigration(true, newValue);
    }
}
