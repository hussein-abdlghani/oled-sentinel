namespace OledSentinel.Dev;

/// <summary>
/// Draws the app icon: a dark rounded tile, a thin shield outline shading from cyan to violet, and a
/// single glowing pixel in its centre. Computed from distance functions, so every size is crisp.
/// </summary>
public static class IconBuilder
{
    private static readonly int[] Sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256];
    private static readonly Vector3 Cyan = new(0.30f, 0.88f, 1.00f);
    private static readonly Vector3 Violet = new(0.62f, 0.36f, 1.00f);

    public static byte[] Build()
    {
        byte[][] images = [.. Sizes.Select(s => s == 256 ? Png.Encode(Render(s), s, s, 4) : Dib(Render(s), s))];
        using MemoryStream stream = new();
        using BinaryWriter w = new(stream);
        w.Write((short)0);
        w.Write((short)1);
        w.Write((short)Sizes.Length);
        int offset = 6 + 16 * Sizes.Length;
        for (int i = 0; i < Sizes.Length; i++)
        {
            w.Write((byte)Sizes[i]); // 256 wraps to 0, as the format requires.
            w.Write((byte)Sizes[i]);
            w.Write((short)0);
            w.Write((short)1);
            w.Write((short)32);
            w.Write(images[i].Length);
            w.Write(offset);
            offset += images[i].Length;
        }

        foreach (byte[] image in images)
        {
            w.Write(image);
        }

        w.Flush();
        return stream.ToArray();
    }

    /// <summary>Returns straight-alpha RGBA.</summary>
    public static byte[] Render(int size)
    {
        const int Samples = 4;
        byte[] rgba = new byte[size * size * 4];
        // Relatively heavier strokes at tray sizes keep the outline legible.
        float stroke = size <= 24 ? 0.062f : size <= 48 ? 0.046f : 0.034f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector3 color = default;
                float alpha = 0;
                for (int s = 0; s < Samples * Samples; s++)
                {
                    Vector2 p = new((x + (s % Samples + 0.5f) / Samples) / size * 2 - 1, (y + (s / Samples + 0.5f) / Samples) / size * 2 - 1);
                    if (Tile(p) <= 0)
                    {
                        color += Shade(p, stroke);
                        alpha++;
                    }
                }

                int i = (y * size + x) * 4;
                if (alpha > 0)
                {
                    color = Vector3.Clamp(color / alpha, Vector3.Zero, Vector3.One) * 255;
                    (rgba[i], rgba[i + 1], rgba[i + 2]) = ((byte)color.X, (byte)color.Y, (byte)color.Z);
                    rgba[i + 3] = (byte)(alpha / (Samples * Samples) * 255);
                }
            }
        }

        return rgba;
    }

    private static float Tile(Vector2 p)
    {
        const float Radius = 0.42f;
        Vector2 q = Vector2.Abs(p) - new Vector2(0.98f - Radius);
        return Vector2.Max(q, Vector2.Zero).Length() + Math.Min(Math.Max(q.X, q.Y), 0) - Radius;
    }

    private static Vector3 Shade(Vector2 p, float stroke)
    {
        Vector3 ink = Vector3.Lerp(Cyan, Violet, Math.Clamp((p.Y + 0.7f) / 1.4f, 0, 1));
        float edge = Shield(p);
        float line = 1 - Smooth((edge - stroke) / 0.03f);
        float halo = MathF.Exp(-edge * 9) * 0.34f;

        Vector2 heart = p - new Vector2(0, -0.08f);
        float r = heart.Length();
        float core = 1 - Smooth((r - 0.115f - stroke * 0.5f) / 0.03f);
        float glow = MathF.Exp(-r * 5.5f) * 0.75f;

        Vector3 background = Vector3.Lerp(new(0.035f, 0.035f, 0.055f), new(0.01f, 0.01f, 0.016f), (p.Y + 1) / 2);
        Vector3 c = background + ink * halo + Vector3.Lerp(Cyan, Violet, 0.4f) * glow;
        c = Vector3.Lerp(c, ink, line);
        return Vector3.Lerp(c, new(0.93f, 0.97f, 1), core);
    }

    /// <summary>A gently arched top whose straight shoulders taper to a point.</summary>
    private static readonly Vector2[] ShieldOutline = BuildOutline();

    private static Vector2[] BuildOutline()
    {
        List<Vector2> right = [];
        for (int i = 0; i <= 8; i++)
        {
            float t = i / 8f;
            right.Add(new(0.56f * t, -0.66f + 0.10f * t * t));
        }

        for (int i = 0; i <= 24; i++)
        {
            float t = i / 24f;
            right.Add(new(0.56f * MathF.Pow(1 - MathF.Pow(t, 2.2f), 0.8f), -0.10f + 0.78f * t));
        }

        return [.. right, .. right.Select(p => new Vector2(-p.X, p.Y)).Reverse()];
    }

    /// <summary>Distance to the outline.</summary>
    private static float Shield(Vector2 p)
    {
        float best = float.MaxValue;
        for (int i = 1; i < ShieldOutline.Length; i++)
        {
            (Vector2 a, Vector2 b) = (ShieldOutline[i - 1], ShieldOutline[i]);
            Vector2 d = b - a;
            float t = Math.Clamp(Vector2.Dot(p - a, d) / Math.Max(d.LengthSquared(), 1e-9f), 0, 1);
            best = Math.Min(best, Vector2.DistanceSquared(p, a + d * t));
        }

        return MathF.Sqrt(best);
    }

    private static float Smooth(float t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>A 32-bit bottom-up bitmap followed by the (unused but required) 1-bit mask.</summary>
    private static byte[] Dib(byte[] rgba, int size)
    {
        using MemoryStream stream = new();
        using BinaryWriter w = new(stream);
        int mask = (size + 31) / 32 * 4 * size;
        foreach (int v in (int[])[40, size, size * 2])
        {
            w.Write(v);
        }

        w.Write((short)1);
        w.Write((short)32);
        w.Write(0);
        w.Write(size * size * 4 + mask);
        w.Write(new byte[16]);
        for (int y = size - 1; y >= 0; y--)
        {
            for (int x = 0; x < size; x++)
            {
                int i = (y * size + x) * 4;
                w.Write([rgba[i + 2], rgba[i + 1], rgba[i], rgba[i + 3]]);
            }
        }

        w.Write(new byte[mask]);
        w.Flush();
        return stream.ToArray();
    }
}
