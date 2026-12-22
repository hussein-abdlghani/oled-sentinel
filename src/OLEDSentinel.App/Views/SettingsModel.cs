using System.ComponentModel;
using System.Runtime.CompilerServices;
using OledSentinel.Core.Animation;
using OledSentinel.Core.Configuration;
using OledSentinel.Core.Displays;

namespace OledSentinel.App.Views;

internal abstract class Observable : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (!EqualityComparer<T>.Default.Equals(field, value))
        {
            field = value;
            Raise(name);
        }
    }

    protected void Raise(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

internal sealed class DisplayItem(string id, string name, string detail, bool selected) : Observable
{
    private bool _selected = selected;

    public string Id => id;

    public string Name => name;

    public string Detail => detail;

    public bool Selected { get => _selected; set => Set(ref _selected, value); }
}

internal sealed class EffectItem(EffectDescriptor effect, bool enabled) : Observable
{
    private bool _enabled = enabled;

    public EffectDescriptor Effect => effect;

    public string Name => effect.Name;

    public bool Enabled { get => _enabled; set => Set(ref _enabled, value); }
}

/// <summary>Editable copy of <see cref="Settings"/>. Nothing is applied until it is converted back and saved.</summary>
internal sealed class SettingsModel : Observable
{
    private readonly Settings _original;
    private int _activate;
    private int _dim;
    private int _blackout;
    private int _shuffleSeconds;
    private int _brightness;
    private int _fps;
    private bool _allDisplays;

    public SettingsModel(Settings settings, IReadOnlyList<DisplayInfo> connected)
    {
        _original = settings;
        (_activate, _dim, _blackout) = (settings.ActivateMinutes, settings.DimMinutes, settings.BlackoutMinutes);
        (_shuffleSeconds, _brightness, _fps) = (settings.ShuffleSeconds, settings.BrightnessPercent, settings.Fps);
        _allDisplays = settings.AllDisplays;
        Enabled = settings.Enabled;
        Shuffle = settings.Shuffle;
        LaunchAtSignIn = settings.LaunchAtSignIn;

        // With a single display there is nothing to choose; with several, the user decides.
        bool preselect = !settings.SetupCompleted && settings.Displays.Count == 0 && connected.Count == 1;
        Displays =
        [
            .. connected.Select(d => new DisplayItem(d.Id, d.Name, Describe(d),
                preselect || settings.Displays.Any(c => string.Equals(c.Id, d.Id, StringComparison.OrdinalIgnoreCase)))),
            .. DisplaySelector.Resolve(settings, connected).Missing.Select(c => new DisplayItem(c.Id, c.Name, "Not connected", true)),
        ];
        Effects = [.. EffectCatalog.All.Select(e => new EffectItem(e, !settings.DisabledAnimations.Contains(e.Id)))];
    }

    public IReadOnlyList<DisplayItem> Displays { get; }

    public IReadOnlyList<EffectItem> Effects { get; }

    public bool Enabled { get; set; }

    public bool Shuffle { get; set; }

    public bool LaunchAtSignIn { get; set; }

    public bool AllDisplays
    {
        get => _allDisplays;
        set
        {
            Set(ref _allDisplays, value);
            Raise(nameof(ChooseDisplays));
        }
    }

    public bool ChooseDisplays => !AllDisplays;

    // Moving one stage pushes its neighbours so the order activate < dim < black always holds.
    public int ActivateMinutes
    {
        get => _activate;
        set
        {
            Set(ref _activate, Math.Min(value, Settings.MaxMinutes - 2));
            if (_dim <= _activate)
            {
                DimMinutes = _activate + 1;
            }
        }
    }

    public int DimMinutes
    {
        get => _dim;
        set
        {
            Set(ref _dim, Math.Clamp(value, Settings.MinMinutes + 1, Settings.MaxMinutes - 1));
            if (_blackout <= _dim)
            {
                BlackoutMinutes = _dim + 1;
            }

            if (_activate >= _dim)
            {
                ActivateMinutes = _dim - 1;
            }
        }
    }

    public int BlackoutMinutes
    {
        get => _blackout;
        set
        {
            Set(ref _blackout, Math.Clamp(value, Settings.MinMinutes + 2, Settings.MaxMinutes));
            if (_dim >= _blackout)
            {
                DimMinutes = _blackout - 1;
            }
        }
    }

    public int ShuffleSeconds
    {
        get => _shuffleSeconds;
        set
        {
            Set(ref _shuffleSeconds, value);
            Raise(nameof(ShuffleText));
        }
    }

    public string ShuffleText => _shuffleSeconds < 60 ? $"{_shuffleSeconds} s" : $"{_shuffleSeconds / 60.0:0.#} min";

    public int BrightnessPercent { get => _brightness; set => Set(ref _brightness, value); }

    public bool Fps15 { get => _fps == 15; set => ChooseFps(value, 15); }

    public bool Fps30 { get => _fps == 30; set => ChooseFps(value, 30); }

    public bool Fps60 { get => _fps == 60; set => ChooseFps(value, 60); }

    public Settings ToSettings() => _original with
    {
        Enabled = Enabled,
        ActivateMinutes = ActivateMinutes,
        DimMinutes = DimMinutes,
        BlackoutMinutes = BlackoutMinutes,
        Shuffle = Shuffle,
        ShuffleSeconds = ShuffleSeconds,
        BrightnessPercent = BrightnessPercent,
        Fps = _fps,
        LaunchAtSignIn = LaunchAtSignIn,
        AllDisplays = AllDisplays,
        Displays = [.. Displays.Where(d => d.Selected).Select(d => new DisplayChoice(d.Id, d.Name))],
        // Keep identifiers this version does not know, e.g. after going back from a newer release.
        DisabledAnimations =
        [
            .. Effects.Where(e => !e.Enabled).Select(e => e.Effect.Id),
            .. _original.DisabledAnimations.Where(id => EffectCatalog.Find(id) is null),
        ],
    };

    private static string Describe(DisplayInfo d) =>
        $"{d.Bounds.Width} × {d.Bounds.Height}  ·  {(d.IsInternal ? "built-in" : "external")}{(d.IsPrimary ? "  ·  primary" : "")}";

    private void ChooseFps(bool chosen, int fps)
    {
        if (chosen)
        {
            _fps = fps;
            Raise(nameof(Fps15));
            Raise(nameof(Fps30));
            Raise(nameof(Fps60));
        }
    }
}
