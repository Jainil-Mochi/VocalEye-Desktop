using FluentAssertions;
using VocalEye.Desktop.Core.Settings;
using VocalEye.Desktop.Core.Shell;
using Xunit;

namespace VocalEye.Desktop.UnitTests;

public class HotkeyAndPlacementTests
{
    [Theory]
    [InlineData("Ctrl+Alt+Space", HotkeyModifiers.Control | HotkeyModifiers.Alt, "Space", 0x20u)]
    [InlineData("ctrl+shift+v", HotkeyModifiers.Control | HotkeyModifiers.Shift, "V", 0x56u)]
    [InlineData("Alt+Shift+F5", HotkeyModifiers.Alt | HotkeyModifiers.Shift, "F5", 0x74u)]
    [InlineData("Ctrl+Alt+7", HotkeyModifiers.Control | HotkeyModifiers.Alt, "7", 0x37u)]
    public void Valid_shortcuts_parse_and_map_to_win32_virtual_keys(string text, HotkeyModifiers mods, string key, uint vk)
    {
        HotkeyGesture.TryParse(text, out var g).Should().BeTrue();
        g.Modifiers.Should().Be(mods);
        g.Key.Should().Be(key);
        g.TryGetVirtualKey(out var code).Should().BeTrue();
        code.Should().Be(vk);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Space")]            // no modifier
    [InlineData("Shift+A")]          // would capture normal typing: needs Ctrl or Alt
    [InlineData("Win+A")]
    [InlineData("Ctrl+Alt+Esc")]     // unsupported key
    [InlineData("Ctrl+Banana+A")]
    [InlineData("Ctrl+Alt+F13")]
    public void Unsafe_or_unknown_shortcuts_are_rejected(string text) =>
        HotkeyGesture.TryParse(text, out _).Should().BeFalse();

    [Fact]
    public void Display_text_round_trips_and_win32_flags_match()
    {
        var g = new HotkeyGesture(HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift, "K");
        g.ToString().Should().Be("Ctrl+Alt+Shift+K");
        HotkeyGesture.TryParse(g.ToString(), out var back).Should().BeTrue();
        back.Should().Be(g);

        ((int)HotkeyModifiers.Alt).Should().Be(1);
        ((int)HotkeyModifiers.Control).Should().Be(2);
        ((int)HotkeyModifiers.Shift).Should().Be(4);
        ((int)HotkeyModifiers.Windows).Should().Be(8);
    }

    [Fact]
    public void Every_offered_choice_combines_into_a_valid_shortcut()
    {
        foreach (var mod in HotkeyGesture.ModifierChoices)
            foreach (var key in HotkeyGesture.KeyChoices)
                HotkeyGesture.TryParse($"{mod}+{key}", out _).Should().BeTrue($"{mod}+{key}");
    }

    [Fact]
    public void Defaults_come_from_settings_and_fall_back_when_the_text_is_corrupt()
    {
        ShellPreferences.From(new AppSettings()).Hotkey.ToString().Should().Be("Ctrl+Alt+Space");
        ShellPreferences.From(new AppSettings { Hotkey = "garbage" }).Hotkey.Should().Be(HotkeyGesture.Default);
        ShellPreferences.From(new AppSettings()).Theme.Should().Be(ThemeMode.Dark);
    }

    // ---- window placement ----

    private static WindowPlacementSettings Saved(double l, double t, double w = 1000, double h = 700, bool max = false) =>
        new() { Left = l, Top = t, Width = w, Height = h, IsMaximized = max };

    private static WindowPlacementSettings? Fit(WindowPlacementSettings? s) =>
        WindowPlacementCalculator.Fit(s, 0, 0, 1920, 1080, 900, 600);

    [Fact]
    public void A_position_that_is_still_on_screen_is_kept()
    {
        var fit = Fit(Saved(100, 80, max: true))!;
        (fit.Left, fit.Top, fit.Width, fit.Height, fit.IsMaximized).Should().Be((100, 80, 1000, 700, true));
    }

    [Theory]
    [InlineData(3000, 100)]     // the monitor it was on was unplugged
    [InlineData(-3000, 100)]
    [InlineData(100, 5000)]
    [InlineData(100, -500)]     // title bar above the screen: can't be dragged back
    public void A_position_that_is_off_every_screen_falls_back_to_the_default(double left, double top) =>
        Fit(Saved(left, top)).Should().BeNull();

    [Fact]
    public void Missing_tiny_or_garbage_placements_fall_back_to_the_default()
    {
        Fit(null).Should().BeNull();
        Fit(Saved(0, 0, w: 300, h: 200)).Should().BeNull();                 // smaller than the minimum size
        Fit(Saved(double.NaN, 0)).Should().BeNull();
        Fit(Saved(0, 0, w: double.PositiveInfinity)).Should().BeNull();
    }

    [Fact]
    public void A_window_bigger_than_the_screen_is_shrunk_to_fit()
    {
        var fit = Fit(Saved(0, 0, w: 4000, h: 3000))!;
        fit.Width.Should().Be(1920);
        fit.Height.Should().Be(1080);
    }

    [Fact]
    public void Multi_monitor_layouts_with_negative_coordinates_work()
    {
        var fit = WindowPlacementCalculator.Fit(Saved(-1500, 100), -1920, 0, 3840, 1080, 900, 600);
        fit.Should().NotBeNull();
        fit!.Left.Should().Be(-1500);
    }
}
