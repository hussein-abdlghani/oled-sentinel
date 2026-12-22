using System.Windows;
using System.Windows.Media;
using OledSentinel.Core.Animation;

namespace OledSentinel.App.Rendering;

/// <summary>
/// Draws a <see cref="Scene"/> with WPF's retained, hardware-accelerated primitives. Colours, alphas and
/// widths are quantised slightly so that frozen pens and brushes are reused instead of allocated per frame.
/// </summary>
internal sealed class SceneRenderer
{
    private const int CacheLimit = 6000;
    private const int AlphaLevels = 63;

    private readonly Dictionary<uint, SolidColorBrush> _solid = [];
    private readonly Dictionary<uint, RadialGradientBrush> _glow = [];
    private readonly Dictionary<ulong, Pen> _pens = [];

    public int CachedResources => _solid.Count + _glow.Count + _pens.Count;

    public void Draw(DrawingContext dc, Scene scene)
    {
        if (CachedResources > CacheLimit)
        {
            _solid.Clear();
            _glow.Clear();
            _pens.Clear();
        }

        foreach (Primitive p in scene.Items)
        {
            uint key = Key(p);
            Point at = new(p.X, p.Y);
            switch (p.Kind)
            {
                case PrimitiveKind.Line:
                    dc.DrawLine(PenFor(key, p.Width), at, new Point(p.X2, p.Y2));
                    break;
                case PrimitiveKind.Disc:
                    dc.DrawEllipse(Solid(key), null, at, p.Radius, p.Radius);
                    break;
                case PrimitiveKind.Glow:
                    dc.DrawEllipse(Glow(key), null, at, p.Radius, p.Radius);
                    break;
                case PrimitiveKind.Ring:
                    dc.DrawEllipse(null, PenFor(key, p.Width), at, p.Radius, p.Radius);
                    break;
            }
        }
    }

    /// <summary>Five bits per channel plus a square-root alpha scale, which keeps faint fades smooth.</summary>
    private static uint Key(in Primitive p)
    {
        uint alpha = (uint)Math.Max(1, MathF.Round(MathF.Sqrt(p.Alpha) * AlphaLevels));
        return (alpha << 24) | ((uint)(p.Color.R & 0xF8) << 16) | ((uint)(p.Color.G & 0xF8) << 8) | (uint)(p.Color.B & 0xF8);
    }

    private static Color ColorOf(uint key, double scale = 1)
    {
        double alpha = (key >> 24) / (double)AlphaLevels;
        static byte Expand(uint c) => (byte)((c & 0xF8) | ((c & 0xF8) >> 5));
        return Color.FromArgb((byte)Math.Round(255 * alpha * alpha * scale), Expand(key >> 16), Expand(key >> 8), Expand(key));
    }

    private SolidColorBrush Solid(uint key)
    {
        if (!_solid.TryGetValue(key, out SolidColorBrush? brush))
        {
            brush = new SolidColorBrush(ColorOf(key));
            brush.Freeze();
            _solid[key] = brush;
        }

        return brush;
    }

    private RadialGradientBrush Glow(uint key)
    {
        if (!_glow.TryGetValue(key, out RadialGradientBrush? brush))
        {
            brush = new RadialGradientBrush
            {
                GradientStops =
                [
                    new GradientStop(ColorOf(key), 0),
                    new GradientStop(ColorOf(key, 0.55), 0.2),
                    new GradientStop(ColorOf(key, 0.18), 0.5),
                    new GradientStop(ColorOf(key, 0), 1),
                ],
            };
            brush.Freeze();
            _glow[key] = brush;
        }

        return brush;
    }

    private Pen PenFor(uint key, float width)
    {
        uint eighths = (uint)Math.Clamp(MathF.Round(width * 8), 1, 4096);
        ulong penKey = ((ulong)eighths << 32) | key;
        if (!_pens.TryGetValue(penKey, out Pen? pen))
        {
            pen = new Pen(Solid(key), eighths / 8.0);
            pen.Freeze();
            _pens[penKey] = pen;
        }

        return pen;
    }
}

/// <summary>A single retained visual whose content is replaced each frame. No per-frame layout or UI elements.</summary>
internal sealed class AnimationSurface : FrameworkElement
{
    private readonly DrawingVisual _visual = new();
    private readonly SceneRenderer _renderer = new();

    public AnimationSurface()
    {
        AddVisualChild(_visual);
        IsHitTestVisible = false;
        ClipToBounds = true;
    }

    public Viewport Area => Viewport.From(ActualWidth, ActualHeight);

    protected override int VisualChildrenCount => 1;

    protected override Visual GetVisualChild(int index) => _visual;

    public void Present(Scene scene)
    {
        using DrawingContext dc = _visual.RenderOpen();
        _renderer.Draw(dc, scene);
    }

    public void Clear()
    {
        using DrawingContext dc = _visual.RenderOpen();
    }
}
