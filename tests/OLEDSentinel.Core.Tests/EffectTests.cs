using OledSentinel.Core.Animation;
using OledSentinel.Dev;

namespace OledSentinel.Core.Tests;

public class CatalogTests
{
    [Fact]
    public void There_are_exactly_thirty_unique_effects()
    {
        Assert.Equal(30, EffectCatalog.All.Count);
        Assert.Equal(10, EffectCatalog.All.Count(e => e.IsCat));
        Assert.Equal(30, EffectCatalog.All.Select(e => e.Id).Distinct().Count());
        Assert.Equal(30, EffectCatalog.All.Select(e => e.Name).Distinct().Count());
        Assert.Equal(30, EffectCatalog.All.Select(e => e.Create().GetType()).Distinct().Count());
        Assert.All(EffectCatalog.All, e => Assert.Matches("^[a-z]+(-[a-z]+)*$", e.Id));
        Assert.All(EffectCatalog.All, e => Assert.False(string.IsNullOrWhiteSpace(e.Description)));
    }

    [Fact]
    public void Identifiers_are_stable()
    {
        // These are stored in users' settings files. Changing one silently re-enables an effect, and
        // new ones must be added at the end so that older files can be interpreted.
        Assert.Equal(
            "bioluminescence fireflies synapse helix prism lissajous fibonacci tesseract comet starfield orbital supernova "
            + "aurora vortex chaos ripples digital-rain retro life strange-attractor "
            + "cat-caramel-wanderer cat-dreaming-kitten cat-biscuit-maker cat-starlight-pounce cat-feline-ballet "
            + "cat-whiskers-in-the-dark cat-pawprint-nebula cat-kitty-and-yarn cat-moonlit-companions cat-feline-constellation",
            string.Join(' ', EffectCatalog.All.Select(e => e.Id)));
    }
}

/// <summary>Contract checks applied to every effect.</summary>
public abstract class EffectContract
{
    public static TheoryData<string> Ids => [.. EffectCatalog.All.Select(e => e.Id)];

    protected static Effect Start(string id, int seed, float width, float height)
    {
        Effect e = EffectCatalog.Find(id)!.Create();
        e.Initialize(seed, new Viewport(width, height));
        return e;
    }

    protected static void AssertHealthy(Scene scene, string context)
    {
        Assert.True(scene.Rejected == 0, $"{context}: {scene.Rejected} primitives were non-finite or over budget.");
        Assert.True(scene.Items.Length < Scene.Capacity * 3 / 4, $"{context}: {scene.Items.Length} primitives is too close to the limit.");
    }
}

public class EffectRobustnessTests : EffectContract
{
    [Theory]
    [MemberData(nameof(Ids))]
    public void Stays_finite_and_bounded_on_every_screen_shape_seed_and_frame_rate(string id)
    {
        (float, float)[] screens = [(3840, 2160), (2560, 1440), (3440, 1440), (5120, 1440), (1080, 1920), (480, 270), (1, 1)];
        double[] frames = [1 / 15.0, 1 / 30.0, 1 / 60.0, 1 / 240.0];
        Scene scene = new();
        foreach ((float w, float h) in screens)
        {
            for (int seed = 0; seed < 4; seed++)
            {
                using Effect e = Start(id, seed * 7919, w, h);
                for (int i = 0; i < 240; i++)
                {
                    e.Advance(frames[(i / 20 + seed) % frames.Length]);
                    scene.Clear();
                    e.Draw(scene);
                    AssertHealthy(scene, $"{id} {w}x{h} seed {seed} frame {i}");
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void Survives_strange_frame_times_and_resizing(string id)
    {
        using Effect e = Start(id, 3, 1920, 1080);
        Scene scene = new();
        foreach (double dt in (double[])[0, -1, double.NaN, double.PositiveInfinity, 1e9, 1e-9, 0.033])
        {
            e.Advance(dt);
        }

        foreach ((float w, float h) in ((float, float)[])[(3840, 2160), (700, 1900), (1920, 1080)])
        {
            e.Resize(new Viewport(w, h));
            for (int i = 0; i < 60; i++)
            {
                e.Advance(1 / 30.0);
                scene.Clear();
                e.Draw(scene);
                AssertHealthy(scene, id);
            }
        }

        e.Dispose();
        e.Dispose();
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void Same_seed_reproduces_the_same_frame_and_other_seeds_do_not(string id)
    {
        static Primitive[] Frame(string id, int seed)
        {
            using Effect e = Start(id, seed, 1920, 1080);
            for (int i = 0; i < 300; i++)
            {
                e.Advance(1 / 30.0);
            }

            Scene scene = new();
            e.Draw(scene);
            return scene.Items.ToArray();
        }

        Assert.Equal(Frame(id, 42), Frame(id, 42));
        Assert.NotEqual(Frame(id, 42), Frame(id, 43));
    }
}

public class EffectEnduranceTests : EffectContract
{
    [Theory]
    [MemberData(nameof(Ids))]
    public void Ten_simulated_minutes_stay_bounded_and_do_not_accumulate_memory(string id)
    {
        using Effect e = Start(id, 99, 2560, 1440);
        Scene scene = new();
        long early = 0;
        for (int i = 0; i < 10 * 60 * 15; i++)
        {
            e.Advance(1 / 15.0);
            if (i % 15 == 0)
            {
                scene.Clear();
                e.Draw(scene);
                AssertHealthy(scene, $"{id} at {i / 15} s");
            }

            if (i == 60 * 15)
            {
                early = Retained(e);
            }
        }

        Assert.True(Retained(e) < early + 400_000, $"{id} retains more memory after ten minutes.");
    }

    /// <summary>Approximate size of everything reachable from the effect, measured by walking its fields.</summary>
    private static long Retained(object root)
    {
        HashSet<object> seen = new(ReferenceEqualityComparer.Instance);
        Stack<object> open = new([root]);
        long total = 0;
        while (open.TryPop(out object? o))
        {
            if (o is Type or Delegate or string || !seen.Add(o))
            {
                continue;
            }

            total += 24;
            Type type = o.GetType();
            if (o is Array array)
            {
                total += array.LongLength * 8;
                if (!type.GetElementType()!.IsPrimitive)
                {
                    foreach (object? item in array)
                    {
                        if (item is not null && (!type.GetElementType()!.IsValueType || HasReferences(item.GetType())))
                        {
                            open.Push(item);
                        }
                    }
                }

                continue;
            }

            for (Type? t = type; t is not null && t != typeof(object); t = t.BaseType)
            {
                foreach (System.Reflection.FieldInfo f in t.GetFields(System.Reflection.BindingFlags.Instance
                             | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly))
                {
                    total += 8;
                    if (!f.FieldType.IsPrimitive && !f.FieldType.IsPointer && f.GetValue(o) is { } value
                        && (!f.FieldType.IsValueType || HasReferences(f.FieldType)))
                    {
                        open.Push(value);
                    }
                }
            }
        }

        return total;
    }

    private static bool HasReferences(Type t) =>
        System.Runtime.CompilerServices.RuntimeHelpers.IsReferenceOrContainsReferences<int>() || !t.IsPrimitive && !t.IsEnum
        && t.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
            .Any(f => !f.FieldType.IsValueType);
}

public class EffectAppearanceTests : EffectContract
{
    private const int Width = 960;
    private const int Height = 540;

    [Theory]
    [MemberData(nameof(Ids))]
    public void Is_visible_moving_and_almost_entirely_black(string id)
    {
        using Effect e = Start(id, 5, Width, Height);
        Raster raster = new(Width, Height);
        Scene scene = new();
        int[] litCount = new int[Width * Height];
        double brightest = 0;
        const int Samples = 40;
        for (int s = 0; s < Samples; s++)
        {
            for (int i = 0; i < 30; i++)
            {
                e.Advance(1 / 15.0);
            }

            scene.Clear();
            e.Draw(scene);
            raster.Clear();
            raster.Draw(scene);
            double lit = raster.LitFraction(0.06f);
            Assert.True(lit < 0.03, $"{id} lights {lit:P1} of the screen.");
            Assert.True(raster.MeanLevel() < 0.006, $"{id} is too bright overall: {raster.MeanLevel():P2}.");
            brightest = Math.Max(brightest, lit);
            for (int p = 0; p < litCount.Length; p++)
            {
                Vector3 c = raster[p % Width, p / Width];
                litCount[p] += Math.Max(c.X, Math.Max(c.Y, c.Z)) > 0.06f ? 1 : 0;
            }
        }

        Assert.True(brightest > 0.0003, $"{id} is practically invisible.");
        // Sampled every two seconds, no pixel may stay lit for a large share of the time.
        Assert.True(litCount.Max() <= Samples * 0.3, $"{id} keeps a pixel lit in {litCount.Max()} of {Samples} samples.");
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void Changes_gradually_without_flashes(string id)
    {
        using Effect e = Start(id, 8, Width / 2f, Height / 2f);
        Raster raster = new(Width / 2, Height / 2);
        Scene scene = new();
        double previous = -1;
        for (int i = 0; i < 30 * 26; i++)
        {
            e.Advance(1 / 30.0);
            scene.Clear();
            e.Draw(scene);
            raster.Clear();
            raster.Draw(scene);
            double level = raster.MeanLevel();
            Assert.True(previous < 0 || i < 15 || Math.Abs(level - previous) < 0.0009, $"{id} jumps from {previous:P3} to {level:P3} at frame {i}.");
            previous = level;
        }
    }

    [Fact]
    public void Scene_level_scales_brightness_and_zero_draws_nothing()
    {
        using Effect e = Start("prism", 1, Width, Height);
        e.Advance(0.1);
        for (int i = 0; i < 200; i++)
        {
            e.Advance(1 / 30.0);
        }

        double Mean(float level)
        {
            Scene scene = new() { Level = level };
            e.Draw(scene);
            Raster raster = new(Width, Height);
            raster.Draw(scene);
            return raster.MeanLevel();
        }

        Assert.InRange(Mean(0.5f) / Mean(1), 0.4, 0.6);
        Assert.Equal(0, Mean(0));
    }

    [Fact]
    public void Scene_refuses_invalid_and_excess_primitives()
    {
        Scene scene = new();
        scene.Disc(new(float.NaN, 0), 1, default, 1);
        scene.Line(0, 0, float.PositiveInfinity, 0, 1, default, 1);
        Assert.Equal((0, 2), (scene.Items.Length, scene.Rejected));
        for (int i = 0; i < Scene.Capacity + 10; i++)
        {
            scene.Disc(default, 1, default, 1);
        }

        Assert.Equal((Scene.Capacity, 12), (scene.Items.Length, scene.Rejected));
    }
}
