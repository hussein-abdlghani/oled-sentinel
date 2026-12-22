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
