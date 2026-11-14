using FluentAssertions;
using Moq;
using VocalEye.Desktop.App.ViewModels;
using VocalEye.Desktop.Core.Interfaces;
using VocalEye.Desktop.Core.Settings;
using VocalEye.Desktop.Core.Shell;
using Xunit;

namespace VocalEye.Desktop.UnitTests;

public class PreferencesViewModelTests
{
    private readonly Mock<ISettingsStore> _store = new();
    private readonly Mock<IThemeService> _theme = new();
    private readonly Mock<IShellPreferencesApplier> _shell = new();
    private readonly AppSettings _settings = new();

    public PreferencesViewModelTests()
    {
        _store.Setup(s => s.LoadAsync(It.IsAny<CancellationToken>())).ReturnsAsync(_settings);
        _store.Setup(s => s.SaveAsync(It.IsAny<AppSettings>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    }

    private PreferencesViewModel Vm() => new(_store.Object, _theme.Object, _shell.Object);

    [Fact]
    public async Task Load_shows_the_saved_choices_without_applying_or_saving_anything()
    {
        _settings.Theme = ThemeMode.Light;
        _settings.CloseToTray = false;
        _settings.Hotkey = "Ctrl+Shift+K";
        var vm = Vm();

        await vm.LoadAsync();

        vm.SelectedTheme.Mode.Should().Be(ThemeMode.Light);
        vm.CloseToTray.Should().BeFalse();
        vm.HotkeyModifiers.Should().Be("Ctrl+Shift");
        vm.HotkeyKey.Should().Be("K");
        _theme.Verify(t => t.Apply(It.IsAny<ThemeMode>()), Times.Never);
        _shell.Verify(s => s.Apply(It.IsAny<ShellPreferences>()), Times.Never);
        _store.Verify(s => s.SaveAsync(It.IsAny<AppSettings>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Changing_the_theme_applies_it_at_once_and_saves_it()
    {
        var vm = Vm();
        await vm.LoadAsync();

        vm.SelectedTheme = vm.ThemeOptions.First(o => o.Mode == ThemeMode.Light);
        await WaitUntil(() => _settings.Theme == ThemeMode.Light);

        _theme.Verify(t => t.Apply(ThemeMode.Light), Times.AtLeastOnce);
        _store.Verify(s => s.SaveAsync(It.Is<AppSettings>(a => a.Theme == ThemeMode.Light), It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    [Fact]
    public async Task Apply_sends_the_full_set_of_choices_to_the_shell_and_saves_the_shortcut_text()
    {
        var vm = Vm();
        await vm.LoadAsync();
        vm.CloseToTray = true; vm.NotificationsEnabled = false; vm.HotkeyEnabled = true;
        vm.HotkeyModifiers = "Alt+Shift"; vm.HotkeyKey = "F9";
        await WaitUntil(() => _settings.Hotkey == "Alt+Shift+F9");

        await vm.ApplyAndSaveAsync();

        _shell.Verify(s => s.Apply(It.Is<ShellPreferences>(p =>
            p.NotificationsEnabled == false && p.HotkeyEnabled && p.Hotkey.ToString() == "Alt+Shift+F9")), Times.AtLeastOnce);
        _settings.NotificationsEnabled.Should().BeFalse();
    }

    [Fact]
    public async Task A_shortcut_that_another_app_owns_shows_the_reason()
    {
        _shell.Setup(s => s.Apply(It.IsAny<ShellPreferences>())).Returns("Ctrl+Alt+Space is already used by another app. Pick a different shortcut.");
        var vm = Vm();
        await vm.LoadAsync();

        await vm.ApplyAndSaveAsync();

        vm.HotkeyStatus.Should().Contain("already used");
    }

    [Fact]
    public async Task Turning_the_shortcut_off_says_so()
    {
        var vm = Vm();
        await vm.LoadAsync();
        vm.HotkeyEnabled = false;
        await vm.ApplyAndSaveAsync();
        vm.HotkeyStatus.Should().Contain("off");
    }

    [Fact]
    public async Task Saving_preferences_keeps_the_other_settings_intact()
    {
        _settings.OutputDirectory = @"D:\Out";
        _settings.Window = new WindowPlacementSettings { Left = 5, Top = 6, Width = 1000, Height = 700 };
        var vm = Vm();
        await vm.LoadAsync();

        vm.CloseToTray = false;
        await WaitUntil(() => !_settings.CloseToTray);

        _settings.OutputDirectory.Should().Be(@"D:\Out");
        _settings.Window!.Left.Should().Be(5);
    }

    private static async Task WaitUntil(Func<bool> condition, int timeoutMs = 3000)
    {
        var start = Environment.TickCount64;
        while (!condition())
        {
            if (Environment.TickCount64 - start > timeoutMs) throw new TimeoutException("Condition not met.");
            await Task.Delay(10);
        }
    }
}
