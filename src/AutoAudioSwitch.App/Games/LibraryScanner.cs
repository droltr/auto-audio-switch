// SPDX-License-Identifier: GPL-3.0-or-later
using Microsoft.Win32;
using AutoAudioSwitch.Core;

namespace AutoAudioSwitch.App.Games;

/// <summary>Finds the game libraries on this PC and builds the matcher.</summary>
internal static class LibraryScanner
{
    private const string GogGamesKey = @"SOFTWARE\GOG.com\Games";
    private const string UbisoftInstallsKey = @"SOFTWARE\Ubisoft\Launcher\Installs";

    // %ProgramData% is not always on drive C.
    private static readonly string EpicManifestFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "Epic", "EpicGamesLauncher", "Data", "Manifests");

    private static int _lastRoots = -1;
    private static int _lastFolders = -1;

    public static GameMatcher BuildMatcher(AppSettings settings)
    {
        var roots = new List<string>();
        var folders = new List<string>();

        // With automatic detection off nothing is read from the registry or the disk.
        if (settings.AutoDetectGames)
        {
            roots.AddRange(FindSteamCommonFolders());
            roots.AddRange(FindXboxRoots());
            folders.AddRange(FindEpicInstallLocations());
            folders.AddRange(FindRegistryInstallFolders(GogGamesKey, "path", "GOG"));
            folders.AddRange(FindRegistryInstallFolders(UbisoftInstallsKey, "InstallDir", "Ubisoft Connect"));
        }

        // Log only when the numbers change, so periodic refreshes do not fill the log.
        if (roots.Count != _lastRoots || folders.Count != _lastFolders)
        {
            _lastRoots = roots.Count;
            _lastFolders = folders.Count;
            Log.Write(settings.AutoDetectGames
                ? $"Libraries: {roots.Count} roots, {folders.Count} game folders."
                : "Automatic game detection is off; only the games added by the user count.");
        }

        return GameMatcher.FromSettings(settings, roots, folders);
    }

    private static List<string> FindSteamCommonFolders()
    {
        var result = new List<string>();
        try
        {
            string? steamPath = ReadSteamPath();
            if (string.IsNullOrEmpty(steamPath))
            {
                return result;
            }

            steamPath = PathText.Normalize(steamPath);

            // Steam's own folder is always a library.
            result.Add(steamPath + @"\steamapps\common");

            string vdfPath = Path.Combine(steamPath, "config", "libraryfolders.vdf");
            if (!File.Exists(vdfPath))
            {
                vdfPath = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
            }

            if (File.Exists(vdfPath))
            {
                result.AddRange(SteamLibrary.GetCommonFolders(File.ReadAllText(vdfPath)));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            Log.Write("Could not read the Steam library: " + ex.Message);
        }

        return result;
    }

    private static string? ReadSteamPath()
    {
        using (RegistryKey? user = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Valve\Steam"))
        {
            if (user?.GetValue("SteamPath") is string path && path.Length > 0)
            {
                return path;
            }
        }

        using RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32);
        using RegistryKey? machine = baseKey.OpenSubKey(@"SOFTWARE\Valve\Steam");
        return machine?.GetValue("InstallPath") as string;
    }

    private static List<string> FindEpicInstallLocations()
    {
        var result = new List<string>();
        try
        {
            if (!Directory.Exists(EpicManifestFolder))
            {
                return result;
            }

            foreach (string file in Directory.EnumerateFiles(EpicManifestFolder, "*.item"))
            {
                string? location = EpicLibrary.ParseInstallLocation(File.ReadAllText(file));
                if (location is not null)
                {
                    result.Add(location);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Write("Could not read the Epic library: " + ex.Message);
        }

        return result;
    }

    /// <summary>
    /// Reads one install folder per subkey of a launcher's registry key (32-bit view of HKEY_LOCAL_MACHINE, where
    /// GOG Galaxy and Ubisoft Connect keep their installed games). A missing key means the launcher is not installed.
    /// </summary>
    private static List<string> FindRegistryInstallFolders(string keyPath, string valueName, string launcher)
    {
        var result = new List<string>();
        try
        {
            using RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32);
            using RegistryKey? games = baseKey.OpenSubKey(keyPath);
            if (games is null)
            {
                return result;
            }

            foreach (string name in games.GetSubKeyNames())
            {
                using RegistryKey? game = games.OpenSubKey(name);
                string? folder = LauncherLibrary.CleanInstallFolder(game?.GetValue(valueName) as string);
                if (folder is not null)
                {
                    result.Add(folder);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            Log.Write("Could not read the " + launcher + " library: " + ex.Message);
        }

        return result;
    }

    private static List<string> FindXboxRoots()
    {
        var result = new List<string>();
        try
        {
            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                if (drive.DriveType != DriveType.Fixed || !drive.IsReady)
                {
                    continue;
                }

                string candidate = Path.Combine(drive.RootDirectory.FullName, "XboxGames");
                if (Directory.Exists(candidate))
                {
                    result.Add(candidate);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Write("Could not read the Xbox folders: " + ex.Message);
        }

        return result;
    }
}
