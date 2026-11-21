using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Moq;
using VocalEye.Desktop.App.Services;
using VocalEye.Desktop.App.ViewModels;
using VocalEye.Desktop.Core.DTOs;
using VocalEye.Desktop.Core.Interfaces;
using VocalEye.Desktop.Core.Settings;

namespace VocalEye.Desktop.UnitTests;

public class DesignSystemTests
{
    private static string? AppDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "VocalEye.Desktop.App");
            if (Directory.Exists(Path.Combine(candidate, "Themes"))) return candidate;
            dir = dir.Parent;
        }
        return null;
    }

    private static IEnumerable<string> XamlFiles(string app) =>
        new[] { "Views", "Themes", "Controls" }
            .Select(d => Path.Combine(app, d)).Where(Directory.Exists)
            .SelectMany(d => Directory.GetFiles(d, "*.xaml"));

    [Fact]
    public void Every_token_the_views_use_is_defined_in_Tokens_xaml()
    {
        var app = AppDir();
        if (app is null) return;

        var tokens = Regex.Matches(File.ReadAllText(Path.Combine(app, "Themes", "Tokens.xaml")), "x:Key=\"([^\"]+)\"")
            .Select(m => m.Groups[1].Value).ToHashSet();
        var used = XamlFiles(app)
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"\{(?:Static|Dynamic)Resource ((?:Glyph|Font|Corner|Space|Dur|Ease)[A-Za-z0-9]*)\}"))
            .Select(m => m.Groups[1].Value).ToHashSet();

        used.Except(tokens).Should().BeEmpty();
    }

    [Fact]
    public void Every_resource_key_the_xaml_uses_is_defined_somewhere_in_the_app()
    {
        var app = AppDir();
        if (app is null) return;

        var files = XamlFiles(app).ToList();
        var defined = files.SelectMany(f => Regex.Matches(File.ReadAllText(f), "x:Key=\"([^\"]+)\"").Select(m => m.Groups[1].Value)).ToHashSet();
        var used = files.SelectMany(f => Regex.Matches(File.ReadAllText(f), @"\{(?:Static|Dynamic)Resource ([A-Za-z0-9_.]+)\}").Select(m => m.Groups[1].Value)).ToHashSet();

        used.Except(defined).Should().BeEmpty();
    }

    // ---- settings ----

    [Fact]
    public void New_settings_default_to_expressive_motion_and_an_open_sidebar_and_save_motion_as_text()
    {
        var settings = new AppSettings();
        settings.Motion.Should().Be(MotionMode.Expressive);
        settings.SidebarCollapsed.Should().BeFalse();

        var json = JsonSerializer.Serialize(new AppSettings { Motion = MotionMode.Subtle }, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        json.Should().Contain("\"motion\":\"Subtle\"");
        JsonSerializer.Deserialize<AppSettings>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!.Motion.Should().Be(MotionMode.Subtle);
    }

    [Fact]
    public void Switching_motion_off_disables_animations_and_notifies_listeners()
    {
        var before = MotionSettings.Mode;
        try
        {
            var raised = 0;
            EventHandler handler = (_, _) => raised++;
            MotionSettings.Changed += handler;

            MotionSettings.Mode = MotionMode.Off;
            MotionSettings.AnimationsEnabled.Should().BeFalse();
            MotionSettings.Scale.Should().Be(0);

            MotionSettings.Mode = MotionMode.Off; // no change, no event
            MotionSettings.Changed -= handler;
            raised.Should().Be(before == MotionMode.Off ? 0 : 1);
        }
        finally { MotionSettings.Mode = before; }
    }

    // ---- preferences: animations ----

    [Fact]
    public async Task Choosing_the_animation_level_applies_it_at_once_and_saves_it()
    {
        var before = MotionSettings.Mode;
        try
        {
            var settings = new AppSettings();
            var store = new Mock<ISettingsStore>();
            store.Setup(s => s.LoadAsync(It.IsAny<CancellationToken>())).ReturnsAsync(settings);
            store.Setup(s => s.SaveAsync(It.IsAny<AppSettings>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            var vm = new PreferencesViewModel(store.Object, Mock.Of<IThemeService>(), Mock.Of<IShellPreferencesApplier>());
            await vm.LoadAsync();

            vm.SelectedMotion = vm.MotionOptions.First(o => o.Mode == MotionMode.Subtle);
            await WaitUntil(() => settings.Motion == MotionMode.Subtle);

            MotionSettings.Mode.Should().Be(MotionMode.Subtle);
        }
        finally { MotionSettings.Mode = before; }
    }

    [Fact]
    public async Task The_design_lab_command_opens_the_lab()
    {
        var store = new Mock<ISettingsStore>();
        store.Setup(s => s.LoadAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new AppSettings());
        var lab = new Mock<IDesignLabLauncher>();
        var vm = new PreferencesViewModel(store.Object, Mock.Of<IThemeService>(), Mock.Of<IShellPreferencesApplier>(), lab.Object);
        await vm.LoadAsync();

        vm.OpenDesignLabCommand.Execute(null);

        lab.Verify(l => l.Show(), Times.Once);
    }

    // ---- sidebar rail ----

    private static (ChatViewModel Vm, Mock<ISettingsStore> Store, AppSettings Settings) ChatVm(bool collapsed = false)
    {
        var settings = new AppSettings { SidebarCollapsed = collapsed };
        var store = new Mock<ISettingsStore>();
        store.Setup(s => s.LoadAsync(It.IsAny<CancellationToken>())).ReturnsAsync(settings);
        store.Setup(s => s.SaveAsync(It.IsAny<AppSettings>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var chat = new Mock<IChatService>();
        chat.Setup(c => c.GetConversationsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ConversationSummaryDto>());
        return (new ChatViewModel(chat.Object, Mock.Of<IDialogService>(), null, null, null, store.Object), store, settings);
    }

    [Fact]
    public async Task The_sidebar_state_is_restored_when_the_app_starts()
    {
        var (vm, _, _) = ChatVm(collapsed: true);
        await vm.InitializeAsync();
        vm.IsSidebarCollapsed.Should().BeTrue();
    }

    [Fact]
    public async Task Toggling_the_sidebar_flips_it_and_remembers_the_choice()
    {
        var (vm, _, settings) = ChatVm();
        await vm.InitializeAsync();

        vm.ToggleSidebarCommand.Execute(null);
        vm.IsSidebarCollapsed.Should().BeTrue();
        await WaitUntil(() => settings.SidebarCollapsed);

        vm.ToggleSidebarCommand.Execute(null);
        vm.IsSidebarCollapsed.Should().BeFalse();
        await WaitUntil(() => !settings.SidebarCollapsed);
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
