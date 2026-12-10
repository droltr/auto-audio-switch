// SPDX-License-Identifier: GPL-3.0-or-later
using System.Globalization;

namespace AutoAudioSwitch.App;

/// <summary>%AppData%\AutoAudioSwitch\log.txt simple file log.</summary>
internal static class Log
{
    private const long MaxBytes = 1024 * 1024;
    private static readonly object Gate = new();

    public static string DataFolder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AutoAudioSwitch");

    public static string FilePath => Path.Combine(DataFolder, "log.txt");

    public static void Write(string message)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(DataFolder);
                var info = new FileInfo(FilePath);
                if (info.Exists && info.Length > MaxBytes)
                {
                    File.Move(FilePath, FilePath + ".old", overwrite: true);
                }

                string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " " + message;
                File.AppendAllText(FilePath, line + Environment.NewLine);
            }
        }
        catch (Exception)
        {
            // The app keeps running when the log cannot be written.
        }
    }
}
