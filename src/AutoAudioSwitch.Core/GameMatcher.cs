// SPDX-License-Identifier: GPL-3.0-or-later
namespace AutoAudioSwitch.Core;

/// <summary>Says which game a process belongs to. Key is the same for every process of one game.</summary>
public readonly record struct GameMatch(string Key, string Name);

/// <summary>Matches an executable path against game libraries and the user's lists.</summary>
public sealed class GameMatcher
{
    /// <summary>Known folders in a library root that are not games.</summary>
    public static readonly string[] DefaultExcludedFolderNames =
    {
        "Steamworks Shared",
        "Steam Controller Configs",
        "wallpaper_engine",
        "SteamVR",
        "Soundpad",
        "Lossless Scaling",
    };

    /// <summary>Known helpers that run from a game folder but are not the game.</summary>
    public static readonly string[] DefaultExcludedExeNames =
    {
        "UnityCrashHandler64.exe",
        "UnityCrashHandler32.exe",
        "CrashReportClient.exe",
        "CrashReporter.exe",
        "vc_redist.x64.exe",
        "vc_redist.x86.exe",
        "DXSETUP.exe",
    };

    private readonly List<string> _libraryRoots;
    private readonly List<string> _gameFolders;
    private readonly HashSet<string> _includePaths = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _includeNames = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _excludePaths = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _excludeNames = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _excludeFolderNames = new(StringComparer.OrdinalIgnoreCase);

    /// <param name="libraryRoots">Roots whose every subfolder is a separate game (e.g. steamapps\common, XboxGames).</param>
    /// <param name="gameFolders">Folders that are each a single game (e.g. an Epic InstallLocation).</param>
    public GameMatcher(
        IEnumerable<string> libraryRoots,
        IEnumerable<string> gameFolders,
        IEnumerable<string> includeExes,
        IEnumerable<string> excludeExes,
        IEnumerable<string> excludeFolderNames)
    {
        _libraryRoots = Clean(libraryRoots);
        _gameFolders = Clean(gameFolders);
        Split(includeExes, _includePaths, _includeNames);
        Split(excludeExes.Concat(DefaultExcludedExeNames), _excludePaths, _excludeNames);
        foreach (string name in excludeFolderNames.Concat(DefaultExcludedFolderNames))
        {
            if (!string.IsNullOrWhiteSpace(name))
            {
                _excludeFolderNames.Add(name.Trim());
            }
        }
    }

    /// <summary>
    /// The matcher for these settings. The detected libraries are used only while
    /// <see cref="AppSettings.AutoDetectGames"/> is on; the user's own games, folders and exclusions always apply.
    /// </summary>
    /// <param name="detectedLibraryRoots">Library roots found on this PC (Steam, Xbox).</param>
    /// <param name="detectedGameFolders">Single-game folders found on this PC (Epic Games, GOG, Ubisoft Connect).</param>
    public static GameMatcher FromSettings(
        AppSettings settings,
        IEnumerable<string> detectedLibraryRoots,
        IEnumerable<string> detectedGameFolders)
    {
        bool detect = settings.AutoDetectGames;
        return new GameMatcher(
            detect ? detectedLibraryRoots : Array.Empty<string>(),
            detect ? settings.ExtraGameFolders.Concat(detectedGameFolders) : settings.ExtraGameFolders,
            settings.ExtraGameExes,
            settings.ExcludedExes,
            settings.ExcludedFolderNames);
    }

    public GameMatch? Match(string? exePath)
    {
        if (string.IsNullOrWhiteSpace(exePath))
        {
            return null;
        }

        string path = PathText.Normalize(exePath);
        string fileName = PathText.FileName(path);

        if (_excludePaths.Contains(path) || _excludeNames.Contains(fileName))
        {
            return null;
        }

        if (_includePaths.Contains(path) || _includeNames.Contains(fileName))
        {
            return new GameMatch(path, StripExtension(fileName));
        }

        foreach (string folder in _gameFolders)
        {
            if (PathText.IsUnder(path, folder))
            {
                return new GameMatch(folder, PathText.FileName(folder));
            }
        }

        foreach (string root in _libraryRoots)
        {
            if (!PathText.IsUnder(path, root))
            {
                continue;
            }

            string rest = path[(root.Length + 1)..];
            int sep = rest.IndexOf('\\');
            if (sep <= 0)
            {
                continue; // file sits directly in the root: not part of a game folder
            }

            string gameFolder = rest[..sep];
            if (_excludeFolderNames.Contains(gameFolder))
            {
                return null;
            }

            return new GameMatch(root + "\\" + gameFolder, gameFolder);
        }

        return null;
    }

    private static List<string> Clean(IEnumerable<string> paths) =>
        paths.Where(p => !string.IsNullOrWhiteSpace(p))
             .Select(PathText.Normalize)
             .Where(p => p.Length > 0)
             .Distinct(StringComparer.OrdinalIgnoreCase)
             .ToList();

    private static void Split(IEnumerable<string> entries, HashSet<string> paths, HashSet<string> names)
    {
        foreach (string entry in entries)
        {
            if (string.IsNullOrWhiteSpace(entry))
            {
                continue;
            }

            if (PathText.HasSeparator(entry))
            {
                paths.Add(PathText.Normalize(entry));
            }
            else
            {
                names.Add(entry.Trim());
            }
        }
    }

    private static string StripExtension(string fileName)
    {
        int dot = fileName.LastIndexOf('.');
        return dot > 0 ? fileName[..dot] : fileName;
    }
}
