using System.Text.Json.Serialization;
using OledSentinel.Core.Animation;
using OledSentinel.Core.Protection;

namespace OledSentinel.Core.Configuration;

/// <param name="Name">Remembered only so a disconnected display can be named in the UI.</param>
public sealed record DisplayChoice(string Id, string Name);

/// <summary>User preferences as stored in settings.json.</summary>
public sealed record Settings
{
    public const int CurrentSchema = 1;
    public const int MinMinutes = 1;
    public const int MaxMinutes = 240;
    public const int MinBrightness = 10;
    public const int MaxBrightness = 100;
    public const int MinShuffleSeconds = 30;
    public const int MaxShuffleSeconds = 1800;

    public static readonly IReadOnlyList<int> AllowedFps = [15, 30, 60];

    public int SchemaVersion { get; init; } = CurrentSchema;

    /// <summary>False until the first-run window has been saved. Nothing activates before that.</summary>
    public bool SetupCompleted { get; init; }

    public bool Enabled { get; init; } = true;

    public int ActivateMinutes { get; init; } = 3;

    public int DimMinutes { get; init; } = 10;

    public int BlackoutMinutes { get; init; } = 20;

    public bool Shuffle { get; init; } = true;

    public int ShuffleSeconds { get; init; } = 120;

    public int Fps { get; init; } = 30;

    public int BrightnessPercent { get; init; } = 80;

    public bool LaunchAtSignIn { get; init; } = true;

    public bool AllDisplays { get; init; }

    public IReadOnlyList<DisplayChoice> Displays { get; init; } = [];

    /// <summary>Stored as exclusions so effects added in later versions are enabled by default.</summary>
    public IReadOnlyList<string> DisabledAnimations { get; init; } = [];

    /// <summary>Written by 1.1.0 only: how many effects existed then. Cleared when a file is loaded.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? KnownAnimations { get; init; }

    /// <summary>Enabled effects in catalogue order. Empty means the overlay stays plain black.</summary>
    public IReadOnlyList<string> EnabledAnimations() =>
        [.. EffectCatalog.All.Select(e => e.Id).Where(id => !DisabledAnimations.Contains(id))];

    public ProtectionPolicy ToPolicy() => new(
        Enabled && SetupCompleted,
        TimeSpan.FromMinutes(ActivateMinutes),
        TimeSpan.FromMinutes(DimMinutes),
        TimeSpan.FromMinutes(BlackoutMinutes),
        EnabledAnimations().Count > 0);
}
