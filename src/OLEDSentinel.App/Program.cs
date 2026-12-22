using System.IO;
using System.Reflection;
using System.Windows;
using OledSentinel.App.Displays;
using OledSentinel.App.Startup;
using OledSentinel.App.Tray;
using OledSentinel.App.Views;
using OledSentinel.Core.Configuration;
using OledSentinel.Core.Diagnostics;

namespace OledSentinel.App;

/// <summary>Entry point and composition root.</summary>
internal static class Program
{
    public static string Version { get; } =
        typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

    public static string DataFolder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OLEDSentinel");

    public static Stream OpenResource(string path) =>
        Application.GetResourceStream(new Uri($"pack://application:,,,/OLEDSentinel;component/{path}")).Stream;

    /// <summary>Creates the WPF application object with the shared theme.</summary>
    public static Application CreateApplication()
    {
        Application app = new() { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/OLEDSentinel;component/Views/Theme.xaml"),
        });
        return app;
    }

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Contains("--self-test"))
        {
            int at = Array.IndexOf(args, "--report");
            return SelfTest.Run(at >= 0 && at + 1 < args.Length ? args[at + 1] : null);
        }

        using SingleInstance instance = new();
        if (!instance.IsFirst)
        {
            if (!args.Contains(StartupShortcut.QuietArgument))
            {
                instance.AskFirstToShow();
            }

            return 0;
        }

        FileLog log = new(Path.Combine(DataFolder, "logs"));
        log.Info($"OLED Sentinel {Version} starting on {Environment.OSVersion.VersionString}");
        try
        {
            return RunApp(instance, log);
        }
        catch (Exception e)
        {
            log.Error("Fatal error", e);
            return 1;
        }
        finally
        {
            log.Info("Stopped");
        }
    }

    private static int RunApp(SingleInstance instance, FileLog log)
    {
        Application app = CreateApplication();
        SettingsStore store = new(DataFolder);
        StartupShortcut startup = StartupShortcut.ForCurrentUser();
        LoadResult loaded = store.Load();
        Settings settings = loaded.Settings;
        log.Info($"Settings: {loaded.Status}. {loaded.Message}");

        using ProtectionController controller = new(settings, log);
        app.DispatcherUnhandledException += (_, e) =>
        {
            controller.FailSafe("Unhandled error", e.Exception);
            e.Handled = true;
        };

        SettingsWindow? window = null;
        AboutWindow? about = null;
        TrayIcon? tray = null;

        void OpenSettings(string? notice)
        {
            if (window is null)
            {
                window = new SettingsWindow(settings, DisplayService.GetDisplays(), startup, controller, Save, notice);
                window.Closed += (_, _) => window = null;
                window.Show();
            }

            if (window.WindowState == WindowState.Minimized)
            {
                window.WindowState = WindowState.Normal;
            }

            window.Activate();
        }

        // Returns an error to show in the window, or null when everything was stored and applied.
        string? Save(Settings updated)
        {
            try
            {
                store.Save(updated);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                log.Error("Saving settings failed", e);
                return $"Settings could not be saved: {e.Message}";
            }

            bool firstTime = !settings.SetupCompleted;
            settings = updated;
            controller.Apply(updated);
            string? problem = startup.Set(updated.LaunchAtSignIn);
            if (problem is not null)
            {
                log.Error(problem);
                return $"Settings were saved, but: {problem}";
            }

            if (firstTime)
            {
                tray?.Notify("Running here in the background. Double-click the icon to change settings.");
            }

            return null;
        }

        void OpenAbout()
        {
            if (about is null)
            {
                about = new AboutWindow(DataFolder);
                about.Closed += (_, _) => about = null;
                about.Show();
            }

            about.Activate();
        }

        using (tray = new TrayIcon(controller, () => OpenSettings(null), OpenAbout, () => app.Shutdown()))
        {
            instance.OnShowRequested(() => app.Dispatcher.BeginInvoke(() => OpenSettings(null)));
            app.SessionEnding += (_, _) => app.Shutdown();
            controller.Start();
            if (!settings.SetupCompleted)
            {
                OpenSettings(loaded.Message);
            }
            else if (startup.RepairIfMoved() is { } problem)
            {
                log.Error(problem);
            }

            int code = app.Run();
            tray = null;
            return code;
        }
    }
}
