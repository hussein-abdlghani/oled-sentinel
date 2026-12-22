using OledSentinel.Core.Animation;
using OledSentinel.Core.Animation.Effects;

namespace OledSentinel.Core.Tests;

/// <summary>Checks that the mathematical effects are what they claim to be.</summary>
public class EffectMathTests
{
    [Fact]
    public void Tesseract_has_16_vertices_of_degree_4_and_32_edges()
    {
        Assert.Equal(16, Tesseract.Vertices.Distinct().Count());
        Assert.Equal(32, Tesseract.Edges.Distinct().Count());
        Assert.All(Enumerable.Range(0, 16), v => Assert.Equal(4, Tesseract.Edges.Count(e => e.A == v || e.B == v)));
        Assert.All(Tesseract.Edges, e => Assert.Equal(1, Vector4.Distance(Tesseract.Vertices[e.A], Tesseract.Vertices[e.B]), 5));
    }

    [Fact]
    public void Four_dimensional_rotation_preserves_length()
    {
        Vector4 v = new(0.3f, -0.8f, 0.5f, 0.1f);
        Vector4 r = Tesseract.Rotate(Tesseract.Rotate(v, 0, 3, 1.1f), 1, 2, -2.3f);
        Assert.Equal(v.Length(), r.Length(), 5);
        Assert.NotEqual(v.W, r.W);
    }

    [Fact]
    public void Projection_never_divides_by_zero()
    {
        for (float z = -10; z <= 10; z += 0.25f)
        {
            Vector2 p = MathUtil.Project(new(1, 1, z), 3, out float scale);
            Assert.True(float.IsFinite(p.X) && scale is > 0 and <= 5.001f);
        }
    }

    [Fact]
    public void Crystals_are_the_named_regular_solids()
    {
        foreach ((Prism.Solid solid, int vertices, int edges) in new[]
                 {
                     (Prism.Solid.Tetrahedron(), 4, 6), (Prism.Solid.Octahedron(), 6, 12), (Prism.Solid.Icosahedron(), 12, 30),
                 })
        {
            Assert.Equal((vertices, edges), (solid.Vertices.Length, solid.Edges.Length));
            Assert.All(solid.Vertices, v => Assert.Equal(1, v.Length(), 5));
        }
    }

    [Fact]
    public void Life_blinker_oscillates_and_block_is_still()
    {
        LifeGrid g = new(8, 8);
        g[2, 3] = g[3, 3] = g[4, 3] = true;
        ulong start = g.Fingerprint();
        g.Advance();
        Assert.True(g[3, 2] && g[3, 3] && g[3, 4] && !g[2, 3] && !g[4, 3]);
        g.Advance();
        Assert.Equal(start, g.Fingerprint());

        LifeGrid block = new(6, 6);
        block[0, 0] = block[1, 0] = block[0, 1] = block[1, 1] = true; // In the corner: edges are dead cells.
        ulong still = block.Fingerprint();
        block.Advance();
        Assert.Equal(still, block.Fingerprint());
    }

    [Fact]
    public void Life_glider_travels_one_cell_diagonally_in_four_generations()
    {
        LifeGrid g = new(12, 12);
        (int X, int Y)[] glider = [(1, 0), (2, 1), (0, 2), (1, 2), (2, 2)];
        foreach ((int x, int y) in glider)
        {
            g[x, y] = true;
        }

        for (int i = 0; i < 4; i++)
        {
            g.Advance();
        }

        Assert.Equal(5, g.Population);
        Assert.All(glider, c => Assert.True(g[c.X + 1, c.Y + 1]));
    }

    [Fact]
    public void Double_pendulum_conserves_energy()
    {
        Chaos.State s = new(2.4, 2.9, 0, 0);
        double energy = s.Energy;
        for (int i = 0; i < 60 * 240; i++)
        {
            s = Chaos.State.Integrate(s, 1.0 / 240);
        }

        Assert.True(s.IsFinite);
        Assert.InRange(s.Energy, energy - 0.05, energy + 0.05);
    }

    [Fact]
    public void Lorenz_trajectory_is_bounded_visits_both_wings_and_has_correct_fixed_points()
    {
        Vector3 p = new(1, 1, 20);
        bool left = false, right = false;
        for (int i = 0; i < 100_000; i++)
        {
            p = StrangeAttractor.Integrate(p, 0.004f);
            Assert.True(p.Length() < 80);
            left |= p.X < -10;
            right |= p.X > 10;
        }

        Assert.True(left && right);
        float r = MathF.Sqrt(8f / 3 * 27);
        Vector3 fixedPoint = new(r, r, 27);
        Assert.True(Vector3.Distance(fixedPoint, StrangeAttractor.Integrate(fixedPoint, 0.004f)) < 1e-4f);
    }

    [Fact]
    public void Kepler_solver_satisfies_the_equation()
    {
        foreach (float e in (float[])[0, 0.1f, 0.3f, 0.6f])
        {
            for (float m = -3; m <= 3; m += 0.37f)
            {
                float x = Orbital.EccentricAnomaly(m + 4 * MathF.Tau, e);
                Assert.Equal(m, x - e * MathF.Sin(x), 3);
            }
        }
    }

    [Fact]
    public void Golden_angle_is_137_5_degrees() => Assert.Equal(137.5078, Fibonacci.GoldenAngle * 180 / Math.PI, 3);

    [Fact]
    public void Ripple_crossings_lie_on_both_circles()
    {
        Vector2 a = new(0, 0), b = new(5, 1);
        Assert.True(Ripples.Intersect(a, 4, b, 3, out Vector2 p, out Vector2 q));
        foreach (Vector2 x in (Vector2[])[p, q])
        {
            Assert.Equal(4, Vector2.Distance(a, x), 4);
            Assert.Equal(3, Vector2.Distance(b, x), 4);
        }

        Assert.False(Ripples.Intersect(a, 1, b, 1, out _, out _)); // Apart
        Assert.False(Ripples.Intersect(a, 20, b, 1, out _, out _)); // Nested
        Assert.False(Ripples.Intersect(a, 1, a, 1, out _, out _)); // Concentric
    }

    [Fact]
    public void Retro_corners_reflect_and_stay_inside()
    {
        Assert.Equal((2f, 10f), Retro.Bounce(3, -10, 100, 0.5f));
        Assert.Equal((97f, -10f), Retro.Bounce(98, 10, 100, 0.5f));
        Assert.Equal((55f, 10f), Retro.Bounce(50, 10, 100, 0.5f));
        Assert.InRange(Retro.Bounce(1, 10_000, 2, 1).Position, 0, 2);
    }
}
