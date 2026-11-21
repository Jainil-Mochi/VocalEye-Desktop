using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VocalEye.Desktop.App.Services;
using VocalEye.Desktop.Core.Interfaces;
using VocalEye.Desktop.Core.Settings;
using VocalEye.Desktop.Core.Shell;

namespace VocalEye.Desktop.App.ViewModels;

public sealed record ThemeOption(ThemeMode Mode, string Label);

public sealed record MotionOption(MotionMode Mode, string Label);

/// <summary>Settings → General. Every change applies immediately and is saved; no backend restart is involved.</summary>
public partial class PreferencesViewModel : ObservableObject
{
    private readonly ISettingsStore _store;
    private readonly IThemeService _theme;
    private readonly IShellPreferencesApplier _shell;
    private readonly IDesignLabLauncher? _designLab;
    private bool _loading;

    public PreferencesViewModel(ISettingsStore store, IThemeService theme, IShellPreferencesApplier shell,
        IDesignLabLauncher? designLab = null)
    {
        _designLab = designLab;
        _store = store;
        _theme = theme;
        _shell = shell;
        _selectedTheme = ThemeOptions[0];
        _selectedMotion = MotionOptions[0];
    }

    public IReadOnlyList<ThemeOption> ThemeOptions { get; } =
    [
        new(ThemeMode.Dark, "Dark"),
        new(ThemeMode.Light, "Light"),
        new(ThemeMode.System, "Match Windows")
    ];

    public IReadOnlyList<MotionOption> MotionOptions { get; } =
    [
        new(MotionMode.Expressive, "Expressive"),
        new(MotionMode.Subtle, "Subtle"),
        new(MotionMode.Off, "Off")
    ];

    public IReadOnlyList<string> ModifierChoices => HotkeyGesture.ModifierChoices;
    public IReadOnlyList<string> KeyChoices => HotkeyGesture.KeyChoices;

    [ObservableProperty] private ThemeOption _selectedTheme;
    [ObservableProperty] private MotionOption _selectedMotion;
    [ObservableProperty] private bool _closeToTray = true;
    [ObservableProperty] private bool _notificationsEnabled = true;
    [ObservableProperty] private bool _hotkeyEnabled = true;
    [ObservableProperty] private string _hotkeyModifiers = "Ctrl+Alt";
    [ObservableProperty] private string _hotkeyKey = "Space";
    [ObservableProperty] private string _hotkeyStatus = string.Empty;

    public HotkeyGesture CurrentGesture =>
        HotkeyGesture.TryParse($"{HotkeyModifiers}+{HotkeyKey}", out var gesture) ? gesture : HotkeyGesture.Default;

    public async Task LoadAsync()
    {
        var settings = await _store.LoadAsync();
        var gesture = HotkeyGesture.TryParse(settings.Hotkey, out var parsed) ? parsed : HotkeyGesture.Default;

        _loading = true;
        try
        {
            SelectedTheme = ThemeOptions.First(o => o.Mode == settings.Theme);
            SelectedMotion = MotionOptions.First(o => o.Mode == settings.Motion);
            CloseToTray = settings.CloseToTray;
            NotificationsEnabled = settings.NotificationsEnabled;
            HotkeyEnabled = settings.HotkeyEnabled;
            HotkeyModifiers = ModifierChoiceFor(gesture);
            HotkeyKey = gesture.Key;
        }
        finally { _loading = false; }

        HotkeyStatus = DescribeHotkey(null);
    }

    partial void OnSelectedThemeChanged(ThemeOption value) => Changed();
    partial void OnSelectedMotionChanged(MotionOption value) => Changed();
    partial void OnCloseToTrayChanged(bool value) => Changed();
    partial void OnNotificationsEnabledChanged(bool value) => Changed();
    partial void OnHotkeyEnabledChanged(bool value) => Changed();
    partial void OnHotkeyModifiersChanged(string value) => Changed();
    partial void OnHotkeyKeyChanged(string value) => Changed();

    private void Changed()
    {
        if (!_loading) _ = ApplyAndSaveAsync();
    }

    /// <summary>Applies the current choices right away, then saves them. Public so tests (and callers) can await it.</summary>
    public async Task ApplyAndSaveAsync()
    {
        var gesture = CurrentGesture;
        var preferences = new ShellPreferences(SelectedTheme.Mode, CloseToTray, NotificationsEnabled, HotkeyEnabled, gesture);

        _theme.Apply(preferences.Theme);
        MotionSettings.Mode = SelectedMotion.Mode;
        HotkeyStatus = DescribeHotkey(_shell.Apply(preferences));

        try
        {
            var settings = await _store.LoadAsync(); // reload so keys, folders and window position saved elsewhere are kept
            settings.Theme = preferences.Theme;
            settings.Motion = SelectedMotion.Mode;
            settings.CloseToTray = preferences.CloseToTray;
            settings.NotificationsEnabled = preferences.NotificationsEnabled;
            settings.HotkeyEnabled = preferences.HotkeyEnabled;
            settings.Hotkey = gesture.ToString();
            await _store.SaveAsync(settings);
        }
        catch (IOException) { HotkeyStatus += " (Couldn't save this choice to disk.)"; }
    }

    [RelayCommand]
    private void OpenDesignLab() => _designLab?.Show();

    private string DescribeHotkey(string? error) =>
        error ?? (HotkeyEnabled ? $"Press {CurrentGesture} anywhere to bring VocalEye to the front." : "The global shortcut is off.");

    private static string ModifierChoiceFor(HotkeyGesture gesture)
    {
        // "Ctrl+Alt+Shift+K" minus "+K" → "Ctrl+Alt+Shift"; match the whole modifier part, not a prefix.
        var text = gesture.ToString();
        var modifiers = text[..^(gesture.Key.Length + 1)];
        return HotkeyGesture.ModifierChoices.FirstOrDefault(c => c == modifiers) ?? "Ctrl+Alt";
    }
}
