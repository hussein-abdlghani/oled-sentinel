namespace OledSentinel.Core.Animation.Effects;

/// <summary>Columns of invented glyphs, each built from strokes on a 3×4 lattice. No font is involved.</summary>
public sealed class DigitalRain : Effect
{
    private const int GlyphCount = 40;

    private static readonly Rgb[] Tints = [new(255, 176, 84), new(120, 190, 255), new(214, 130, 255)];
    private static readonly (Vector2 A, Vector2 B)[][] Glyphs = BuildGlyphs();

    private Column[] _columns = [];

    private static (Vector2 A, Vector2 B)[][] BuildGlyphs()
    {
        // A fixed seed gives a stable alphabet: 2 to 4 connected strokes between lattice points.
        Random rng = new(7919);
        (Vector2, Vector2)[][] glyphs = new (Vector2, Vector2)[GlyphCount][];
        for (int g = 0; g < GlyphCount; g++)
        {
            (Vector2, Vector2)[] strokes = new (Vector2, Vector2)[rng.Next(2, 5)];
            (int x, int y) = (rng.Next(3), rng.Next(4));
            for (int s = 0; s < strokes.Length; s++)
            {
                (int nx, int ny) = (x, y);
                while ((nx, ny) == (x, y) || (Math.Abs(nx - x) == 2 && Math.Abs(ny - y) == 1))
                {
                    (nx, ny) = rng.Next(3) == 0 ? (rng.Next(3), rng.Next(4)) : rng.Next(2) == 0 ? (rng.Next(3), y) : (x, rng.Next(4));
                }

                strokes[s] = (new(x / 2f - 0.5f, y / 3f - 0.5f), new(nx / 2f - 0.5f, ny / 3f - 0.5f));
                (x, y) = rng.Next(4) == 0 ? (rng.Next(3), rng.Next(4)) : (nx, ny);
            }

            glyphs[g] = strokes;
        }

        return glyphs;
    }

    protected override void Reset()
    {
        _columns = new Column[Count(17)];
        for (int i = 0; i < _columns.Length; i++)
        {
            _columns[i] = Spawn();
            _columns[i].Head = Range(0, Area.Height / _columns[i].Pitch);
        }
    }

    private Column Spawn()
    {
        float size = Range(15, 28) * U;
        int[] glyphs = new int[Rng.Next(9, 17)];
        for (int i = 0; i < glyphs.Length; i++)
        {
            glyphs[i] = Rng.Next(GlyphCount);
        }

        return new Column
        {
            X = Range(size, Area.Width - size),
            Size = size,
            Pitch = size * 1.6f,
            Speed = Range(2.2f, 5.5f),
            Glyphs = glyphs,
            Tint = Tints[Rng.Next(Tints.Length)],
            Head = -Range(0, 8),
        };
    }

    protected override void Step(float dt)
    {
        for (int i = 0; i < _columns.Length; i++)
        {
            Column c = _columns[i];
            int before = (int)MathF.Floor(c.Head);
            c.Head += c.Speed * dt;
            if ((int)MathF.Floor(c.Head) != before)
            {
                c.Glyphs[Mod((int)MathF.Floor(c.Head), c.Glyphs.Length)] = Rng.Next(GlyphCount);
            }

            if (Chance(dt * 1.6f))
            {
                c.Glyphs[Rng.Next(c.Glyphs.Length)] = Rng.Next(GlyphCount);
            }

            if ((c.Head - c.Glyphs.Length) * c.Pitch > Area.Height)
            {
                _columns[i] = Spawn();
            }
        }
    }

    private static int Mod(int a, int n) => ((a % n) + n) % n;

    public override void Draw(Scene scene)
    {
        foreach (Column c in _columns)
        {
            int head = (int)MathF.Floor(c.Head);
            for (int i = 0; i < c.Glyphs.Length; i++)
            {
                int row = head - i;
                float age = c.Head - row;
                float rest = Math.Clamp(1 - age / c.Glyphs.Length, 0, 1);
                Vector2 p = new(c.X, row * c.Pitch);
                if (p.Y < -c.Size || p.Y > Area.Height + c.Size)
                {
                    continue;
                }

                // The leading glyph fades in and is nearly white; the rest cool down behind it.
                float fresh = Math.Clamp(1 - age / 2.2f, 0, 1);
                float alpha = Math.Min(1, age * 2.5f) * (0.62f * rest * rest + 0.3f * fresh);
                Rgb color = Rgb.Lerp(c.Tint, new(255, 250, 240), fresh * 0.75f);
                foreach ((Vector2 a, Vector2 b) in Glyphs[c.Glyphs[Mod(row, c.Glyphs.Length)]])
                {
                    scene.Line(p + a * new Vector2(c.Size * 0.72f, c.Size), p + b * new Vector2(c.Size * 0.72f, c.Size), 1.8f * U, color, alpha);
                }
            }
        }
    }

    private sealed class Column
    {
        public float X;
        public float Size;
        public float Pitch;
        public float Speed;
        public float Head;
        public Rgb Tint;
        public int[] Glyphs = [];
    }
}
