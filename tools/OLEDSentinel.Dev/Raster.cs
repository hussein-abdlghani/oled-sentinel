using System.Buffers.Binary;
using System.IO.Compression;
using OledSentinel.Core.Animation;

namespace OledSentinel.Dev;

/// <summary>
/// A small anti-aliased software renderer for <see cref="Scene"/>. It exists so effects can be viewed
/// and measured on any platform; the shipped app draws the same primitives with WPF.
/// </summary>
public sealed class Raster(int width, int height)
{
    private readonly Vector3[] _pixels = new Vector3[width * height];

    public int Width => width;

    public int Height => height;

    public Vector3 this[int x, int y] => _pixels[y * width + x];

    public void Clear() => Array.Clear(_pixels);

    public void Draw(Scene scene)
    {
        foreach (Primitive p in scene.Items)
        {
            Vector2 a = new(p.X, p.Y);
            Vector3 color = new Vector3(p.Color.R, p.Color.G, p.Color.B) / 255;
            switch (p.Kind)
            {
                case PrimitiveKind.Line:
                    Line(a, new(p.X2, p.Y2), p.Width, color, p.Alpha);
                    break;
                case PrimitiveKind.Disc:
                    Fill(a, p.Radius + 1, color, p.Alpha, d => Math.Clamp(p.Radius - d + 0.5f, 0, 1) * Math.Min(1, p.Radius * 2));
                    break;
                case PrimitiveKind.Glow:
                    Fill(a, p.Radius, color, p.Alpha, d => GlowProfile(d / p.Radius));
                    break;
                case PrimitiveKind.Ring:
                    Fill(a, p.Radius + p.Width, color, p.Alpha, d => Math.Clamp(p.Width / 2 - Math.Abs(d - p.Radius) + 0.5f, 0, 1));
                    break;
            }
        }
    }

    /// <summary>Matches the gradient stops used by the WPF renderer.</summary>
    private static float GlowProfile(float t) => t switch
    {
        >= 1 => 0,
        >= 0.5f => float.Lerp(0.18f, 0, (t - 0.5f) * 2),
        >= 0.2f => float.Lerp(0.55f, 0.18f, (t - 0.2f) / 0.3f),
        _ => float.Lerp(1, 0.55f, t / 0.2f),
    };

    private void Line(Vector2 a, Vector2 b, float lineWidth, Vector3 color, float alpha)
    {
        Vector2 d = b - a;
        float length = Math.Max(d.Length(), 1e-4f);
        Vector2 unit = d / length;
        float half = lineWidth / 2;
        float reach = half + 1;
        (int y0, int y1) = Span(Math.Min(a.Y, b.Y) - reach, Math.Max(a.Y, b.Y) + reach, height);
        for (int y = y0; y <= y1; y++)
        {
            // Restrict each row to the part of the line that can touch it.
            float x0 = Math.Min(a.X, b.X), x1 = Math.Max(a.X, b.X);
            if (Math.Abs(d.Y) > 1e-3f)
            {
                float t0 = (y - reach - a.Y) / d.Y, t1 = (y + reach - a.Y) / d.Y;
                (t0, t1) = (Math.Clamp(Math.Min(t0, t1), 0, 1), Math.Clamp(Math.Max(t0, t1), 0, 1));
                (x0, x1) = (Math.Min(a.X + d.X * t0, a.X + d.X * t1), Math.Max(a.X + d.X * t0, a.X + d.X * t1));
            }

            (int left, int right) = Span(x0 - reach, x1 + reach, width);
            for (int x = left; x <= right; x++)
            {
                Vector2 q = new Vector2(x + 0.5f, y + 0.5f) - a;
                float along = Vector2.Dot(q, unit);
                float across = Math.Abs(q.X * unit.Y - q.Y * unit.X);
                float coverage = Math.Clamp(half - across + 0.5f, 0, Math.Min(1, lineWidth))
                    * Math.Clamp(Math.Min(along, length - along) + 0.5f, 0, 1);
                Blend(x, y, color, alpha * coverage);
            }
        }
    }

    private void Fill(Vector2 c, float reach, Vector3 color, float alpha, Func<float, float> coverage)
    {
        (int y0, int y1) = Span(c.Y - reach, c.Y + reach, height);
        (int x0, int x1) = Span(c.X - reach, c.X + reach, width);
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                Blend(x, y, color, alpha * coverage(Vector2.Distance(new(x + 0.5f, y + 0.5f), c)));
            }
        }
    }

    private static (int, int) Span(float from, float to, int size) =>
        ((int)Math.Clamp(MathF.Floor(from), 0, size), (int)Math.Clamp(MathF.Ceiling(to), -1, size - 1));

    private void Blend(int x, int y, Vector3 color, float alpha)
    {
        if (alpha > 0)
        {
            ref Vector3 p = ref _pixels[y * width + x];
            p = Vector3.Lerp(p, color, alpha);
        }
    }

    /// <summary>Fraction of pixels whose brightest channel exceeds the threshold (0 to 1).</summary>
    public double LitFraction(float threshold) =>
        _pixels.Count(p => Math.Max(p.X, Math.Max(p.Y, p.Z)) > threshold) / (double)_pixels.Length;

    /// <summary>Mean brightness of all pixels relative to full white.</summary>
    public double MeanLevel() => _pixels.Sum(p => (double)(p.X + p.Y + p.Z) / 3) / _pixels.Length;

    public byte[] ToRgb()
    {
        byte[] rgb = new byte[_pixels.Length * 3];
        for (int i = 0; i < _pixels.Length; i++)
        {
            rgb[i * 3] = (byte)(_pixels[i].X * 255 + 0.5f);
            rgb[i * 3 + 1] = (byte)(_pixels[i].Y * 255 + 0.5f);
            rgb[i * 3 + 2] = (byte)(_pixels[i].Z * 255 + 0.5f);
        }

        return rgb;
    }
}

public static class Png
{
    /// <param name="channels">3 for RGB or 4 for RGBA.</param>
    public static byte[] Encode(byte[] pixels, int width, int height, int channels)
    {
        using MemoryStream output = new();
        output.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        byte[] header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        header[8] = 8;
        header[9] = (byte)(channels == 4 ? 6 : 2);
        Chunk(output, "IHDR"u8, header);

        using MemoryStream data = new();
        using (ZLibStream zlib = new(data, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            int stride = width * channels;
            for (int y = 0; y < height; y++)
            {
                zlib.WriteByte(0);
                zlib.Write(pixels, y * stride, stride);
            }
        }

        Chunk(output, "IDAT"u8, data.ToArray());
        Chunk(output, "IEND"u8, []);
        return output.ToArray();
    }

    private static void Chunk(Stream output, ReadOnlySpan<byte> type, byte[] data)
    {
        byte[] body = [.. type, .. data];
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        output.Write(number);
        output.Write(body);
        uint crc = 0xFFFFFFFF;
        foreach (byte b in body)
        {
            crc ^= b;
            for (int k = 0; k < 8; k++)
            {
                crc = (crc & 1) != 0 ? 0xEDB88320 ^ (crc >> 1) : crc >> 1;
            }
        }

        BinaryPrimitives.WriteUInt32BigEndian(number, ~crc);
        output.Write(number);
    }
}
