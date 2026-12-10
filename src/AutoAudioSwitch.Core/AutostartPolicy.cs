// SPDX-License-Identifier: GPL-3.0-or-later
namespace AutoAudioSwitch.Core;

/// <param name="SetAutostart">Write the Run value now.</param>
/// <param name="ClaimStartsWithWindows">The first-run text may say the app starts with Windows.</param>
public readonly record struct FirstRunAutostart(bool SetAutostart, bool ClaimStartsWithWindows);

/// <summary>Decides whether the stored autostart command must be rewritten (pure, no registry access).</summary>
public static class AutostartPolicy
{
    /// <summary>
    /// Returns the command to store, or null when nothing must be written. A missing value means the user
    /// switched autostart off, so it stays missing; a value that already points to the running executable is kept.
    /// </summary>
    public static string? RefreshedValue(string? storedValue, string currentExePath)
    {
        if (string.IsNullOrWhiteSpace(storedValue) || string.IsNullOrWhiteSpace(currentExePath))
        {
            return null;
        }

        string? storedExe = ExtractExecutable(storedValue, currentExePath);
        if (storedExe is not null && string.Equals(storedExe, currentExePath, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return "\"" + currentExePath + "\"";
    }

    /// <summary>
    /// First-run decision. When the installer created its marker file, the installer's autostart checkbox owns
    /// the choice, so the app must not force the entry; the portable build (no marker) turns autostart on.
    /// </summary>
    /// <param name="installerMarkerPresent">The installer's marker file exists next to the executable.</param>
    /// <param name="autostartEnabled">The Run value currently points to this executable.</param>
    public static FirstRunAutostart DecideFirstRun(bool installerMarkerPresent, bool autostartEnabled)
    {
        bool set = !installerMarkerPresent;
        return new FirstRunAutostart(set, set || autostartEnabled);
    }

    private static string? ExtractExecutable(string value, string currentExePath)
    {
        string text = value.Trim();
        if (text.StartsWith('"'))
        {
            int end = text.IndexOf('"', 1);
            return end > 0 ? text.Substring(1, end - 1) : text.Substring(1);
        }

        // Unquoted: accept the current path followed by arguments, otherwise treat the whole text as the path.
        if (text.StartsWith(currentExePath + " ", StringComparison.OrdinalIgnoreCase))
        {
            return currentExePath;
        }

        return text;
    }
}
