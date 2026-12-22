using OledSentinel.Core.Animation;

namespace OledSentinel.Core.Configuration;

public static class SettingsValidator
{
    /// <summary>Returns user-readable problems; an empty list means the settings can be saved.</summary>
    public static IReadOnlyList<string> Validate(Settings s)
    {
        List<string> errors = [];
        foreach ((string name, int value) in new[]
                 {
                     ("Start", s.ActivateMinutes), ("Dim", s.DimMinutes), ("Full black", s.BlackoutMinutes),
                 })
        {
            if (value is < Settings.MinMinutes or > Settings.MaxMinutes)
            {
                errors.Add($"{name} time must be between {Settings.MinMinutes} and {Settings.MaxMinutes} minutes.");
            }
        }

        if (s.DimMinutes <= s.ActivateMinutes)
        {
            errors.Add("Dimming must begin later than the animations.");
        }

        if (s.BlackoutMinutes <= s.DimMinutes)
        {
            errors.Add("Full black must begin later than dimming.");
        }

        if (!Settings.AllowedFps.Contains(s.Fps))
        {
            errors.Add("Frame rate must be 15, 30 or 60.");
        }

        if (s.BrightnessPercent is < Settings.MinBrightness or > Settings.MaxBrightness)
        {
            errors.Add($"Brightness must be between {Settings.MinBrightness}% and {Settings.MaxBrightness}%.");
        }

        if (s.ShuffleSeconds is < Settings.MinShuffleSeconds or > Settings.MaxShuffleSeconds)
        {
            errors.Add("Animation change interval is out of range.");
        }

        if (!s.AllDisplays && s.Displays.Count == 0)
        {
            errors.Add("Choose at least one display to protect.");
        }

        return errors;
    }

    /// <summary>
    /// Repairs a loaded file: out-of-range numbers are clamped and an unordered schedule falls back to
    /// the default one. The display selection is never guessed.
    /// </summary>
    public static Settings Normalize(Settings s, out bool changed)
    {
        Settings defaults = new();
        Settings fixedUp = s with
        {
            SchemaVersion = Settings.CurrentSchema,
            ActivateMinutes = Math.Clamp(s.ActivateMinutes, Settings.MinMinutes, Settings.MaxMinutes),
            DimMinutes = Math.Clamp(s.DimMinutes, Settings.MinMinutes, Settings.MaxMinutes),
            BlackoutMinutes = Math.Clamp(s.BlackoutMinutes, Settings.MinMinutes, Settings.MaxMinutes),
            Fps = Settings.AllowedFps.Contains(s.Fps) ? s.Fps : defaults.Fps,
            BrightnessPercent = Math.Clamp(s.BrightnessPercent, Settings.MinBrightness, Settings.MaxBrightness),
            ShuffleSeconds = Math.Clamp(s.ShuffleSeconds, Settings.MinShuffleSeconds, Settings.MaxShuffleSeconds),
            Displays = s.Displays is null ? [] : [.. s.Displays.Where(d => !string.IsNullOrWhiteSpace(d?.Id))],
            DisabledAnimations = s.DisabledAnimations is null ? [] : [.. s.DisabledAnimations.Where(a => a is not null).Distinct()],
        };

        if (fixedUp.DimMinutes <= fixedUp.ActivateMinutes || fixedUp.BlackoutMinutes <= fixedUp.DimMinutes)
        {
            fixedUp = fixedUp with
            {
                ActivateMinutes = defaults.ActivateMinutes,
                DimMinutes = defaults.DimMinutes,
                BlackoutMinutes = defaults.BlackoutMinutes,
            };
        }

        if (!fixedUp.AllDisplays && fixedUp.Displays.Count == 0)
        {
            fixedUp = fixedUp with { SetupCompleted = false };
        }

        changed = s.Displays is null || s.DisabledAnimations is null
            || fixedUp.Displays.Count != s.Displays.Count
            || fixedUp.DisabledAnimations.Count != s.DisabledAnimations.Count
            || fixedUp with { Displays = s.Displays, DisabledAnimations = s.DisabledAnimations } != s;
        return fixedUp;
    }

    /// <summary>
    /// Decides about effects that were added after the file was saved. They are on, unless the user had
    /// turned off more than half of the effects known then: that is a hand-picked list, or plain black.
    /// </summary>
    public static Settings AdoptNewAnimations(Settings s)
    {
        int known = Math.Clamp(s.KnownAnimations ?? EffectCatalog.FirstReleaseCount, 0, EffectCatalog.All.Count);
        bool handPicked = EffectCatalog.All.Take(known).Count(e => s.DisabledAnimations.Contains(e.Id)) * 2 > known;
        IEnumerable<string> added = EffectCatalog.All.Skip(known).Select(e => e.Id);
        return s with
        {
            KnownAnimations = null,
            DisabledAnimations = handPicked ? [.. s.DisabledAnimations.Union(added)] : s.DisabledAnimations,
        };
    }
}
