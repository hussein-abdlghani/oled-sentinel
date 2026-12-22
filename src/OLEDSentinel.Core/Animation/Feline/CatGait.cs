namespace OledSentinel.Core.Animation.Feline;

/// <summary>
/// The walk of a cat: a four-beat lateral sequence (hind, then front on the same side). Everything is a
/// function of distance, not time, so a paw on the ground stays exactly where it was put down.
/// </summary>
internal static class CatGait
{
    /// <summary>Distance covered by one full cycle, in body units.</summary>
    public const float Stride = 0.62f;

    /// <summary>Part of the cycle each paw spends on the ground; above one half, as in any walk.</summary>
    public const float Contact = 0.64f;

    /// <summary>Phase offset per paw, in the order of <see cref="Paw"/>.</summary>
    private static readonly float[] Offsets = [0, 0.75f, 0.5f, 0.25f];

    public enum Paw
    {
        HindRight,
        FrontRight,
        HindLeft,
        FrontLeft,
    }

    /// <summary>Position of a paw in its own cycle; below <see cref="Contact"/> it is on the ground.</summary>
    public static float Phase(float cycle, Paw paw)
    {
        float p = cycle + Offsets[(int)paw];
        return p - MathF.Floor(p);
    }

    public static bool IsPlanted(float cycle, Paw paw) => Phase(cycle, paw) < Contact;

    /// <summary>Paw position relative to its resting place: forward reach and height.</summary>
    public static Vector2 Offset(float cycle, Paw paw, float lift)
    {
        const float Reach = Stride * Contact / 2;
        float p = Phase(cycle, paw);
        if (p < Contact)
        {
            return new(Reach - Stride * p, 0);
        }

        float t = (p - Contact) / (1 - Contact);
        return new(-Reach + 2 * Reach * MathUtil.Smooth(t), lift * Math.Max(0, MathF.Sin(MathF.PI * MathF.Pow(t, 0.8f))));
    }

    /// <summary>Applies the walk to a standing or stalking posture.</summary>
    public static CatPose Walk(in CatPose rest, float cycle, float amount)
    {
        float beat = MathF.Tau * 2 * cycle;
        float side = MathF.Tau * cycle;
        Vector3 Step(Vector3 paw, Paw which)
        {
            Vector2 o = Offset(cycle, which, which is Paw.FrontRight or Paw.FrontLeft ? 0.085f : 0.07f) * amount;
            return paw + new Vector3(o.X, o.Y, 0);
        }

        return rest with
        {
            Pelvis = rest.Pelvis + amount * new Vector3(0, 0.010f * MathF.Cos(beat), 0.014f * MathF.Sin(side)),
            Loin = rest.Loin + amount * new Vector3(0, 0.008f * MathF.Sin(beat + 0.6f), -0.018f * MathF.Sin(side)),
            Chest = rest.Chest + amount * new Vector3(0, 0.010f * MathF.Cos(beat + 1.9f), 0.012f * MathF.Sin(side + 1.2f)),
            Head = rest.Head + amount * new Vector3(0.012f * MathF.Sin(beat + 0.4f), 0.010f * MathF.Cos(beat + 2.7f), 0),
            // Resting paws are centred under hip and shoulder while walking.
            HindRight = Step(Vector3.Lerp(rest.HindRight, new(rest.Pelvis.X - 0.05f, rest.HindRight.Y, rest.HindRight.Z * 0.75f), amount), Paw.HindRight),
            HindLeft = Step(Vector3.Lerp(rest.HindLeft, new(rest.Pelvis.X - 0.05f, rest.HindLeft.Y, rest.HindLeft.Z * 0.75f), amount), Paw.HindLeft),
            FrontRight = Step(Vector3.Lerp(rest.FrontRight, new(rest.Chest.X + 0.02f, rest.FrontRight.Y, rest.FrontRight.Z * 0.75f), amount), Paw.FrontRight),
            FrontLeft = Step(Vector3.Lerp(rest.FrontLeft, new(rest.Chest.X + 0.02f, rest.FrontLeft.Y, rest.FrontLeft.Z * 0.75f), amount), Paw.FrontLeft),
        };
    }
}
