namespace OledSentinel.Core.Animation.Effects;

/// <summary>Conway's Game of Life (B3/S23) on a bounded grid. Cells outside the grid are dead.</summary>
public sealed class LifeGrid(int columns, int rows)
{
    private bool[] _cells = new bool[columns * rows];
    private bool[] _next = new bool[columns * rows];

    public int Columns => columns;

    public int Rows => rows;

    public int Population => _cells.Count(c => c);

    public bool this[int x, int y]
    {
        get => x >= 0 && y >= 0 && x < columns && y < rows && _cells[y * columns + x];
        set
        {
            if (x >= 0 && y >= 0 && x < columns && y < rows)
            {
                _cells[y * columns + x] = value;
            }
        }
    }

    public void Advance()
    {
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                int n = 0;
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if ((dx != 0 || dy != 0) && this[x + dx, y + dy])
                        {
                            n++;
                        }
                    }
                }

                _next[y * columns + x] = n == 3 || (n == 2 && this[x, y]);
            }
        }

        (_cells, _next) = (_next, _cells);
    }

    public ulong Fingerprint()
    {
        ulong hash = 14695981039346656037;
        foreach (bool c in _cells)
        {
            hash = (hash ^ (c ? 1UL : 2UL)) * 1099511628211;
        }

        return hash;
    }
}

/// <summary>Drifting Life colonies. Long-lived cells dim, and stagnant colonies fade out and are reseeded.</summary>
public sealed class Life : Effect
{
    private const int Columns = 46;
    private const int Rows = 34;
    private const float Generation = 0.32f;
    private const float FadeTime = 2.5f;
    private const int MaxGenerations = 220;

    private static readonly string[][] Patterns =
    [
        [".##", "##.", ".#."],                // R-pentomino
        [".#.....", "...#...", "##..###"],    // Acorn
        ["......#.", "##......", ".#...###"], // Diehard
        ["###.#", "#....", "...##", ".##.#", "#.#.#"], // A small infinite-growth seed
    ];

    private static readonly (Rgb Young, Rgb Old)[] Palettes =
        [(new(150, 255, 210), new(50, 120, 200)), (new(255, 190, 140), new(170, 60, 160)), (new(170, 215, 255), new(110, 80, 220))];

    private Colony[] _colonies = [];

    protected override void Reset() => _colonies = [.. Enumerable.Range(0, Count(3)).Select(i => Spawn(Palettes[i % Palettes.Length]))];

    private Colony Spawn((Rgb, Rgb) palette)
    {
        Colony c = new() { Path = new Wander(Rng, Area, 230 * U, 1.4f), Palette = palette };
        int seeds = Rng.Next(1, 4);
        for (int s = 0; s < seeds; s++)
        {
            string[] pattern = Patterns[Rng.Next(Patterns.Length)];
            int left = Rng.Next(Columns / 4, Columns * 3 / 4 - 7);
            int top = Rng.Next(Rows / 4, Rows * 3 / 4 - 4);
            bool flip = Chance(0.5f);
            for (int y = 0; y < pattern.Length; y++)
            {
                for (int x = 0; x < pattern[y].Length; x++)
                {
                    if (pattern[y][x] == '#')
                    {
                        c.Grid[flip ? left + y : left + x, flip ? top + x : top + y] = true;
                    }
                }
            }
        }

        return c;
    }

    protected override void Step(float dt)
    {
        for (int i = 0; i < _colonies.Length; i++)
        {
            Colony c = _colonies[i];
            c.Age += dt;
            c.Clock += dt;
            if (c.EndingSince is { } since)
            {
                if (c.Age - since > FadeTime)
                {
                    _colonies[i] = Spawn(c.Palette);
                    continue;
                }
            }

            if (c.Clock >= Generation)
            {
                c.Clock -= Generation;
                Evolve(c);
            }

            // Each cell's light eases toward its state, so births and deaths are never abrupt.
            float ease = 1 - MathF.Exp(-dt * 9);
            for (int k = 0; k < c.Light.Length; k++)
            {
                bool alive = c.Grid[k % Columns, k / Columns];
                float target = alive ? 0.12f + 0.78f * MathF.Exp(-c.Alive[k] * 0.16f) : 0;
                c.Light[k] += (target - c.Light[k]) * ease;
            }
        }
    }

    private static void Evolve(Colony c)
    {
        c.Grid.Advance();
        c.Generations++;
        for (int k = 0; k < c.Alive.Length; k++)
        {
            c.Alive[k] = c.Grid[k % Columns, k / Columns] ? Math.Min(c.Alive[k] + 1, 1000) : 0;
        }

        // A repeated fingerprint among recent generations means still lifes or short oscillators only.
        ulong print = c.Grid.Fingerprint();
        bool stagnant = c.Recent.Contains(print) || c.Generations > MaxGenerations;
        c.Recent[c.Generations % c.Recent.Length] = print;
        if (stagnant)
        {
            c.EndingSince ??= c.Age;
        }
    }

    public override void Draw(Scene scene)
    {
        float cell = 9.5f * U;
        foreach (Colony c in _colonies)
        {
            float life = MathUtil.Smooth(c.Age / 1.5f) * (c.EndingSince is { } since ? 1 - MathUtil.Smooth((c.Age - since) / FadeTime) : 1);
            Vector2 corner = c.Path.At(Time) - new Vector2(Columns, Rows) * (cell / 2);
            for (int k = 0; k < c.Light.Length; k++)
            {
                float light = c.Light[k];
                if (light > 0.02f)
                {
                    Vector2 p = corner + new Vector2(k % Columns + 0.5f, k / Columns + 0.5f) * cell;
                    scene.Disc(p, cell * (0.22f + 0.16f * light), Rgb.Lerp(c.Palette.Old, c.Palette.Young, light * 1.2f), light * life);
                }
            }
        }
    }

    private sealed class Colony
    {
        public LifeGrid Grid { get; } = new(Columns, Rows);
        public int[] Alive { get; } = new int[Columns * Rows];
        public float[] Light { get; } = new float[Columns * Rows];
        public ulong[] Recent { get; } = new ulong[6];
        public required Wander Path;
        public (Rgb Young, Rgb Old) Palette;
        public float Age;
        public float Clock;
        public float? EndingSince;
        public int Generations;
    }
}
