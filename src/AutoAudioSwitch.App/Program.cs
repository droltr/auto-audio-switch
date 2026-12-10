// SPDX-License-Identifier: GPL-3.0-or-later
using AutoAudioSwitch.App.Ui;

namespace AutoAudioSwitch.App;

internal static class Program
{
    private const string ExitEventName = @"Local\AutoAudioSwitch.Exit";

    [STAThread]
    private static int Main(string[] args)
    {
        // "--exit" asks the running copy to quit cleanly (used by the installer). It is handled before
        // anything else: no window, no tray icon, no single-instance check.
        if (args.Any(a => string.Equals(a, "--exit", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                using EventWaitHandle running = EventWaitHandle.OpenExisting(ExitEventName);
                running.Set();
            }
            catch (Exception ex) when (ex is WaitHandleCannotBeOpenedException or UnauthorizedAccessException or IOException)
            {
                // Nothing is running (or it cannot be reached): nothing to do.
            }

            return 0;
        }

        using var mutex = new Mutex(initiallyOwned: true, @"Local\AutoAudioSwitch.SingleInstance", out bool isFirstInstance);
        if (!isFirstInstance)
        {
            return 0;
        }

        using var exitEvent = new EventWaitHandle(false, EventResetMode.ManualReset, ExitEventName);

        // Errors go to the log without any window, so no error dialog can steal focus from a game.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Log.Write("Unexpected error: " + e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Write("Fatal error: " + e.ExceptionObject);

        Log.Write("AutoAudioSwitch " + GetVersion() + " starting");
        LegacyMigrationRunner.Run();
        Autostart.RefreshPath();

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        using var context = new TrayContext(exitEvent);
        Application.Run(context);
        return 0;
    }

    /// <summary>Informational version without the "+commit" suffix.</summary>
    private static string GetVersion()
    {
        string? text = typeof(Program).Assembly
            .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
            .FirstOrDefault()?.InformationalVersion;
        if (string.IsNullOrEmpty(text))
        {
            return typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "unknown";
        }

        int plus = text.IndexOf('+');
        return plus >= 0 ? text.Substring(0, plus) : text;
    }
}
