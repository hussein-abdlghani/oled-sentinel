using OledSentinel.Core.Animation;
using OledSentinel.Core.Animation.Effects;
using OledSentinel.Core.Animation.Feline;

namespace OledSentinel.Core.Tests;

/// <summary>The outline, skeleton and gait shared by the cat effects.</summary>
public class FelineAnatomyTests
{
    private static List<Vector2[]> Curves(Silhouette s)
    {
        List<Vector2[]> curves = [];
        int start = 0;
        foreach (int end in s.CurveEnds)
        {
            curves.Add([.. s.Points.Skip(start).Take(end - start)]);
            start = end;
        }

        return curves;
    }

    /// <summary>Signed area; negative for outer outlines, whose inside is on the right with Y pointing up.</summary>
    private static float Area(Vector2[] c) => c.Skip(1).Zip(c, (b, a) => a.X * b.Y - b.X * a.Y).Sum() / 2;

    [Fact]
    public void A_circle_is_traced_as_one_closed_curve_of_the_right_size()
    {
        Silhouette s = new(0.03f, 0.02f);
        s.Add(new(0.31f, 0.12f), new(0.31f, 0.12f), 0.3f, 0.3f, 0);
        s.Trace();
        Vector2[] c = Assert.Single(Curves(s));
        Assert.Equal(c[0], c[^1]);
        Assert.InRange(Area(c), -MathF.PI * 0.09f * 1.01f, -MathF.PI * 0.09f * 0.98f);
        Assert.All(c, p => Assert.InRange(s.Distance(p), -0.002f, 0.002f));
    }

    [Fact]
    public void Overlapping_shapes_merge_separate_ones_do_not_and_holes_are_found()
    {
        Silhouette s = new(0.03f, 0.02f);
        s.Add(new(0, 0), new(0.3f, 0), 0.1f, 0.1f, 0);
        s.Add(new(0.3f, -0.2f), new(0.3f, 0.2f), 0.1f, 0.1f, 1);
        s.Trace();
        Assert.Single(Curves(s));

        s.Add(new(1, 0), new(1.2f, 0), 0.1f, 0.05f, 2);
        s.Trace();
        Assert.Equal(2, Curves(s).Count);

        s.Clear();
        for (int i = 0; i < 12; i++)
        {
            s.Add(MathUtil.Polar(i * MathF.Tau / 12, 0.4f), MathUtil.Polar((i + 1) * MathF.Tau / 12, 0.4f), 0.08f, 0.08f, 0);
        }

        s.Trace();
        Assert.Equal([false, true], Curves(s).Select(c => Area(c) > 0).Order());

        s.Clear();
        s.Trace();
        Assert.Empty(s.Points);
    }

    public static TheoryData<string> Postures =>
        [.. typeof(CatPose).GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public).Where(f => f.FieldType == typeof(CatPose)).Select(f => f.Name)];

    [Theory]
    [MemberData(nameof(Postures))]
    public void Every_posture_has_one_clean_body_outline_from_every_side(string name)
    {
        CatPose pose = (CatPose)typeof(CatPose).GetField(name)!.GetValue(null)!;
        CatRig rig = new();
        for (int i = 0; i < 24; i++)
        {
            CatFace face = new() { Eyes = 1, Ears = new(i % 3 * 0.4f, i % 2 * 0.6f) };
            rig.Solve(pose, face, i * MathF.Tau / 24, 0.1f + 0.7f * (i % 5) / 4, i, 0.3f, 1);
            rig.Outline.Trace();
            List<Vector2[]> curves = Curves(rig.Outline);
            // One outline; anything else is a gap between limbs, never a loose fragment.
            Vector2[] body = Assert.Single(curves, c => Area(c) < 0);
            Assert.All(curves, c => Assert.Equal(c[0], c[^1]));
            Assert.InRange(-Area(body), 0.09f, 0.75f);
            Assert.All(body, p => Assert.InRange(p.Length(), 0, 1.6f));
        }
    }

    [Fact]
    public void Paws_land_one_after_another_in_the_order_of_a_walking_cat()
    {
        CatGait.Paw[] paws = Enum.GetValues<CatGait.Paw>();
        List<CatGait.Paw> landings = [];
        for (int i = 1; i <= 1000; i++)
        {
            float before = (i - 1) / 1000f + 0.1f, now = i / 1000f + 0.1f;
            landings.AddRange(paws.Where(p => !CatGait.IsPlanted(before, p) && CatGait.IsPlanted(now, p)));
            Assert.InRange(paws.Count(p => CatGait.IsPlanted(now, p)), 2, 3);
        }

        Assert.Equal([CatGait.Paw.FrontRight, CatGait.Paw.HindLeft, CatGait.Paw.FrontLeft, CatGait.Paw.HindRight], landings);
    }

    [Fact]
    public void A_planted_paw_does_not_slide_and_a_moving_one_leaves_the_ground()
    {
        foreach (CatGait.Paw paw in Enum.GetValues<CatGait.Paw>())
        {
            float highest = 0;
            for (float c = 0; c < 2; c += 0.01f)
            {
                Vector2 a = CatGait.Offset(c, paw, 0.08f), b = CatGait.Offset(c + 0.005f, paw, 0.08f);
                if (CatGait.IsPlanted(c, paw) && CatGait.IsPlanted(c + 0.005f, paw) && CatGait.Phase(c, paw) < CatGait.Phase(c + 0.005f, paw))
                {
                    // The body advances by one stride per cycle; the paw moves back by exactly as much.
                    Assert.Equal(0, b.X - a.X + 0.005f * CatGait.Stride, 5);
                    Assert.Equal(0, a.Y);
                }

                highest = Math.Max(highest, a.Y);
            }

            Assert.InRange(highest, 0.07f, 0.081f);
        }
    }

    [Fact]
    public void Limbs_keep_their_length_within_reach_and_stretch_without_breaking_beyond_it()
    {
        Vector3 hip = new(0, 0.5f, 0);
        Vector3 knee = CatRig.Joint(hip, new(0.05f, 0.15f, 0), 0.2f, 0.21f, Vector3.UnitX);
        Assert.Equal(0.2f, Vector3.Distance(hip, knee), 4);
        Assert.Equal(0.21f, Vector3.Distance(knee, new(0.05f, 0.15f, 0)), 4);
        Assert.True(knee.X > 0.05f); // Bends the way it was told to.

        foreach (Vector3 target in (Vector3[])[hip, new(3, 0, 0), hip + new Vector3(1e-7f, 0, 0), new(0, -4, 0)])
        {
            Vector3 joint = CatRig.Joint(hip, target, 0.2f, 0.21f, Vector3.UnitX);
            Assert.True(float.IsFinite(joint.X + joint.Y + joint.Z));
        }
    }

    [Fact]
    public void Eyes_close_fully_and_open_again_and_ears_twitch()
    {
        Cat cat = new(new Random(5), Coat.Caramel, 200, CatPose.Sit);
        float least = 1, most = 0, ear = 0;
        int blinks = 0;
        bool shut = false;
        for (int i = 0; i < 60 * 60; i++)
        {
            cat.Step(1 / 60f);
            (least, most) = (Math.Min(least, cat.Face.Eyes), Math.Max(most, cat.Face.Eyes));
            ear = Math.Max(ear, cat.Face.Ears.X);
            blinks += !shut && cat.Face.Eyes < 0.2f ? 1 : 0;
            shut = cat.Face.Eyes < 0.2f;
        }

        Assert.InRange(least, 0, 0.05f);
        Assert.InRange(most, 0.98f, 1);
        Assert.InRange(blinks, 8, 26);
        Assert.InRange(ear, 0.2f, 1);
    }
}

/// <summary>Checks that each cat effect tells its story, over several seeds and minutes of simulated time.</summary>
public class FelineBehaviourTests
{
    public static TheoryData<int> Seeds => [1, 22, 333];

    private static T Start<T>(int seed, float width = 1920, float height = 1080)
        where T : Effect, new()
    {
        T e = new();
        e.Initialize(seed, new Viewport(width, height));
        return e;
    }

    private static void Run(Effect effect, double seconds, Action step)
    {
        for (int i = 0; i < seconds * 60; i++)
        {
            effect.Advance(1 / 60.0);
            step();
        }
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Pounce_always_builds_up_leaps_in_an_arc_and_lands(int seed)
    {
        using StarlightPounce e = Start<StarlightPounce>(seed);
        List<StarlightPounce.Stage> stages = [e.Now];
        float highest = 0;
        Vector2 previous = e.CatPosition;
        Run(e, 150, () =>
        {
            if (stages[^1] != e.Now)
            {
                stages.Add(e.Now);
            }

            highest = Math.Max(highest, e.Airborne);
            Assert.True(e.Now == StarlightPounce.Stage.Leap || e.Airborne == 0, "In the air outside a leap.");
            Assert.InRange(e.CatPosition.X, 0, 1920);
            Assert.InRange(e.CatPosition.Y, 0, 1080);
            Assert.True(Vector2.Distance(previous, e.CatPosition) < 30, "The cat jumped to another place.");
            previous = e.CatPosition;
        });
        Assert.InRange(highest, 0.4f, 0.65f);
        Assert.True(stages.Count(s => s == StarlightPounce.Stage.Land) >= 5);
        StarlightPounce.Stage[] order = Enum.GetValues<StarlightPounce.Stage>();
        for (int i = 1; i < stages.Count; i++)
        {
            Assert.Equal(order[((int)stages[i - 1] + 1) % order.Length], stages[i]);
        }
    }

    [Fact]
    public void Kneading_paws_alternate_and_one_always_presses()
    {
        List<int> landings = [];
        for (int i = 0; i < 1000; i++)
        {
            float before = i / 100f, now = (i + 1) / 100f;
            Assert.True(BiscuitMaker.Raised(now, 1) == 0 || BiscuitMaker.Raised(now, -1) == 0);
            landings.AddRange(((int[])[1, -1]).Where(side => BiscuitMaker.Lands(before, now, side)));
        }

        Assert.InRange(landings.Count, 19, 21);
        Assert.All(landings.Skip(1).Zip(landings), pair => Assert.NotEqual(pair.First, pair.Second));
        Assert.Contains(Enumerable.Range(0, 100), i => BiscuitMaker.Raised(i / 100f, 1) > 0.95f);
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Pawprints_follow_the_walk_and_die_out(int seed)
    {
        using PawprintNebula e = Start<PawprintNebula>(seed);
        int most = 0, falls = 0, last = 0;
        Run(e, 90, () =>
        {
            int now = e.Visible;
            most = Math.Max(most, now);
            falls += now < last ? 1 : 0;
            last = now;
        });
        Assert.InRange(most, 8, PawprintNebula.MaxPrints);
        Assert.True(falls > 15, "Prints never disappear.");
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Yarn_moves_only_when_a_paw_reaches_it_and_comes_to_rest(int seed)
    {
        using KittyAndYarn e = Start<KittyAndYarn>(seed);
        int taps = 0, rests = 0;
        float previous = 0;
        Run(e, 120, () =>
        {
            Assert.InRange(e.Ball.X, 0, 1920);
            Assert.InRange(e.Ball.Y, 0, 1080);
            bool started = previous == 0 && e.BallVelocity != 0;
            Assert.True(!started || e.Taps == taps + 1, "The ball moved by itself.");
            if (e.Taps > taps)
            {
                taps = e.Taps;
                Assert.InRange(e.LastTapGap, 0, 0.16f);
            }

            rests += previous != 0 && e.BallVelocity == 0 ? 1 : 0;
            previous = e.BallVelocity;
        });
        Assert.True(taps >= 8, $"Only {taps} taps in two minutes.");
        Assert.True(rests >= 4);
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Companions_complete_their_meeting_and_never_walk_through_each_other(int seed)
    {
        using MoonlitCompanions e = Start<MoonlitCompanions>(seed);
        List<MoonlitCompanions.Act> acts = [e.Now];
        float greeting = float.MaxValue, least = float.MaxValue;
        Run(e, 110, () =>
        {
            if (acts[^1] != e.Now)
            {
                acts.Add(e.Now);
            }

            least = Math.Min(least, e.Separation);
            greeting = e.Now == MoonlitCompanions.Act.Greet ? Math.Min(greeting, e.Separation) : greeting;
        });
        Assert.InRange(least, 0.5f, 5);
        Assert.InRange(greeting, 1.35f, 1.7f); // Nose to nose.
        Assert.True(acts.Count(a => a == MoonlitCompanions.Act.Part) >= 2);
        for (int i = 1; i < acts.Count; i++)
        {
            Assert.Equal((MoonlitCompanions.Act)(((int)acts[i - 1] + 1) % 5), acts[i]);
        }
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Constellation_forms_a_cat_and_dissolves_again(int seed)
    {
        using FelineConstellation e = Start<FelineConstellation>(seed);
        List<string> phases = [];
        Run(e, 70, () =>
        {
            string? phase = e.Formed > 0.99f && e.Error < 0.03f ? "cat" : e.Formed < 0.01f && e.Error > 0.5f ? "loose" : null;
            if (phase is not null && (phases.Count == 0 || phases[^1] != phase))
            {
                phases.Add(phase);
            }
        });
        Assert.True(phases.Count(p => p == "cat") >= 3, string.Join(' ', phases));
        Assert.True(phases.Count(p => p == "loose") >= 3, string.Join(' ', phases));
    }

    [Fact]
    public void The_face_opens_its_eyes_blinks_and_vanishes_completely()
    {
        using WhiskersInTheDark e = Start<WhiskersInTheDark>(2);
        Scene scene = new();
        int opened = 0;
        bool open = false, dark = false;
        Run(e, 18, () =>
        {
            opened += !open && e.Eyes > 0.95f ? 1 : 0;
            open = e.Eyes > 0.95f || (open && e.Eyes > 0.05f);
            scene.Clear();
            e.Draw(scene);
            dark |= scene.Items.Length == 0;
        });
        Assert.InRange(opened, 2, 4); // The slow blink closes them in between.
        Assert.True(dark);
    }

    [Theory]
    [InlineData(3840, 2160)]
    [InlineData(5120, 1440)]
    [InlineData(1080, 1920)]
    public void The_subject_stays_in_view_on_every_screen(float width, float height)
    {
        Scene scene = new();
        foreach (EffectDescriptor d in EffectCatalog.All.Where(d => d.IsCat))
        {
            using Effect e = d.Create();
            e.Initialize(9, new Viewport(width, height));
            int seen = 0, clipped = 0;
            for (int i = 0; i < 120 * 4; i++)
            {
                for (int k = 0; k < 4; k++)
                {
                    e.Advance(1 / 15.0);
                }

                scene.Clear();
                e.Draw(scene);
                Primitive[] bright = [.. scene.Items.ToArray().Where(p => p.Alpha > 0.3f)];
                if (bright.Length > 20)
                {
                    seen++;
                    int outside = bright.Count(p => p.X < 0 || p.Y < 0 || p.X > width || p.Y > height);
                    clipped += outside > bright.Length * 0.35 ? 1 : 0;
                }
            }

            Assert.True(seen > 250, $"{d.Id} is visible in only {seen} of 480 samples.");
            Assert.True(clipped <= seen * 0.03, $"{d.Id} is cut off by the edge in {clipped} of {seen} samples.");
        }
    }
}
