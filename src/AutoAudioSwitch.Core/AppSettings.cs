// SPDX-License-Identifier: GPL-3.0-or-later
using System.Text.Json;

namespace AutoAudioSwitch.Core;

/// <summary>User settings plus the state that must survive a restart.</summary>
public sealed class AppSettings
{
    /// <summary>MMDevice endpoint id of the headphones.</summary>
    public string? HeadphoneId { get; set; }

    /// <summary>Kept to match by name when the id changes (driver reinstall).</summary>
    public string? HeadphoneName { get; set; }

    public string? SpeakerId { get; set; }

    public string? SpeakerName { get; set; }

    /// <summary>Extra executables treated as games: full path or bare file name.</summary>
    public List<string> ExtraGameExes { get; set; } = new();

    /// <summary>Extra folders that are each a single game.</summary>
    public List<string> ExtraGameFolders { get; set; } = new();

    /// <summary>Executables never treated as games: full path or bare file name.</summary>
    public List<string> ExcludedExes { get; set; } = new();

    /// <summary>Folder names under a library root that are not games.</summary>
    public List<string> ExcludedFolderNames { get; set; } = new();

    /// <summary>
    /// Whether installed games are found automatically (Steam, Epic Games, GOG, Ubisoft Connect, Xbox). When false only
    /// <see cref="ExtraGameExes"/> and <see cref="ExtraGameFolders"/> count as games.
    /// </summary>
    public bool AutoDetectGames { get; set; } = true;

    /// <summary>How long to wait after the last game process exits before asking.</summary>
    public int CloseDebounceSeconds { get; set; } = 3;

    /// <summary>How long the prompt waits for an answer. On timeout the device is left unchanged.</summary>
    public int PromptTimeoutSeconds { get; set; } = 30;

    public int PollIntervalMs { get; set; } = 1000;

    /// <summary>Whether the communications role (Discord etc.) is switched too.</summary>
    public bool SwitchCommunicationsRole { get; set; }

    public bool Paused { get; set; }

    /// <summary>The device that was active before the game; survives an app restart.</summary>
    public string? DeviceBeforeGameId { get; set; }

    public bool FirstRunDone { get; set; }

    /// <summary>UI language: null follows the Windows display language; otherwise "en" or "tr".</summary>
    public string? Language { get; set; }

    /// <summary>Tray icon style: "simple" (active device), "a", "b" or "c" (logo designs). Anything else means "simple".</summary>
    public string IconStyle { get; set; } = IconStyles.Simple;

    /// <summary>Where the game-closed prompt appears on the primary screen: see <see cref="PromptPositions"/>. Anything else means "top-right".</summary>
    public string PromptPosition { get; set; } = PromptPositions.TopRight;

    /// <summary>
    /// Takes over the user-editable values of <paramref name="loaded"/> in place, so every holder of this object sees them.
    /// App state that is not meant to be edited by hand (<see cref="DeviceBeforeGameId"/>, <see cref="FirstRunDone"/>) is kept.
    /// </summary>
    public void ApplyFrom(AppSettings loaded)
    {
        HeadphoneId = loaded.HeadphoneId;
        HeadphoneName = loaded.HeadphoneName;
        SpeakerId = loaded.SpeakerId;
        SpeakerName = loaded.SpeakerName;
        ExtraGameExes = loaded.ExtraGameExes;
        ExtraGameFolders = loaded.ExtraGameFolders;
        ExcludedExes = loaded.ExcludedExes;
        ExcludedFolderNames = loaded.ExcludedFolderNames;
        AutoDetectGames = loaded.AutoDetectGames;
        CloseDebounceSeconds = loaded.CloseDebounceSeconds;
        PromptTimeoutSeconds = loaded.PromptTimeoutSeconds;
        PollIntervalMs = loaded.PollIntervalMs;
        SwitchCommunicationsRole = loaded.SwitchCommunicationsRole;
        Paused = loaded.Paused;
        Language = loaded.Language;
        IconStyle = loaded.IconStyle;
        PromptPosition = loaded.PromptPosition;
    }
}

/// <summary>The tray icon styles a user can choose.</summary>
public static class IconStyles
{
    public const string Simple = "simple";

    public static readonly IReadOnlyList<string> All = new[] { Simple, "a", "b", "c" };

    /// <summary>The lower-case style name, or "simple" for null, empty and unknown values.</summary>
    public static string Normalize(string? style)
    {
        string value = style?.Trim().ToLowerInvariant() ?? "";
        return All.Contains(value) ? value : Simple;
    }
}

/// <summary>Decides what to do when the settings file changed on disk.</summary>
public sealed class SettingsFileWatchLogic
{
    private string? _lastWritten;

    /// <summary>Remember the text the app itself just wrote, so its own file event is not treated as an edit.</summary>
    public void RecordOwnWrite(string content) => _lastWritten = content;

    /// <summary>
    /// The settings to apply for the file content read after a change event, or null to keep the current ones:
    /// the content is the app's own last write, empty (editor still saving) or not valid JSON (user still typing).
    /// </summary>
    public AppSettings? Decide(string? content)
    {
        if (string.IsNullOrWhiteSpace(content) || string.Equals(content, _lastWritten, StringComparison.Ordinal))
        {
            return null;
        }

        return SettingsStore.TryParse(content, out AppSettings? parsed) ? parsed : null;
    }
}

public static class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static AppSettings Parse(string json)
    {
        try
        {
            return Sanitize(JsonSerializer.Deserialize<AppSettings>(json, Options) ?? new AppSettings());
        }
        catch (JsonException)
        {
            return new AppSettings();
        }
    }

    /// <summary>Like <see cref="Parse"/>, but reports invalid JSON instead of falling back to defaults.</summary>
    public static bool TryParse(string json, out AppSettings? settings)
    {
        try
        {
            AppSettings? raw = JsonSerializer.Deserialize<AppSettings>(json, Options);
            settings = raw is null ? null : Sanitize(raw);
            return settings is not null;
        }
        catch (JsonException)
        {
            settings = null;
            return false;
        }
    }

    public static string Serialize(AppSettings settings) => JsonSerializer.Serialize(settings, Options);

    /// <summary>Suffix of the copy <see cref="Load"/> keeps of a settings file it could not read.</summary>
    public const string InvalidCopySuffix = ".invalid";

    /// <summary>
    /// Loads the settings, or defaults when the file is missing or unreadable. A file that exists but is not valid
    /// JSON is first copied to "&lt;path&gt;.invalid", because the app saves soon after start and would otherwise
    /// overwrite the user's settings (for example after a typing mistake in a hand edit) with defaults.
    /// </summary>
    public static AppSettings Load(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return new AppSettings();
            }

            if (TryParse(File.ReadAllText(path), out AppSettings? settings))
            {
                return settings!;
            }

            File.Copy(path, path + InvalidCopySuffix, overwrite: true);
            return new AppSettings();
        }
        catch (IOException)
        {
            return new AppSettings();
        }
        catch (UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }

    /// <summary>Writes the settings and returns the exact text written.</summary>
    public static string Save(string path, AppSettings settings)
    {
        string? dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        string tmp = path + ".tmp";
        string text = Serialize(settings);
        File.WriteAllText(tmp, text);
        File.Move(tmp, path, overwrite: true);
        return text;
    }

    /// <summary>A hand-edited list can be null or hold null and blank entries; those are dropped.</summary>
    private static List<string> CleanList(List<string>? list) =>
        list is null ? new() : list.Where(e => !string.IsNullOrWhiteSpace(e)).ToList();

    private static AppSettings Sanitize(AppSettings s)
    {
        s.ExtraGameExes = CleanList(s.ExtraGameExes);
        s.ExtraGameFolders = CleanList(s.ExtraGameFolders);
        s.ExcludedExes = CleanList(s.ExcludedExes);
        s.ExcludedFolderNames = CleanList(s.ExcludedFolderNames);
        s.CloseDebounceSeconds = Math.Clamp(s.CloseDebounceSeconds, 0, 300);
        s.PromptTimeoutSeconds = Math.Clamp(s.PromptTimeoutSeconds, 5, 600);
        s.PollIntervalMs = Math.Clamp(s.PollIntervalMs, 500, 30000);
        s.Language = Strings.IsSupported(s.Language) ? s.Language!.Trim().ToLowerInvariant() : null;
        s.IconStyle = IconStyles.Normalize(s.IconStyle);
        s.PromptPosition = PromptPositions.Normalize(s.PromptPosition);
        return s;
    }
}
