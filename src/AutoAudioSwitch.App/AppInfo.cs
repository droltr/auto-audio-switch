// SPDX-License-Identifier: GPL-3.0-or-later
namespace AutoAudioSwitch.App;

/// <summary>Facts about the running program.</summary>
internal static class AppInfo
{
    /// <summary>Program version, for example "0.4.0".</summary>
    public static string Version { get; } = ReadVersion();

    /// <summary>Informational version without the "+commit" suffix.</summary>
    private static string ReadVersion()
    {
        string? text = typeof(AppInfo).Assembly
            .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
            .FirstOrDefault()?.InformationalVersion;
        if (string.IsNullOrEmpty(text))
        {
            return typeof(AppInfo).Assembly.GetName().Version?.ToString(3) ?? "unknown";
        }

        int plus = text.IndexOf('+');
        return plus >= 0 ? text.Substring(0, plus) : text;
    }
}
