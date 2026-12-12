// SPDX-License-Identifier: GPL-3.0-or-later
using System.Text.Json;

namespace AutoAudioSwitch.Core;

/// <summary>Extracts Steam library folders from libraryfolders.vdf text.</summary>
public static class SteamLibrary
{
    /// <summary>Returns the "steamapps\common" folder of every library.</summary>
    public static List<string> GetCommonFolders(string libraryFoldersVdf)
    {
        var result = new List<string>();
        VdfNode root = Vdf.Parse(libraryFoldersVdf);
        if (!root.Children.TryGetValue("libraryfolders", out VdfNode? folders) &&
            !root.Children.TryGetValue("LibraryFolders", out folders))
        {
            return result;
        }

        foreach ((string key, VdfNode node) in folders.Children)
        {
            string? path = null;
            if (node.IsObject)
            {
                if (node.Children.TryGetValue("path", out VdfNode? p) && !p.IsObject)
                {
                    path = p.Value;
                }
            }
            else if (int.TryParse(key, out _))
            {
                path = node.Value; // old format: "1" "D:\\SteamLibrary"
            }

            if (!string.IsNullOrWhiteSpace(path))
            {
                result.Add(PathText.Normalize(path) + @"\steamapps\common");
            }
        }

        return result;
    }
}

/// <summary>Reads Epic Games Launcher .item manifest files.</summary>
public static class EpicLibrary
{
    /// <summary>Returns InstallLocation from the manifest JSON, or null.</summary>
    public static string? ParseInstallLocation(string itemJson)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(itemJson);
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("InstallLocation", out JsonElement loc) &&
                loc.ValueKind == JsonValueKind.String)
            {
                string? value = loc.GetString();
                return string.IsNullOrWhiteSpace(value) ? null : PathText.Normalize(value);
            }
        }
        catch (JsonException)
        {
        }

        return null;
    }
}

/// <summary>Install folders that launchers keep in the registry (GOG Galaxy, Ubisoft Connect).</summary>
public static class LauncherLibrary
{
    /// <summary>
    /// The normalized install folder, or null when the value is missing or not a usable game folder: empty, relative
    /// or a bare drive root (every program on that drive would count as a game).
    /// </summary>
    public static string? CleanInstallFolder(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string folder = PathText.Normalize(value.Trim().Trim('"'));
        bool drivePath = folder.Length > 3 && char.IsAsciiLetter(folder[0]) && folder[1] == ':' && folder[2] == '\\';
        bool uncPath = folder.StartsWith(@"\\", StringComparison.Ordinal) && folder.Length > 2;
        return drivePath || uncPath ? folder : null;
    }
}

/// <summary>OS-independent text operations on Windows paths.</summary>
public static class PathText
{
    public static string Normalize(string path) => path.Trim().Replace('/', '\\').TrimEnd('\\');

    public static string FileName(string path)
    {
        string p = Normalize(path);
        int i = p.LastIndexOf('\\');
        return i < 0 ? p : p[(i + 1)..];
    }

    public static bool HasSeparator(string path) => path.Contains('\\') || path.Contains('/');

    public static bool IsUnder(string path, string folder) =>
        path.Length > folder.Length + 1 &&
        path.StartsWith(folder, StringComparison.OrdinalIgnoreCase) &&
        path[folder.Length] == '\\';
}
