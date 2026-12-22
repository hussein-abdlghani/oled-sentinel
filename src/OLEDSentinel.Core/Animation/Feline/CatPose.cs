namespace OledSentinel.Core.Animation.Feline;

/// <summary>
/// A posture in body units: X forward, Y up from the ground, Z to the cat's right. Shoulder height is
/// about 0.6. Postures are plain numbers, so any two can be blended and the legs re-solved.
/// </summary>
internal readonly record struct CatPose
{
    public Vector3 Pelvis { get; init; }

    public Vector3 Loin { get; init; }

    public Vector3 Chest { get; init; }

    public Vector3 Head { get; init; }

    /// <summary>X yaw to the cat's right, Y pitch up, Z roll. Radians relative to the body.</summary>
    public Vector3 HeadTurn { get; init; }

    public Vector3 FrontRight { get; init; }

    public Vector3 FrontLeft { get; init; }

    public Vector3 HindRight { get; init; }

    public Vector3 HindLeft { get; init; }

    /// <summary>0 stands on the toes, 1 rests on the whole hind foot as a sitting cat does.</summary>
    public float Seated { get; init; }

    /// <summary>X lift at the base, Y curl upwards along the tail, Z sideways bend along the tail.</summary>
    public Vector3 Tail { get; init; }

    /// <summary>Extra roundness of the torso; a resting cat settles into itself.</summary>
    public float Plump { get; init; }

    /// <summary>How strongly the head and tail outlines show where they lie in front of the body.</summary>
    public float Overlap { get; init; }

    public static CatPose Lerp(in CatPose a, in CatPose b, float t) => new()
    {
        Pelvis = Vector3.Lerp(a.Pelvis, b.Pelvis, t),
        Loin = Vector3.Lerp(a.Loin, b.Loin, t),
        Chest = Vector3.Lerp(a.Chest, b.Chest, t),
        Head = Vector3.Lerp(a.Head, b.Head, t),
        HeadTurn = Vector3.Lerp(a.HeadTurn, b.HeadTurn, t),
        FrontRight = Vector3.Lerp(a.FrontRight, b.FrontRight, t),
        FrontLeft = Vector3.Lerp(a.FrontLeft, b.FrontLeft, t),
        HindRight = Vector3.Lerp(a.HindRight, b.HindRight, t),
        HindLeft = Vector3.Lerp(a.HindLeft, b.HindLeft, t),
        Seated = float.Lerp(a.Seated, b.Seated, t),
        Tail = Vector3.Lerp(a.Tail, b.Tail, t),
        Plump = float.Lerp(a.Plump, b.Plump, t),
        Overlap = float.Lerp(a.Overlap, b.Overlap, t),
    };

    public static readonly CatPose Stand = new()
    {
        Pelvis = new(-0.31f, 0.50f, 0), Loin = new(-0.02f, 0.515f, 0), Chest = new(0.28f, 0.48f, 0), Head = new(0.53f, 0.70f, 0),
        FrontRight = new(0.31f, 0.035f, 0.07f), FrontLeft = new(0.25f, 0.035f, -0.07f),
        HindRight = new(-0.34f, 0.035f, 0.075f), HindLeft = new(-0.42f, 0.035f, -0.075f),
        Tail = new(0.55f, 1.7f, 0),
    };

    public static readonly CatPose Sit = new()
    {
        Pelvis = new(-0.17f, 0.15f, 0), Loin = new(-0.12f, 0.35f, 0), Chest = new(0.07f, 0.49f, 0), Head = new(0.16f, 0.80f, 0),
        FrontRight = new(0.17f, 0.035f, 0.05f), FrontLeft = new(0.15f, 0.035f, -0.05f),
        HindRight = new(0.02f, 0.035f, 0.15f), HindLeft = new(0.01f, 0.035f, -0.15f),
        Seated = 1, Tail = new(-0.3f, 0.45f, -2.9f), Plump = 0.16f,
    };

    /// <summary>Forelegs stretched out, hips high: the first thing a cat does after waking.</summary>
    public static readonly CatPose Bow = new()
    {
        Pelvis = new(-0.27f, 0.54f, 0), Loin = new(-0.05f, 0.42f, 0), Chest = new(0.19f, 0.22f, 0), Head = new(0.45f, 0.31f, 0),
        HeadTurn = new(0, 0.15f, 0),
        FrontRight = new(0.66f, 0.035f, 0.08f), FrontLeft = new(0.60f, 0.035f, -0.08f),
        HindRight = new(-0.27f, 0.035f, 0.08f), HindLeft = new(-0.35f, 0.035f, -0.08f),
        Tail = new(1.35f, 1.5f, 0),
    };

    public static readonly CatPose Arch = new()
    {
        Pelvis = new(-0.20f, 0.51f, 0), Loin = new(0.0f, 0.70f, 0), Chest = new(0.21f, 0.50f, 0), Head = new(0.41f, 0.56f, 0),
        HeadTurn = new(0, -0.35f, 0),
        FrontRight = new(0.20f, 0.035f, 0.07f), FrontLeft = new(0.15f, 0.035f, -0.07f),
        HindRight = new(-0.15f, 0.035f, 0.075f), HindLeft = new(-0.21f, 0.035f, -0.075f),
        Tail = new(1.35f, 1.3f, 0),
    };

    /// <summary>Weight on the forelegs, one hind leg reaching far back.</summary>
    public static readonly CatPose Reach = new()
    {
        Pelvis = new(-0.24f, 0.46f, 0), Loin = new(0.04f, 0.47f, 0), Chest = new(0.33f, 0.50f, 0), Head = new(0.57f, 0.76f, 0),
        HeadTurn = new(0, 0.25f, 0),
        FrontRight = new(0.32f, 0.035f, 0.07f), FrontLeft = new(0.24f, 0.035f, -0.07f),
        HindRight = new(-0.78f, 0.10f, 0.08f), HindLeft = new(-0.24f, 0.035f, -0.075f),
        Tail = new(0.75f, 1.5f, 0),
    };

    /// <summary>Lying on the belly with the forepaws ahead.</summary>
    public static readonly CatPose Lie = new()
    {
        Pelvis = new(-0.25f, 0.15f, 0), Loin = new(0, 0.18f, 0), Chest = new(0.22f, 0.20f, 0), Head = new(0.36f, 0.45f, 0),
        FrontRight = new(0.50f, 0.04f, 0.08f), FrontLeft = new(0.46f, 0.04f, -0.07f),
        HindRight = new(-0.04f, 0.04f, 0.16f), HindLeft = new(-0.06f, 0.04f, -0.16f),
        Seated = 1, Tail = new(-0.1f, 0.3f, -2.4f), Plump = 0.12f, Overlap = 0.35f,
    };

    /// <summary>Curled into a ring on the ground, nose at the tail.</summary>
    public static readonly CatPose Curl = new()
    {
        Pelvis = new(-0.17f, 0.14f, 0.05f), Loin = new(-0.02f, 0.16f, -0.15f), Chest = new(0.17f, 0.14f, -0.04f), Head = new(0.15f, 0.15f, 0.17f),
        HeadTurn = new(2.2f, -0.20f, 0.30f),
        FrontRight = new(0.08f, 0.08f, 0.08f), FrontLeft = new(0.08f, 0.08f, 0.02f),
        HindRight = new(-0.04f, 0.08f, 0.08f), HindLeft = new(-0.04f, 0.08f, 0.02f),
        Seated = 1, Tail = new(-0.1f, 0.1f, -3.3f), Plump = 0.32f, Overlap = 1,
    };

    /// <summary>Asleep on the belly with the chin on the forepaws.</summary>
    public static readonly CatPose Doze = new()
    {
        Pelvis = new(-0.24f, 0.14f, -0.02f), Loin = new(-0.02f, 0.17f, -0.06f), Chest = new(0.19f, 0.15f, 0), Head = new(0.36f, 0.15f, 0.06f),
        HeadTurn = new(0.55f, -0.12f, 0.12f),
        FrontRight = new(0.47f, 0.035f, 0.15f), FrontLeft = new(0.47f, 0.035f, -0.04f),
        HindRight = new(-0.06f, 0.04f, 0.15f), HindLeft = new(-0.10f, 0.04f, -0.16f),
        Seated = 1, Tail = new(-0.1f, 0.1f, -2.9f), Plump = 0.25f, Overlap = 0.9f,
    };

    /// <summary>Belly low, hips slightly raised, ready to spring.</summary>
    public static readonly CatPose Crouch = new()
    {
        Pelvis = new(-0.27f, 0.31f, 0), Loin = new(-0.02f, 0.30f, 0), Chest = new(0.24f, 0.24f, 0), Head = new(0.50f, 0.36f, 0),
        FrontRight = new(0.33f, 0.035f, 0.08f), FrontLeft = new(0.27f, 0.035f, -0.08f),
        HindRight = new(-0.18f, 0.035f, 0.10f), HindLeft = new(-0.25f, 0.035f, -0.10f),
        Seated = 0.45f, Tail = new(-0.1f, 0.9f, 0),
    };

    /// <summary>In the air, fully extended.</summary>
    public static readonly CatPose Leap = new()
    {
        Pelvis = new(-0.33f, 0.42f, 0), Loin = new(-0.02f, 0.50f, 0), Chest = new(0.32f, 0.52f, 0), Head = new(0.58f, 0.68f, 0),
        FrontRight = new(0.72f, 0.44f, 0.07f), FrontLeft = new(0.66f, 0.34f, -0.07f),
        HindRight = new(-0.72f, 0.18f, 0.08f), HindLeft = new(-0.66f, 0.10f, -0.08f),
        Tail = new(0.45f, 1.0f, 0),
    };

    /// <summary>In the air with the legs gathered under the body.</summary>
    public static readonly CatPose Tuck = new()
    {
        Pelvis = new(-0.26f, 0.44f, 0), Loin = new(0.0f, 0.55f, 0), Chest = new(0.27f, 0.47f, 0), Head = new(0.52f, 0.60f, 0),
        FrontRight = new(0.47f, 0.24f, 0.07f), FrontLeft = new(0.40f, 0.19f, -0.07f),
        HindRight = new(-0.09f, 0.20f, 0.08f), HindLeft = new(-0.16f, 0.16f, -0.08f),
        Tail = new(0.75f, 1.2f, 0),
    };

    /// <summary>On its side with the paws in the air's direction: play.</summary>
    public static readonly CatPose Flop = new()
    {
        Pelvis = new(-0.27f, 0.13f, 0), Loin = new(0, 0.14f, 0), Chest = new(0.25f, 0.14f, 0), Head = new(0.48f, 0.17f, 0.03f),
        HeadTurn = new(0.9f, 0.05f, 0.95f),
        FrontRight = new(0.42f, 0.07f, 0.34f), FrontLeft = new(0.33f, 0.19f, 0.36f),
        HindRight = new(-0.20f, 0.05f, 0.38f), HindLeft = new(-0.32f, 0.14f, 0.36f),
        Seated = 0, Tail = new(0, 0.3f, -2.2f), Plump = 0.2f, Overlap = 0.8f,
    };

    /// <summary>Forequarters raised from a crouch with both forepaws free: kneading and batting.</summary>
    public static readonly CatPose Knead = new()
    {
        Pelvis = new(-0.23f, 0.16f, 0), Loin = new(-0.05f, 0.25f, 0), Chest = new(0.16f, 0.29f, 0), Head = new(0.29f, 0.55f, 0),
        HeadTurn = new(0, -0.12f, 0),
        FrontRight = new(0.42f, 0.04f, 0.09f), FrontLeft = new(0.42f, 0.04f, -0.09f),
        HindRight = new(0.0f, 0.04f, 0.15f), HindLeft = new(0.0f, 0.04f, -0.15f),
        Seated = 1, Tail = new(-0.1f, 0.5f, -2.5f), Plump = 0.30f, Overlap = 0.3f,
    };
}
