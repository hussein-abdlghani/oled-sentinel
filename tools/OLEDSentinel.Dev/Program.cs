using System.Diagnostics;
using System.Globalization;
using OledSentinel.Core.Animation;
using OledSentinel.Dev;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
switch (args)
{
    case ["icon", string path]:
        File.WriteAllBytes(path, IconBuilder.Build());
        File.WriteAllBytes(Path.ChangeExtension(path, ".png"), Png.Encode(IconBuilder.Render(256), 256, 256, 4));
        return 0;
    case ["frames", string directory, .. string[] ids]:
        Frames(directory, ids);
        return 0;
    default:
        Console.Error.WriteLine("Usage: OLEDSentinel.Dev icon <file.ico> | frames <directory> [effect-id ...]");
        return 2;
}

// Writes a 2×2 sheet per effect (8, 16, 24 and 32 simulated seconds) and prints measurements.
static void Frames(string directory, string[] ids)
{
    const int Width = 960, Height = 540;
    Directory.CreateDirectory(directory);
    EffectDescriptor[] effects = [.. EffectCatalog.All.Where(e => ids.Length == 0 || ids.Contains(e.Id))];
    string[] report = new string[effects.Length];
    Parallel.For(0, effects.Length, n =>
    {
        using Effect effect = effects[n].Create();
        effect.Initialize(11 + n, new Viewport(Width, Height));
        byte[] sheet = new byte[Width * 2 * Height * 2 * 3];
        Scene scene = new();
        Raster raster = new(Width, Height);
        double worstLit = 0, mean = 0;
        int most = 0;
        Stopwatch simulation = new();
        for (int shot = 0; shot < 4; shot++)
        {
            for (int f = 0; f < 240; f++)
            {
                simulation.Start();
                effect.Advance(1 / 30.0);
                scene.Clear();
                effect.Draw(scene);
                simulation.Stop();
                most = Math.Max(most, scene.Items.Length);
            }

            raster.Clear();
            raster.Draw(scene);
            worstLit = Math.Max(worstLit, raster.LitFraction(0.06f));
            mean += raster.MeanLevel() / 4;
            byte[] rgb = raster.ToRgb();
            for (int y = 0; y < Height; y++)
            {
                Array.Copy(rgb, y * Width * 3, sheet, ((shot / 2 * Height + y) * Width * 2 + shot % 2 * Width) * 3, Width * 3);
            }
        }

        File.WriteAllBytes(Path.Combine(directory, effects[n].Id + ".png"), Png.Encode(sheet, Width * 2, Height * 2, 3));
        report[n] = $"{effects[n].Id,-18} lit(max) {worstLit,7:P2}  mean {mean,7:P3}  primitives(max) {most,5}  cpu/frame {simulation.Elapsed.TotalMilliseconds / 960,6:F3} ms";
    });
    Array.ForEach(report, Console.WriteLine);
}
