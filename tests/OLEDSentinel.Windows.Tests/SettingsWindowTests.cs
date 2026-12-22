using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OledSentinel.App;
using OledSentinel.App.Startup;
using OledSentinel.App.Views;
using OledSentinel.Core.Animation;
using OledSentinel.Core.Configuration;
using OledSentinel.Core.Diagnostics;
using OledSentinel.Core.Displays;

namespace OledSentinel.Windows.Tests;

[Collection("UI")]
public class SettingsWindowTests
{
    // Sample hardware so that captures show a realistic arrangement.
    private static readonly DisplayInfo[] Displays =
    [
        new("laptop", "Built-in display", new(0, 0, 1920, 1200), true, true),
        new("oled", "27\" QD-OLED (sample)", new(1920, 0, 3840, 2160), false, false),
    ];

    private static void Click(FrameworkElement button) =>
        button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

    private static (SettingsWindow Window, ProtectionController Controller) Open(Settings settings, Func<Settings, string?> save)
    {
        string folder = Path.Combine(Path.GetTempPath(), "oled-sentinel-tests");
        ProtectionController controller = new(settings, new FileLog(folder), () => 0);
        SettingsWindow window = new(settings, Displays, new StartupShortcut(Path.Combine(folder, "none"), "x.exe"), controller, save, null);
        window.Show();
        window.UpdateLayout();
        return (window, controller);
    }

    private static BitmapSource Picture(FrameworkElement root)
    {
        RenderTargetBitmap bitmap = new((int)(root.ActualWidth * 1.5), (int)(root.ActualHeight * 1.5), 144, 144, PixelFormats.Pbgra32);
        bitmap.Render(root);
        return bitmap;
    }

    [Fact]
    public void First_run_requires_a_display_choice_then_saves_consented_settings()
    {
        Settings? saved = null;
        (SettingsWindow w, ProtectionController c) = WpfHost.Run(() => Open(new Settings(), s =>
        {
            saved = s;
            return null;
        }));
        Assert.True(WpfHost.WaitFor(() => w.IsPreviewRunning));
        Thread.Sleep(2_500); // Let the live preview draw something worth looking at.
        WpfHost.Run(() =>
        {
            WpfHost.Capture("window-first-run", Picture(w.Root));
            Click(w.SaveButton); // Two displays, none preselected.
            Assert.Null(saved);
            Assert.Contains("display", w.Message.Text);

            ((SettingsModel)w.DataContext).Displays[1].Selected = true;
            Click(w.SaveButton);
            Assert.False(w.IsVisible);
            Assert.False(w.IsPreviewRunning);
            c.Dispose();
        });
        Assert.True(saved is { SetupCompleted: true, LaunchAtSignIn: true, AllDisplays: false });
        Assert.Equal("oled", Assert.Single(saved!.Displays).Id);
    }

    [Fact]
    public void Existing_settings_open_with_actual_startup_state_and_save_errors_keep_the_window_open()
    {
        Settings settings = new() { SetupCompleted = true, Displays = [new("oled", "OLED"), new("gone", "Office monitor")], Fps = 60 };
        (SettingsWindow w, ProtectionController c) = WpfHost.Run(() => Open(settings, _ => "Disk is full."));
        WpfHost.Run(() =>
        {
            SettingsModel m = (SettingsModel)w.DataContext;
            Assert.False(m.LaunchAtSignIn); // No shortcut exists in the test folder.
            Assert.True(m.Fps60);
            Assert.Equal(["Built-in display", "27\" QD-OLED (sample)", "Office monitor"], m.Displays.Select(d => d.Name));
            Assert.Equal([false, true, true], m.Displays.Select(d => d.Selected));
            WpfHost.Capture("window-settings", Picture(w.Root));
            Click(w.SaveButton);
            Assert.True(w.IsVisible);
            Assert.Equal("Disk is full.", w.Message.Text);
            w.Close();
            Assert.False(w.IsPreviewRunning);
            c.Dispose();
        });
    }

    [Fact]
    public void Every_animation_is_listed_and_the_cats_link_selects_only_cats()
    {
        Settings? saved = null;
        (SettingsWindow w, ProtectionController c) = WpfHost.Run(() => Open(new Settings { AllDisplays = true }, s =>
        {
            saved = s;
            return null;
        }));
        WpfHost.Run(() =>
        {
            Assert.Equal(EffectCatalog.All, w.Effects.Items.Cast<EffectItem>().Select(i => i.Effect));
            Click(w.CatsLink);
            w.Effects.ScrollIntoView(w.Effects.Items[^1]);
            w.UpdateLayout();
            WpfHost.Capture("window-cats", Picture(w.Root));
            Click(w.SaveButton);
            c.Dispose();
        });
        Assert.Equal(EffectCatalog.All.Where(e => e.IsCat).Select(e => e.Id), saved!.EnabledAnimations());
    }

    [Fact]
    public void Key_that_ends_a_full_screen_preview_does_not_cancel_the_window()
    {
        (SettingsWindow w, ProtectionController c) = WpfHost.Run(() => Open(new Settings(), _ => null));
        bool Swallowed() => WpfHost.Run(() =>
        {
            KeyEventArgs e = new(Keyboard.PrimaryDevice, PresentationSource.FromVisual(w)!, 0, Key.Escape) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
            w.RaiseEvent(e);
            return e.Handled;
        });

        Assert.False(Swallowed());
        WpfHost.Run(() => c.ActivateNow(new Settings { AllDisplays = true }, "comet"));
        Assert.True(WpfHost.Run(() => c.OverlayVisible));
        Assert.False(WpfHost.Run(() => w.IsPreviewRunning)); // Only one animation at a time.
        Assert.True(Swallowed());
        WpfHost.Run(() => c.Pause(null)); // Ends the preview.
        Assert.False(WpfHost.Run(() => c.OverlayVisible));
        Assert.True(Swallowed());
        Thread.Sleep(600);
        Assert.False(Swallowed());
        WpfHost.Run(() =>
        {
            Assert.True(w.IsVisible);
            w.Close();
            c.Dispose();
        });
    }

    [Fact]
    public void About_window_opens()
    {
        WpfHost.Run(() =>
        {
            AboutWindow w = new(Path.GetTempPath());
            w.Show();
            w.UpdateLayout();
            WpfHost.Capture("window-about", Picture(w));
            Assert.Contains(Program.Version, w.VersionText.Text);
            w.Close();
        });
    }

    [Fact]
    public void Schedule_sliders_keep_their_order()
    {
        SettingsModel m = new(new Settings(), Displays) { ActivateMinutes = 25 };
        Assert.Equal((25, 26, 27), (m.ActivateMinutes, m.DimMinutes, m.BlackoutMinutes));
        m.BlackoutMinutes = 1;
        Assert.Equal((1, 2, 3), (m.ActivateMinutes, m.DimMinutes, m.BlackoutMinutes));
        m.DimMinutes = 500;
        Assert.Equal((1, 239, 240), (m.ActivateMinutes, m.DimMinutes, m.BlackoutMinutes));
        m.ActivateMinutes = 500;
        Assert.Empty(SettingsValidator.Validate(m.ToSettings() with { AllDisplays = true }));
    }

    [Fact]
    public void A_single_display_is_preselected_only_on_first_run()
    {
        Assert.True(new SettingsModel(new Settings(), Displays[..1]).Displays[0].Selected);
        Assert.DoesNotContain(new SettingsModel(new Settings(), Displays).Displays, d => d.Selected);
    }

    [Fact]
    public void Unknown_disabled_effects_survive_editing()
    {
        SettingsModel m = new(new Settings { DisabledAnimations = ["prism", "from-the-future"] }, Displays);
        Assert.False(m.Effects.Single(e => e.Effect.Id == "prism").Enabled);
        Assert.Equal(["prism", "from-the-future"], m.ToSettings().DisabledAnimations);
    }
}
