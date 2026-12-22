using OledSentinel.Core.Animation;
using OledSentinel.Core.Configuration;

namespace OledSentinel.Core.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "oled-sentinel-tests", Guid.NewGuid().ToString("N"));

    private static Settings Valid => new() { SetupCompleted = true, Displays = [new("id-1", "Monitor")] };

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    private LoadResult LoadText(string json)
    {
        Directory.CreateDirectory(_folder);
        SettingsStore store = new(_folder);
        File.WriteAllText(store.FilePath, json);
        return store.Load();
    }

    [Fact]
    public void Defaults_match_the_documented_schedule()
    {
        Settings s = new();
        Assert.Equal((3, 10, 20), (s.ActivateMinutes, s.DimMinutes, s.BlackoutMinutes));
        Assert.Equal((30, 120, true, true), (s.Fps, s.ShuffleSeconds, s.Shuffle, s.LaunchAtSignIn));
        Assert.Equal(30, s.EnabledAnimations().Count);
        Assert.False(s.ToPolicy().Enabled); // Nothing runs before setup consent.
        Assert.True((s with { SetupCompleted = true }).ToPolicy().Enabled);
    }

    [Fact]
    public void Missing_file_is_a_first_run()
    {
        Assert.Equal(LoadStatus.FirstRun, new SettingsStore(_folder).Load().Status);
        Assert.False(Directory.Exists(_folder)); // Loading has no side effects.
    }

    [Fact]
    public void Round_trip_preserves_every_value()
    {
        Settings s = Valid with
        {
            Enabled = false, ActivateMinutes = 1, DimMinutes = 2, BlackoutMinutes = 5, Shuffle = false, ShuffleSeconds = 300, Fps = 60,
            BrightnessPercent = 55, LaunchAtSignIn = false, AllDisplays = true, DisabledAnimations = ["prism", "life"],
        };
        SettingsStore store = new(_folder);
        store.Save(s);
        store.Save(s); // Replacing an existing file works too.
        LoadResult r = store.Load();
        Assert.Equal(LoadStatus.Loaded, r.Status);
        Assert.Equal(s.Displays, r.Settings.Displays);
        Assert.Equal(s.DisabledAnimations, r.Settings.DisabledAnimations);
        Assert.Equal(s, r.Settings with { Displays = s.Displays, DisabledAnimations = s.DisabledAnimations });
        Assert.Equal([store.FilePath], Directory.GetFiles(_folder)); // No temporary file left behind.
    }

    [Fact]
    public void Missing_fields_take_defaults()
    {
        LoadResult r = LoadText("""{ "setupCompleted": true, "displays": [ { "id": "x", "name": "X" } ] }""");
        Assert.Equal(LoadStatus.Loaded, r.Status);
        Assert.Equal((3, 10, 20), (r.Settings.ActivateMinutes, r.Settings.DimMinutes, r.Settings.BlackoutMinutes));
        Assert.True(r.Settings.SetupCompleted);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ not json")]
    [InlineData("null")]
    [InlineData("""{ "fps": "fast" }""")]
    public void Damaged_file_is_backed_up_and_setup_is_required_again(string text)
    {
        LoadResult r = LoadText(text);
        Assert.Equal(LoadStatus.Reset, r.Status);
        Assert.False(r.Settings.SetupCompleted);
        Assert.NotNull(r.Message);
        Assert.Equal(text, File.ReadAllText(Assert.Single(Directory.GetFiles(_folder, "settings.backup-*.json"))));
    }

    [Fact]
    public void Backups_are_bounded()
    {
        for (int i = 0; i < 6; i++)
        {
            LoadText("broken " + i);
            Thread.Sleep(3); // Backup names have millisecond resolution.
        }

        Assert.Equal(SettingsStore.MaxBackups, Directory.GetFiles(_folder, "settings.backup-*.json").Length);
    }

    [Fact]
    public void Newer_schema_is_not_interpreted()
    {
        LoadResult r = LoadText("""{ "schemaVersion": 99, "setupCompleted": true, "allDisplays": true }""");
        Assert.Equal(LoadStatus.Reset, r.Status);
        Assert.False(r.Settings.SetupCompleted);
        Assert.Single(Directory.GetFiles(_folder, "settings.backup-*.json"));
    }

    [Fact]
    public void Out_of_range_values_are_repaired()
    {
        LoadResult r = LoadText("""
            { "setupCompleted": true, "allDisplays": true, "fps": 240, "brightnessPercent": 900, "shuffleSeconds": -4,
              "activateMinutes": 30, "dimMinutes": 5, "blackoutMinutes": 2, "displays": null, "disabledAnimations": null }
            """);
        Assert.Equal(LoadStatus.Repaired, r.Status);
        Assert.Empty(SettingsValidator.Validate(r.Settings));
        Assert.Equal((30, 100, 30), (r.Settings.Fps, r.Settings.BrightnessPercent, r.Settings.ShuffleSeconds));
        Assert.Equal((3, 10, 20), (r.Settings.ActivateMinutes, r.Settings.DimMinutes, r.Settings.BlackoutMinutes));
    }

    [Fact]
    public void A_file_without_a_display_choice_needs_setup_instead_of_a_guess()
    {
        LoadResult r = LoadText("""{ "setupCompleted": true }""");
        Assert.False(r.Settings.SetupCompleted);
    }

    [Fact]
    public void Save_reports_an_unusable_destination()
    {
        Directory.CreateDirectory(_folder);
        string blocked = Path.Combine(_folder, "file");
        File.WriteAllText(blocked, "");
        Assert.ThrowsAny<IOException>(() => new SettingsStore(blocked).Save(Valid));
    }

    [Theory]
    [InlineData(0, 10, 20, false)]
    [InlineData(3, 3, 20, false)]
    [InlineData(3, 10, 10, false)]
    [InlineData(10, 5, 20, false)]
    [InlineData(3, 10, 241, false)]
    [InlineData(1, 2, 3, true)]
    [InlineData(238, 239, 240, true)]
    public void Threshold_bounds_and_order_are_enforced(int activate, int dim, int black, bool ok) =>
        Assert.Equal(ok, SettingsValidator.Validate(Valid with { ActivateMinutes = activate, DimMinutes = dim, BlackoutMinutes = black }).Count == 0);

    [Fact]
    public void Other_invalid_choices_are_rejected()
    {
        Assert.Empty(SettingsValidator.Validate(Valid));
        Assert.Single(SettingsValidator.Validate(Valid with { Fps = 24 }));
        Assert.Single(SettingsValidator.Validate(Valid with { BrightnessPercent = 5 }));
        Assert.Single(SettingsValidator.Validate(Valid with { ShuffleSeconds = 5 }));
        Assert.Single(SettingsValidator.Validate(Valid with { Displays = [] }));
        Assert.Empty(SettingsValidator.Validate(Valid with { Displays = [], AllDisplays = true }));
    }

    private Settings LoadFrom10(params IEnumerable<string> disabled) => LoadText(
        $$"""{ "schemaVersion": 1, "setupCompleted": true, "allDisplays": true, "disabledAnimations": [{{string.Join(',', disabled.Select(d => $"\"{d}\""))}}] }""").Settings;

    [Fact]
    public void Updating_from_1_0_adds_the_cats_and_keeps_earlier_choices()
    {
        Assert.Equal(30, LoadFrom10().EnabledAnimations().Count);

        Settings s = LoadFrom10("prism", "life");
        Assert.Equal(["prism", "life"], s.DisabledAnimations);
        Assert.Equal(28, s.EnabledAnimations().Count);
        Assert.True(s.SetupCompleted);
    }

    [Fact]
    public void Updating_from_1_0_adds_nothing_to_a_hand_picked_list_or_to_plain_black()
    {
        string[] old = [.. EffectCatalog.All.Take(EffectCatalog.FirstReleaseCount).Select(e => e.Id)];
        Assert.Equal(["bioluminescence", "fireflies", "synapse"], LoadFrom10(old.Skip(3)).EnabledAnimations());
        Assert.False(LoadFrom10(old).ToPolicy().HasAnimations);
    }

    [Fact]
    public void A_choice_made_after_the_update_is_final()
    {
        // Only cats: most older effects are off, yet the cats must not be switched off on the next start.
        Settings s = Valid with { DisabledAnimations = [.. EffectCatalog.All.Where(e => !e.IsCat).Select(e => e.Id)] };
        SettingsStore store = new(_folder);
        store.Save(s);
        LoadResult r = store.Load();
        Assert.Equal(LoadStatus.Loaded, r.Status);
        Assert.Equal(10, r.Settings.EnabledAnimations().Count);
        Assert.All(r.Settings.EnabledAnimations(), id => Assert.StartsWith("cat-", id));
    }

    [Fact]
    public void Disabling_every_animation_is_allowed_and_means_black_only()
    {
        Settings s = Valid with { DisabledAnimations = [.. EffectCatalog.All.Select(e => e.Id)] };
        Assert.Empty(SettingsValidator.Validate(s));
        Assert.False(s.ToPolicy().HasAnimations);
    }
}
