using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OledSentinel.App;
using OledSentinel.App.Rendering;
using OledSentinel.Core.Animation;

namespace OledSentinel.Windows.Tests;

[Collection("UI")]
public class RenderingTests
{
    public static TheoryData<string> Ids => [.. EffectCatalog.All.Select(e => e.Id)];

    [Theory]
    [MemberData(nameof(Ids))]
    public void Effect_renders_through_wpf_visible_and_sparse(string id)
    {
        WpfHost.Run(() =>
        {
            // Late enough for every effect to have formed, at 1920×1080 pixels and 150% scaling.
            BitmapSource bitmap = SelfTest.Render(EffectCatalog.Find(id)!, new Viewport(1280, 720), 12, 14, 1.5);
            WpfHost.Capture("effect-" + id, bitmap);
            double lit = SelfTest.CountLitPixels(bitmap) / (double)(bitmap.PixelWidth * bitmap.PixelHeight);
            Assert.InRange(lit, 0.00005, 0.03);
        });
    }

    /// <summary>Produces docs/images/effects.png and cats.png: real output, cropped, and drawn twice so it reads on a web page.</summary>
    [Fact]
    public void Galleries_for_the_readme_render()
    {
        Gallery("gallery",
            ("bioluminescence", 640, 300, 0.5), ("prism", 775, 334, 0.8), ("helix", 789, 427, 0.9), ("strange-attractor", 751, 415, 1.3));
        Gallery("gallery-cats",
            ("cat-whiskers-in-the-dark", 530, 250, 1.5), ("cat-moonlit-companions", 710, 270, 1.2), ("cat-kitty-and-yarn", 280, 270, 1.3),
            ("cat-feline-constellation", 444, 176, 1.05), ("cat-dreaming-kitten", 910, 400, 1.5), ("cat-pawprint-nebula", 840, 390, 1));
    }

    private static void Gallery(string name, params (string Id, double X, double Y, double Zoom)[] cells)
    {
        const int Width = 640, Height = 360, Gap = 6;
        int height = (Height + Gap) * (cells.Length / 2) - Gap;
        WpfHost.Run(() =>
        {
            DrawingVisual visual = new();
            using (DrawingContext dc = visual.RenderOpen())
            {
                SceneRenderer renderer = new();
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x22, 0x22, 0x2E)), null, new Rect(0, 0, Width * 2 + Gap, height));
                for (int i = 0; i < cells.Length; i++)
                {
                    (string id, double x, double y, double zoom) = cells[i];
                    using Effect effect = EffectCatalog.Find(id)!.Create();
                    effect.Initialize(12, new Viewport(1280, 720));
                    for (int f = 0; f < 14 * 30; f++)
                    {
                        effect.Advance(1 / 30.0);
                    }

                    Scene scene = new();
                    effect.Draw(scene);
                    Rect cell = new(i % 2 * (Width + Gap), i / 2 * (Height + Gap), Width, Height);
                    dc.PushClip(new RectangleGeometry(cell));
                    dc.DrawRectangle(Brushes.Black, null, cell);
                    dc.PushTransform(new MatrixTransform(zoom, 0, 0, zoom, cell.X + Width / 2 - x * zoom, cell.Y + Height / 2 - y * zoom));
                    renderer.Draw(dc, scene);
                    renderer.Draw(dc, scene);
                    dc.Pop();
                    dc.Pop();
                }
            }

            RenderTargetBitmap bitmap = new((Width * 2 + Gap) * 3 / 2, height * 3 / 2, 144, 144, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            WpfHost.Capture(name, bitmap);
            Assert.True(SelfTest.CountLitPixels(bitmap) > 1_000);
        });
    }

    [Fact]
    public void Renderer_cache_stays_bounded_over_all_effects()
    {
        WpfHost.Run(() =>
        {
            SceneRenderer renderer = new();
            Scene scene = new();
            foreach (EffectDescriptor d in EffectCatalog.All)
            {
                using Effect effect = d.Create();
                effect.Initialize(1, new Viewport(2560, 1440));
                for (int i = 0; i < 150; i++)
                {
                    effect.Advance(0.1);
                    scene.Clear();
                    effect.Draw(scene);
                    DrawingVisual visual = new();
                    using DrawingContext dc = visual.RenderOpen();
                    renderer.Draw(dc, scene);
                }

                Assert.InRange(renderer.CachedResources, 1, 6000 + Scene.Capacity * 2);
            }
        });
    }

    [Theory]
    [InlineData(15)]
    [InlineData(30)]
    [InlineData(60)]
    public void Frame_clock_respects_its_cap_and_stops_for_good(int fps)
    {
        int frames = 0;
        double elapsed = 0;
        FrameClock clock = WpfHost.Run(() => new FrameClock(System.Windows.Threading.Dispatcher.CurrentDispatcher, fps, dt =>
        {
            frames++;
            elapsed += dt;
        }));
        Thread.Sleep(1_500);
        WpfHost.Run(clock.Dispose);
        int atStop = frames;
        // The lower bound is loose because hosted runners are busy; the cap itself is strict.
        Assert.InRange(atStop, fps * 0.5, fps * 1.5 + 3);
        Assert.InRange(elapsed, 0.75, 3);
        Thread.Sleep(200);
        Assert.Equal(atStop, frames);
        WpfHost.Run(clock.Dispose);
    }
}
