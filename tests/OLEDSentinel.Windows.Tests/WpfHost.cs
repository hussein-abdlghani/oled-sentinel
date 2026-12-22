using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using OledSentinel.App;

namespace OledSentinel.Windows.Tests;

/// <summary>One STA thread with a running dispatcher and the app's theme, shared by all UI tests.</summary>
public static class WpfHost
{
    private static readonly Lazy<Dispatcher> Ui = new(() =>
    {
        TaskCompletionSource<Dispatcher> ready = new();
        Thread thread = new(() =>
        {
            Application app = Program.CreateApplication();
            ready.SetResult(app.Dispatcher);
            app.Run();
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return ready.Task.Result;
    });

    public static T Run<T>(Func<T> body) => Ui.Value.Invoke(body);

    public static void Run(Action body) => Ui.Value.Invoke(body);

    /// <summary>Polls a condition on the UI thread while letting the dispatcher work.</summary>
    public static bool WaitFor(Func<bool> condition, int timeoutMs = 5_000)
    {
        long end = Environment.TickCount64 + timeoutMs;
        while (Environment.TickCount64 < end)
        {
            if (Run(condition))
            {
                return true;
            }

            Thread.Sleep(20);
        }

        return Run(condition);
    }

    /// <summary>Stores a picture for review when OLED_CAPTURE_DIR is set, as it is in CI.</summary>
    public static void Capture(string name, BitmapSource bitmap)
    {
        if (Environment.GetEnvironmentVariable("OLED_CAPTURE_DIR") is { Length: > 0 } folder)
        {
            Directory.CreateDirectory(folder);
            PngBitmapEncoder encoder = new();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using FileStream file = File.Create(Path.Combine(folder, name + ".png"));
            encoder.Save(file);
        }
    }
}

[CollectionDefinition("UI", DisableParallelization = true)]
public class UiCollection;
