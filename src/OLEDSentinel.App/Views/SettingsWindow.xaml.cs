using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using OledSentinel.App.Interop;
using OledSentinel.App.Rendering;
using OledSentinel.App.Startup;
using OledSentinel.Core.Animation;
using OledSentinel.Core.Configuration;
using OledSentinel.Core.Displays;

namespace OledSentinel.App.Views;

/// <summary>First-run setup and settings. Edits a copy that is applied only when saved.</summary>
internal partial class SettingsWindow : Window
{
    private readonly SettingsModel _model;
    private readonly ProtectionController _controller;
    private readonly Func<Settings, string?> _save;
    private readonly bool _firstRun;
    private readonly Scene _scene = new();
    private Effect? _effect;
    private FrameClock? _clock;
    private bool _overlayWasVisible;
    private long _overlayEndedAt = long.MinValue / 2;

    public SettingsWindow(
        Settings settings, IReadOnlyList<DisplayInfo> displays, StartupShortcut startup,
        ProtectionController controller, Func<Settings, string?> save, string? notice)
    {
        _controller = controller;
        _save = save;
        _firstRun = !settings.SetupCompleted;
        // Show what is actually registered, not what was once requested.
        _model = new SettingsModel(_firstRun ? settings : settings with { LaunchAtSignIn = startup.Exists }, displays);
        InitializeComponent();
        DataContext = _model;

        if (_firstRun)
        {
            Title = "Welcome to OLED Sentinel";
            Headline.Text = "Welcome to OLED Sentinel";
            SaveButton.Content = "_Save and start";
            CancelButton.Content = "Not _now";
        }
        else if (settings.LaunchAtSignIn && StartupShortcut.IsBlockedByWindows())
        {
            StartupHint.Text = "Windows currently blocks this entry. Allow “OLED Sentinel” under Settings › Apps › Startup.";
        }

        Message.Text = notice ?? "";
        foreach (EffectItem item in _model.Effects)
        {
            item.PropertyChanged += (_, _) => UpdateCount();
        }

        UpdateCount();
        UpdateStatus();
        Effects.SelectedIndex = 0;
        controller.Changed += UpdateStatus;
        Preview.SizeChanged += (_, _) => _effect?.Resize(Preview.Area);
        IsVisibleChanged += (_, _) => UpdateClock();
        StateChanged += (_, _) => UpdateClock();
        Closed += (_, _) => Release();
    }

    /// <summary>True while the preview pane is being animated.</summary>
    public bool IsPreviewRunning => _clock is not null;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        DarkTitleBar.Apply(this);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        // The overlay never takes focus, so the key that ends a preview arrives here. It must not also
        // press Cancel or Save. The poll may already have hidden the overlay, hence the short tail.
        if (_controller.OverlayVisible || Environment.TickCount64 - _overlayEndedAt < 500)
        {
            e.Handled = true;
        }

        base.OnPreviewKeyDown(e);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        // Keep the preview at 16:9 of the right-hand column without a converter.
        double width = (Math.Max(availableSize.Width is double.PositiveInfinity ? Width : availableSize.Width, MinWidth) - 90) * 1.15 / 2.15;
        Preview.Height = Math.Round(Math.Min(width * 9 / 16, 330));
        return base.MeasureOverride(availableSize);
    }

    private void UpdateStatus()
    {
        if (_overlayWasVisible && !_controller.OverlayVisible)
        {
            _overlayEndedAt = Environment.TickCount64;
        }

        _overlayWasVisible = _controller.OverlayVisible;
        Subtitle.Text = _firstRun
            ? "Choose the screen to protect. Everything else can stay as it is."
            : $"{_controller.Status}  ·  version {Program.Version}";
        UpdateClock();
    }

    private void UpdateCount()
    {
        int count = _model.Effects.Count(e => e.Enabled);
        EffectCount.Text = count == 0 ? "None selected: the screen stays black" : $"{count} of {_model.Effects.Count} animations";
    }

    private void UpdateClock()
    {
        // Animate only while someone can see it, and never at the same time as the overlay.
        bool run = IsVisible && WindowState != WindowState.Minimized && !_controller.OverlayVisible;
        if (run && _clock is null)
        {
            _clock = new FrameClock(Dispatcher, 30, OnFrame);
        }
        else if (!run && _clock is not null)
        {
            _clock.Dispose();
            _clock = null;
        }
    }

    private void OnFrame(double elapsed)
    {
        if (_effect is null)
        {
            return;
        }

        _effect.Advance(elapsed);
        _scene.Clear();
        _scene.Level = _model.BrightnessPercent / 100f;
        _effect.Draw(_scene);
        Preview.Present(_scene);
    }

    private void OnEffectSelected(object sender, RoutedEventArgs e)
    {
        if (Effects.SelectedItem is not EffectItem item)
        {
            return;
        }

        _effect?.Dispose();
        _effect = item.Effect.Create();
        _effect.Initialize(Environment.TickCount, Preview.Area);
        EffectName.Text = item.Name;
        EffectDescription.Text = item.Effect.Description;
    }

    private void OnFullScreen(object sender, RoutedEventArgs e)
    {
        Settings draft = _model.ToSettings();
        if (!draft.AllDisplays && draft.Displays.Count == 0)
        {
            Message.Text = "Choose a display first, then try the preview.";
            return;
        }

        Message.Text = _controller.ActivateNow(draft, (Effects.SelectedItem as EffectItem)?.Effect.Id) ?? "";
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        Settings updated = _model.ToSettings() with { SetupCompleted = true };
        IReadOnlyList<string> errors = SettingsValidator.Validate(updated);
        string? problem = errors.Count > 0 ? string.Join(" ", errors) : _save(updated);
        if (problem is null)
        {
            Close();
        }
        else
        {
            Message.Text = problem;
        }
    }

    private void OnCancel(object sender, RoutedEventArgs e) => Close();

    private void OnEnableAll(object sender, RoutedEventArgs e) => SetAll(_ => true);

    private void OnEnableCats(object sender, RoutedEventArgs e) => SetAll(effect => effect.IsCat);

    private void OnDisableAll(object sender, RoutedEventArgs e) => SetAll(_ => false);

    private void SetAll(Func<EffectDescriptor, bool> enabled)
    {
        foreach (EffectItem item in _model.Effects)
        {
            item.Enabled = enabled(item.Effect);
        }
    }

    private void Release()
    {
        _controller.Changed -= UpdateStatus;
        _clock?.Dispose();
        _clock = null;
        _effect?.Dispose();
        _effect = null;
    }
}

internal static class DarkTitleBar
{
    public static void Apply(Window window)
    {
        nint handle = new WindowInteropHelper(window).Handle;
        int dark = 1;
        int caption = 0x00100B0B; // COLORREF (BGR) of the window background.
        _ = NativeMethods.DwmSetWindowAttribute(handle, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
        _ = NativeMethods.DwmSetWindowAttribute(handle, NativeMethods.DWMWA_CAPTION_COLOR, ref caption, sizeof(int));
    }
}
