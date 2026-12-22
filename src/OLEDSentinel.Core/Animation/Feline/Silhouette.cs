using System.Runtime.InteropServices;

namespace OledSentinel.Core.Animation.Feline;

/// <summary>A tapered capsule: the shape swept by a circle that moves from A to B while its radius changes.</summary>
internal readonly record struct Capsule(Vector2 A, Vector2 B, float RadiusA, float RadiusB, int Part)
{
    public float Distance(Vector2 p)
    {
        Vector2 d = B - A;
        float t = Math.Clamp(Vector2.Dot(p - A, d) / Math.Max(d.LengthSquared(), 1e-8f), 0, 1);
        return Vector2.Distance(p, A + d * t) - (RadiusA + (RadiusB - RadiusA) * t);
    }
}

/// <summary>
/// The union of capsules, with soft fillets where different parts meet. <see cref="Trace"/> extracts its
/// outline, so a body drawn from many overlapping pieces still gets one clean contour in any pose.
/// Works in body units (a cat is roughly 1.5 long); reuses its buffers between frames.
/// </summary>
/// <param name="fillet">Size of the rounding between parts.</param>
/// <param name="cell">Sampling distance; cost grows as it shrinks.</param>
internal sealed class Silhouette(float fillet, float cell)
{
    private const int Block = 8;
    private const int Stride = 1 << 12;

    // Marching squares: for each corner pattern, pairs of cell edges (0 bottom, 1 right, 2 top, 3 left).
    private static readonly int[][] Cases =
        [[], [3, 0], [0, 1], [3, 1], [1, 2], [3, 0, 1, 2], [0, 2], [3, 2], [2, 3], [2, 0], [0, 1, 2, 3], [2, 1], [1, 3], [1, 0], [0, 3], []];

    // The two ambiguous patterns when the middle of the cell is inside: the corners are joined.
    private static readonly int[] Joined5 = [1, 0, 3, 2];
    private static readonly int[] Joined10 = [0, 3, 2, 1];

    private readonly List<Capsule> _capsules = [];
    private readonly List<Capsule> _near = [];
    private readonly Dictionary<int, (Vector2 At, int Next)> _links = [];
    private readonly HashSet<int> _hasPrevious = [];
    private readonly List<int> _starts = [];
    private readonly float[] _values = new float[(Block + 1) * (Block + 1)];

    /// <summary>Outline points; consecutive curves are separated by <see cref="CurveEnds"/>. The inside is on the right.</summary>
    public List<Vector2> Points { get; } = [];

    /// <summary>Exclusive end index of each curve in <see cref="Points"/>. Closed curves repeat their first point.</summary>
    public List<int> CurveEnds { get; } = [];

    public void Clear() => _capsules.Clear();

    /// <summary>Capsules of one part must be added together; fillets appear only between parts.</summary>
    public void Add(Vector2 a, Vector2 b, float radiusA, float radiusB, int part) =>
        _capsules.Add(new(a, b, radiusA, radiusB, part));

    /// <summary>Approximate signed distance to the outline, negative inside.</summary>
    public float Distance(Vector2 p) => Distance(CollectionsMarshal.AsSpan(_capsules), p);

    private float Distance(ReadOnlySpan<Capsule> capsules, Vector2 p)
    {
        float total = 10;
        for (int i = 0; i < capsules.Length;)
        {
            int part = capsules[i].Part;
            float d = float.MaxValue;
            for (; i < capsules.Length && capsules[i].Part == part; i++)
            {
                d = Math.Min(d, capsules[i].Distance(p));
            }

            float h = Math.Max(fillet - Math.Abs(total - d), 0);
            total = Math.Min(total, d) - h * h / (4 * fillet);
        }

        return total;
    }

    public void Trace()
    {
        Points.Clear();
        CurveEnds.Clear();
        _links.Clear();
        _hasPrevious.Clear();
        _starts.Clear();
        if (_capsules.Count == 0)
        {
            return;
        }

        Vector2 min = new(float.MaxValue), max = new(float.MinValue);
        foreach (Capsule c in _capsules)
        {
            Vector2 r = new(Math.Max(c.RadiusA, c.RadiusB) + 0.05f);
            min = Vector2.Min(min, Vector2.Min(c.A, c.B) - r);
            max = Vector2.Max(max, Vector2.Max(c.A, c.B) + r);
        }

        // Block positions are fixed in body space, so the sampling pattern does not crawl as the cat moves.
        float size = cell * Block;
        (int x0, int y0) = ((int)MathF.Floor(min.X / size), (int)MathF.Floor(min.Y / size));
        (int x1, int y1) = (Math.Min((int)MathF.Floor(max.X / size), x0 + 60), Math.Min((int)MathF.Floor(max.Y / size), y0 + 60));
        for (int by = y0; by <= y1; by++)
        {
            for (int bx = x0; bx <= x1; bx++)
            {
                March(bx, by, (bx - x0) * Block, (by - y0) * Block);
            }
        }

        Link();
    }

    private void March(int bx, int by, int column, int row)
    {
        float halfDiagonal = cell * Block * 0.7072f;
        Vector2 origin = new Vector2(bx, by) * (cell * Block);
        Vector2 center = origin + new Vector2(cell * Block / 2);
        _near.Clear();
        float nearest = float.MaxValue;
        foreach (Capsule c in _capsules)
        {
            float d = c.Distance(center);
            nearest = Math.Min(nearest, d);
            if (d < halfDiagonal + fillet + 2 * cell)
            {
                _near.Add(c);
            }
        }

        if (nearest > halfDiagonal + fillet || nearest < -halfDiagonal - cell)
        {
            return;
        }

        const int Row = Block + 1;
        ReadOnlySpan<Capsule> near = CollectionsMarshal.AsSpan(_near);
        for (int i = 0; i < _values.Length; i++)
        {
            float d = Distance(near, origin + new Vector2(i % Row, i / Row) * cell);
            _values[i] = d == 0 ? 1e-7f : d;
        }

        for (int y = 0; y < Block; y++)
        {
            for (int x = 0; x < Block; x++)
            {
                int i = y * Row + x;
                (float a, float b, float c, float d) = (_values[i], _values[i + 1], _values[i + Row + 1], _values[i + Row]);
                int pattern = (a < 0 ? 1 : 0) | (b < 0 ? 2 : 0) | (c < 0 ? 4 : 0) | (d < 0 ? 8 : 0);
                int[] edges = pattern is 5 or 10 && a + b + c + d < 0 ? (pattern == 5 ? Joined5 : Joined10) : Cases[pattern];
                for (int e = 0; e < edges.Length; e += 2)
                {
                    int from = Id(edges[e]), to = Id(edges[e + 1]);
                    _links[from] = (At(edges[e]), to);
                    _links.TryAdd(to, (At(edges[e + 1]), -1));
                    _hasPrevious.Add(to);
                    _starts.Add(from);
                }

                int Id(int edge) => edge switch
                {
                    0 => ((row + y) * Stride + column + x) * 2,
                    1 => ((row + y) * Stride + column + x + 1) * 2 + 1,
                    2 => ((row + y + 1) * Stride + column + x) * 2,
                    _ => ((row + y) * Stride + column + x) * 2 + 1,
                };

                Vector2 At(int edge) => origin + cell * edge switch
                {
                    0 => new Vector2(x + a / (a - b), y),
                    1 => new Vector2(x + 1, y + b / (b - c)),
                    2 => new Vector2(x + d / (d - c), y + 1),
                    _ => new Vector2(x, y + a / (a - d)),
                };
            }
        }
    }

    /// <summary>Joins the loose pieces into curves and drops points that add no visible bend.</summary>
    private void Link()
    {
        // Open ends first (they only occur in degenerate input), then the closed curves.
        for (int pass = 0; pass < 2; pass++)
        {
            foreach (int start in _starts)
            {
                if ((pass == 0 && _hasPrevious.Contains(start)) || !_links.TryGetValue(start, out (Vector2 At, int Next) link) || link.Next < 0)
                {
                    continue;
                }

                int first = Points.Count;
                Vector2 begin = link.At;
                Points.Add(begin);
                _links.Remove(start);
                for (int at = link.Next; ; at = link.Next)
                {
                    if (!_links.Remove(at, out link))
                    {
                        Append(begin, first);
                        break;
                    }

                    Append(link.At, first);
                    if (link.Next < 0)
                    {
                        break;
                    }
                }

                CurveEnds.Add(Points.Count);
            }
        }
    }

    private void Append(Vector2 p, int first)
    {
        int n = Points.Count;
        if (n - first >= 2)
        {
            Vector2 before = Points[n - 1] - Points[n - 2], after = p - Points[n - 1];
            float straight = Vector2.Dot(before, after) / Math.Max(before.Length() * after.Length(), 1e-9f);
            if (straight > 0.996f && (p - Points[n - 2]).Length() < 0.09f)
            {
                Points[n - 1] = p;
                return;
            }
        }

        Points.Add(p);
    }
}
