using OledSentinel.Core.Animation;
using OledSentinel.Core.Shuffle;

namespace OledSentinel.Core.Tests;

public class AnimationDirectorTests
{
    private static readonly Viewport Screen = new(800, 450);

    private sealed class Probe
    {
        public int Alive;
        public int MostAlive;
        public int Created;
        public List<Viewport> Areas { get; } = [];

        public EffectDescriptor Descriptor(string id) => new(id, id, id, () => new Fake(this));

        private sealed class Fake : Effect
        {
            private readonly Probe _probe;
            private bool _disposed;

            public Fake(Probe probe)
            {
                _probe = probe;
                probe.Created++;
                probe.MostAlive = Math.Max(probe.MostAlive, ++probe.Alive);
            }

            public override void Draw(Scene scene) => scene.Disc(Center, 5, new(255, 255, 255), 1);

            protected override void Reset() => _probe.Areas.Add(Area);

            protected override void Step(float dt) => Assert.False(_disposed);

            public override void Dispose()
            {
                if (!_disposed)
                {
                    _disposed = true;
                    _probe.Alive--;
                }

                base.Dispose();
            }
        }
    }

    private static float Alpha(AnimationDirector d, int viewport = 0)
    {
        Scene scene = new();
        d.Draw(viewport, scene, 1);
        return scene.Items.Length == 0 ? 0 : scene.Items[0].Alpha;
    }

    [Fact]
    public void Old_effect_fades_out_and_is_released_before_the_next_exists()
    {
        Probe probe = new();
        ShuffleBag bag = new(new Random(1));
        List<string> played = [];
        using AnimationDirector d = new([Screen], () => probe.Descriptor(bag.Next(["a", "b", "c"])!), 10, new Random(1));
        float atChange = 1, brightest = 0, previous = 0;
        for (int i = 0; i < 30 * 60; i++)
        {
            string? before = d.Current?.Id;
            d.Advance(1 / 30.0);
            float alpha = Alpha(d);
            brightest = Math.Max(brightest, alpha);
            Assert.True(Math.Abs(alpha - previous) < 0.1, "Brightness must change gradually.");
            if (before != d.Current?.Id)
            {
                played.Add(d.Current!.Id);
                atChange = Math.Min(atChange, alpha);
                Assert.True(alpha < 0.01);
            }

            previous = alpha;
        }

        Assert.Equal(1, brightest);
        Assert.Equal(1, probe.MostAlive);
        Assert.Equal(5, played.Count); // One change every 10 s plus two fades of 1.5 s.
        Assert.Equal(["a", "b", "c"], played.Take(3).Order());
    }

    [Fact]
    public void Each_viewport_has_its_own_instance_and_can_resize()
    {
        Probe probe = new();
        using AnimationDirector d = new([Screen, new(1080, 1920)], () => probe.Descriptor("a"), 10, new Random(1));
        d.Advance(0.03);
        Assert.Equal(2, probe.Alive);
        Assert.Equal([Screen, new Viewport(1080, 1920)], probe.Areas);
        d.Resize(1, new(1080, 1920)); // Unchanged: no restart.
        Assert.Equal(2, probe.Areas.Count);
        d.Resize(1, new(500, 500));
        Assert.Equal(new Viewport(500, 500), probe.Areas[^1]);
    }

    [Fact]
    public void No_effect_draws_nothing()
    {
        using AnimationDirector d = new([Screen], () => null, 1, new Random(1));
        for (int i = 0; i < 300; i++)
        {
            d.Advance(1 / 30.0);
        }

        Assert.Null(d.Current);
        Assert.Equal(0, Alpha(d));
    }

    [Fact]
    public void Dispose_is_idempotent_and_final()
    {
        Probe probe = new();
        AnimationDirector d = new([Screen], () => probe.Descriptor("a"), 10, new Random(1));
        d.Advance(0.03);
        d.Dispose();
        d.Dispose();
        d.Advance(0.03);
        Assert.Equal((0, 1), (probe.Alive, probe.Created));
        Assert.Equal(0, Alpha(d));
    }

    [Fact]
    public void Repeated_activations_leak_nothing_and_continue_the_shuffle_cycle()
    {
        Probe probe = new();
        ShuffleBag bag = new(new Random(4));
        string[] ids = [.. EffectCatalog.All.Select(e => e.Id)];
        List<string> played = [];
        for (int i = 0; i < ids.Length; i++)
        {
            using AnimationDirector d = new([Screen], () => probe.Descriptor(bag.Next(ids)!), 60, new Random(i));
            d.Advance(0.03);
            played.Add(d.Current!.Id);
        }

        Assert.Equal(0, probe.Alive);
        Assert.Equal(1, probe.MostAlive);
        Assert.Equal(30, played.Distinct().Count());
    }
}
