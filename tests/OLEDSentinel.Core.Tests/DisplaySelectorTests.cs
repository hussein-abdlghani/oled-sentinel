using OledSentinel.Core.Configuration;
using OledSentinel.Core.Displays;

namespace OledSentinel.Core.Tests;

public class DisplaySelectorTests
{
    private static readonly DisplayInfo Laptop = new("internal", "Built-in display", new(0, 0, 1920, 1200), true, true);
    private static readonly DisplayInfo Oled = new(@"\\?\DISPLAY#OLED#1", "QD-OLED", new(-3840, -300, 3840, 2160), false, false);
    private static readonly DisplayInfo Twin = Oled with { Id = @"\\?\DISPLAY#OLED#2", Bounds = new(1920, 0, 3840, 2160) };

    private static Settings Choose(params DisplayInfo[] displays) =>
        new() { Displays = [.. displays.Select(d => new DisplayChoice(d.Id, d.Name))] };

    [Fact]
    public void Only_the_chosen_display_is_covered()
    {
        DisplayResolution r = DisplaySelector.Resolve(Choose(Oled), [Laptop, Oled]);
        Assert.Equal([Oled], r.Targets);
        Assert.Empty(r.Missing);
        Assert.Equal((-3840, -300, 0, 1860), (Oled.Bounds.Left, Oled.Bounds.Top, Oled.Bounds.Right, Oled.Bounds.Bottom));
    }

    [Fact]
    public void A_disconnected_choice_is_never_replaced_even_by_an_identical_model()
    {
        DisplayResolution r = DisplaySelector.Resolve(Choose(Oled), [Laptop, Twin]);
        Assert.Empty(r.Targets);
        Assert.Equal("QD-OLED", Assert.Single(r.Missing).Name);
    }

    [Fact]
    public void Remaining_choices_stay_protected_when_one_disappears()
    {
        DisplayResolution r = DisplaySelector.Resolve(Choose(Laptop, Oled), [Laptop]);
        Assert.Equal([Laptop], r.Targets);
        Assert.Single(r.Missing);
    }

    [Fact]
    public void Identifiers_ignore_case_and_all_displays_includes_new_ones()
    {
        Assert.Single(DisplaySelector.Resolve(Choose(Oled with { Id = Oled.Id.ToUpperInvariant() }), [Oled]).Targets);
        Assert.Equal(3, DisplaySelector.Resolve(new Settings { AllDisplays = true }, [Laptop, Oled, Twin]).Targets.Count);
        Assert.Empty(DisplaySelector.Resolve(new Settings { AllDisplays = true }, []).Targets);
    }

    [Theory]
    [InlineData(96, 3840, 2160)]
    [InlineData(144, 2560, 1440)]
    [InlineData(192, 1920, 1080)]
    [InlineData(0, 3840, 2160)]
    [InlineData(double.NaN, 3840, 2160)]
    public void Physical_pixels_convert_to_device_independent_units(double dpi, double width, double height) =>
        Assert.Equal((width, height), Oled.Bounds.SizeInDips(dpi));
}
