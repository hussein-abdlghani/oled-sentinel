using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OledSentinel.App.Displays;
using OledSentinel.App.Interop;
using OledSentinel.App.Rendering;
using OledSentinel.Core.Animation;

namespace OledSentinel.App;

/// <summary>
/// Finite check of the packaged executable: bundled resources, native calls and WPF rendering of every
/// effect. Opens no window and changes neither settings nor startup registration.
/// </summary>
internal static class SelfTest
{
    public static int Run(string? reportPath)
    {
        StringBuilder report = new();
        bool passed = true;

        void Check(string name, Func<string> body)
        {
            try
            {
                report.AppendLine(CultureInfo.InvariantCulture, $"PASS {name}: {body()}");
            }
            catch (Exception e)
            {
                passed = false;
                report.AppendLine(CultureInfo.InvariantCulture, $"FAIL {name}: {e}");
            }
        }

        report.AppendLine(CultureInfo.InvariantCulture, $"OLED Sentinel {Program.Version} self-test");
        Check("theme and icon resources", () =>
        {
            Program.CreateApplication();
            using Stream icon = Program.OpenResource("Resources/app.ico");
            return $"icon {icon.Length} bytes";
        });
        Check("last input query", () => InputReader.LastInputTick() is { } tick
            ? $"tick {tick}" : throw new InvalidOperationException("GetLastInputInfo failed."));
        Check("display enumeration", () => $"{DisplayService.GetDisplays().Count} display(s)");
        foreach (EffectDescriptor effect in EffectCatalog.All)
        {
            Check($"effect {effect.Id}", () =>
            {
                int lit = CountLitPixels(Render(effect, new Viewport(640, 360), 1, 10));
                return lit > 0 ? $"{lit} lit pixels" : throw new InvalidOperationException("Rendered frame is entirely black.");
            });
        }

        report.AppendLine(passed ? "RESULT PASS" : "RESULT FAIL");
        if (reportPath is not null)
        {
            File.WriteAllText(reportPath, report.ToString());
        }

        return passed ? 0 : 1;
    }

    /// <summary>Renders one frame offscreen through the same code path as the overlay.</summary>
    public static BitmapSource Render(EffectDescriptor descriptor, Viewport area, int seed, double seconds, double scale = 1)
    {
        using Effect effect = descriptor.Create();
        effect.Initialize(seed, area);
        for (int i = 0; i < seconds * 30; i++)
        {
            effect.Advance(1 / 30.0);
        }

        Scene scene = new();
        effect.Draw(scene);
        DrawingVisual visual = new();
        using (DrawingContext dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Brushes.Black, null, new Rect(0, 0, area.Width, area.Height));
            new SceneRenderer().Draw(dc, scene);
        }

        RenderTargetBitmap bitmap = new((int)(area.Width * scale), (int)(area.Height * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    public static int CountLitPixels(BitmapSource bitmap)
    {
        byte[] pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
        bitmap.CopyPixels(pixels, bitmap.PixelWidth * 4, 0);
        int lit = 0;
        for (int i = 0; i < pixels.Length; i += 4)
        {
            if (Math.Max(pixels[i], Math.Max(pixels[i + 1], pixels[i + 2])) > 15)
            {
                lit++;
            }
        }

        return lit;
    }
}
