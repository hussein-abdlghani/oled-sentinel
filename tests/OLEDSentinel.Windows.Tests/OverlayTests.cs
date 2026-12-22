using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using OledSentinel.App;
using OledSentinel.App.Displays;
using OledSentinel.App.Interop;
using OledSentinel.App.Views;
using OledSentinel.Core.Animation;
using OledSentinel.Core.Configuration;
using OledSentinel.Core.Diagnostics;
using OledSentinel.Core.Displays;
using OledSentinel.Core.Protection;

namespace OledSentinel.Windows.Tests;

[Collection("UI")]
public sealed class OverlayTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "oled-sentinel-tests", Guid.NewGuid().ToString("N"));
    private uint? _input = (uint)Environment.TickCount;

    private static Settings AllDisplays => new() { SetupCompleted = true, AllDisplays = true };

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    private ProtectionController Start(Settings settings) => WpfHost.Run(() =>
    {
        ProtectionController c = new(settings, new FileLog(_folder), () => _input);
        c.Start();
        return c;
    });

    private static int OpenOverlays() => WpfHost.Run(() => Application.Current.Windows.OfType<OverlayWindow>().Count());

    [Fact]
    public void Windows_reports_input_and_displays()
    {
        Assert.NotNull(InputReader.LastInputTick());
        IReadOnlyList<DisplayInfo> displays = DisplayService.GetDisplays();
        Assert.NotEmpty(displays);
        Assert.Single(displays, d => d.IsPrimary);
        Assert.All(displays, d => Assert.True(d.Bounds.Width > 0 && d.Bounds.Height > 0 && d.Id.Length > 0 && d.Name.Length > 0));
        Assert.Equal(displays.Count, displays.Select(d => d.Id).Distinct().Count());
        Assert.Equal(displays, DisplayService.GetDisplays());
    }

    [Fact]
    public void Overlay_covers_the_exact_monitor_bounds_without_taking_focus()
    {
        DisplayInfo display = DisplayService.GetDisplays()[0];
        WpfHost.Run(() =>
        {
            OverlayWindow overlay = new(display);
            overlay.ShowOnDisplay();
            nint handle = new WindowInteropHelper(overlay).Handle;
            Assert.True(NativeMethods.GetWindowRect(handle, out NativeMethods.RECT r));
            Assert.Equal(display.Bounds, new PixelRect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top));

            // Something trying to move or shrink it, as a DPI change does, has no effect.
            NativeMethods.SetWindowPos(handle, 0, 50, 60, 200, 100, NativeMethods.SWP_NOACTIVATE);
            NativeMethods.GetWindowRect(handle, out r);
            Assert.Equal((display.Bounds.Left, display.Bounds.Right), (r.Left, r.Right));

            nint style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE);
            Assert.Equal(NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW,
                style & (NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW));
            Assert.False(overlay.IsActive);
            Assert.False(overlay.ShowInTaskbar);
            overlay.Close();
        });
    }

    [Fact]
    public void Screen_is_pure_black_from_edge_to_edge_when_nothing_is_animated()
    {
        ProtectionController c = Start(AllDisplays with { DisabledAnimations = [.. EffectCatalog.All.Select(e => e.Id)] });
        try
        {
            Assert.Null(WpfHost.Run(() => c.ActivateNow()));
            Assert.Equal(ProtectionState.Blackout, WpfHost.Run(() => c.State));
            Assert.False(WpfHost.Run(() => c.IsRendering));
            PixelRect b = DisplayService.GetDisplays().Single(d => d.IsPrimary).Bounds;
            using Bitmap shot = new(b.Width, b.Height);
            int lit = WaitForBlack(shot, b);
            Assert.True(lit == 0, lit == 0 ? null : $"{lit} pixels are lit. {Describe(shot, b, c)}");
        }
        finally
        {
            WpfHost.Run(c.Dispose);
        }
    }

    [Fact]
    public void Overlay_recovers_when_its_picture_is_lost()
    {
        ProtectionController c = Start(AllDisplays with { DisabledAnimations = [.. EffectCatalog.All.Select(e => e.Id)] });
        try
        {
            Assert.Null(WpfHost.Run(() => c.ActivateNow()));
            PixelRect b = DisplayService.GetDisplays().Single(d => d.IsPrimary).Bounds;
            using Bitmap shot = new(b.Width, b.Height);
            Assert.Equal(0, WaitForBlack(shot, b));
            nint handle = WpfHost.Run(() => new WindowInteropHelper(Application.Current.Windows.OfType<OverlayWindow>().First()).Handle);
            bool damaged = false;
            for (int attempt = 0; attempt < 10 && !damaged; attempt++) // A repair may come before the screenshot.
            {
                using Graphics g = Graphics.FromHwnd(handle);
                g.Clear(Color.White);
                damaged = CountLit(shot, b) > 0;
            }

            Assert.True(damaged, "The overlay could not be damaged, so this test proves nothing.");
            Assert.Equal(0, WaitForBlack(shot, b));
        }
        finally
        {
            WpfHost.Run(c.Dispose);
        }
    }

    /// <summary>Allows a little over two seconds and returns how many pixels are still lit then.</summary>
    private static int WaitForBlack(Bitmap shot, PixelRect b)
    {
        int lit = -1;
        for (int attempt = 0; attempt < 20 && lit != 0; attempt++)
        {
            Thread.Sleep(100); // The compositor needs a moment to present the window.
            lit = CountLit(shot, b);
        }

        return lit;
    }

    private static int CountLit(Bitmap shot, PixelRect b)
    {
        using (Graphics g = Graphics.FromImage(shot))
        {
            g.CopyFromScreen(b.Left, b.Top, 0, 0, shot.Size);
        }

        int lit = 0;
        for (int y = 0; y < b.Height; y++)
        {
            int step = y % 16 == 0 || y >= b.Height - 60 ? 1 : 8;
            for (int x = 0; x < b.Width; x += step)
            {
                lit += (shot.GetPixel(x, y).ToArgb() & 0xFFFFFF) != 0 ? 1 : 0;
            }
        }

        return lit;
    }

    /// <summary>Tells a foreign window above the overlay apart from an overlay that was not painted.</summary>
    private string Describe(Bitmap shot, PixelRect b, ProtectionController c)
    {
        if (Environment.GetEnvironmentVariable("OLED_CAPTURE_DIR") is { Length: > 0 } folder)
        {
            shot.Save(Path.Combine(Directory.CreateDirectory(folder).FullName, "failed-black-screen.png"));
        }

        nint top = WindowFromPoint(new System.Drawing.Point(b.Left + b.Width / 2, b.Top + b.Height / 2));
        char[] text = new char[200];
        string kind = new(text, 0, GetClassName(top, text, text.Length)); // Copies, so the buffer can be reused.
        string title = new(text, 0, GetWindowText(top, text, text.Length));
        _ = GetWindowThreadProcessId(top, out int process);
        string owner = process == Environment.ProcessId ? "this test" : $"process {process}";
        string overlays = WpfHost.Run(() => string.Join(", ", Application.Current.Windows.OfType<OverlayWindow>()
            .Select(w => $"{new WindowInteropHelper(w).Handle:X} visible={w.IsVisible}")));
        return $"Centre {shot.GetPixel(b.Width / 2, b.Height / 2)}, corner {shot.GetPixel(0, 0)}. "
            + $"Topmost window {top:X} '{title}' ({kind}) of {owner}. State {WpfHost.Run(() => c.State)}. Overlays: {overlays}.\n"
            + string.Join('\n', Directory.GetFiles(_folder).Select(ReadShared));
    }

    private static string ReadShared(string path)
    {
        using StreamReader reader = new(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
        return reader.ReadToEnd();
    }

    [DllImport("user32.dll")]
    private static extern nint WindowFromPoint(System.Drawing.Point point);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(nint window, [Out] char[] text, int size);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint window, [Out] char[] text, int size);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out int process);

    [Fact]
    public void Activation_and_dismissal_repeat_without_leaking_windows_or_render_loops()
    {
        ProtectionController c = Start(AllDisplays);
        try
        {
            for (int cycle = 0; cycle < 6; cycle++)
            {
                Assert.Null(WpfHost.Run(() => c.ActivateNow()));
                Assert.True(WpfHost.Run(() => c.OverlayVisible && c.IsRendering));
                Assert.Equal(DisplayService.GetDisplays().Count, OpenOverlays());
                Thread.Sleep((int)ProtectionMachine.ManualGraceMs + 100);
                Assert.True(WpfHost.Run(() => c.OverlayVisible), "Must stay visible without new input.");

                _input = (uint)Environment.TickCount;
                long from = Environment.TickCount64;
                Assert.True(WpfHost.WaitFor(() => !c.OverlayVisible, 2_000));
                Assert.InRange(Environment.TickCount64 - from, 0, 1_000);
                Assert.False(WpfHost.Run(() => c.IsRendering));
                Assert.Equal(0, OpenOverlays());
                Assert.Equal(ProtectionState.Monitoring, WpfHost.Run(() => c.State));
            }
        }
        finally
        {
            WpfHost.Run(c.Dispose);
        }

        Assert.Contains("Rendered", File.ReadAllText(Path.Combine(_folder, "oled-sentinel.log")));
    }

    [Fact]
    public void Unreadable_input_releases_the_overlay()
    {
        ProtectionController c = Start(AllDisplays);
        WpfHost.Run(() => c.ActivateNow());
        _input = null;
        Assert.True(WpfHost.WaitFor(() => !c.OverlayVisible, 2_000));
        WpfHost.Run(c.Dispose);
    }

    [Fact]
    public void Missing_display_is_reported_and_nothing_else_is_covered()
    {
        ProtectionController c = Start(new Settings { SetupCompleted = true, Displays = [new("not-here", "Desk OLED")] });
        WpfHost.Run(() =>
        {
            c.Resume();
            Assert.Equal(ProtectionState.Suspended, c.State);
            Assert.Contains("Desk OLED", c.Status);
            Assert.NotNull(c.ActivateNow());
            Assert.False(c.OverlayVisible);
            c.Dispose();
        });
        Assert.Equal(0, OpenOverlays());
    }

    [Fact]
    public void Preview_before_setup_uses_the_draft_and_restores_the_disabled_state()
    {
        ProtectionController c = Start(new Settings());
        Assert.Null(WpfHost.Run(() => c.ActivateNow(new Settings { AllDisplays = true }, "prism")));
        Assert.True(WpfHost.Run(() => c.IsRendering));
        WpfHost.Run(() => c.Pause(null)); // Pausing also ends whatever is visible.
        Assert.False(WpfHost.Run(() => c.OverlayVisible));
        WpfHost.Run(() =>
        {
            c.Resume();
            Assert.Equal(ProtectionState.Disabled, c.State);
            c.Dispose();
            c.Dispose();
        });
    }

    [Fact]
    public void Repeated_faults_pause_protection()
    {
        ProtectionController c = Start(AllDisplays);
        string? notice = null;
        WpfHost.Run(() =>
        {
            c.Notice += m => notice = m;
            for (int i = 0; i < 3; i++)
            {
                c.ActivateNow();
                c.FailSafe("test", new InvalidOperationException("simulated"));
                Assert.False(c.OverlayVisible);
            }

            Assert.True(c.IsPaused);
            Assert.NotNull(notice);
            c.Dispose();
        });
    }
}
