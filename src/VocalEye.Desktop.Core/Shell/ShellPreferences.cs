using VocalEye.Desktop.Core.Settings;

namespace VocalEye.Desktop.Core.Shell;

/// <summary>The "desktop experience" choices that apply immediately (no backend restart needed).</summary>
public sealed record ShellPreferences(
    ThemeMode Theme,
    bool CloseToTray,
    bool NotificationsEnabled,
    bool HotkeyEnabled,
    HotkeyGesture Hotkey)
{
    public static ShellPreferences From(AppSettings settings) => new(
        settings.Theme,
        settings.CloseToTray,
        settings.NotificationsEnabled,
        settings.HotkeyEnabled,
        HotkeyGesture.TryParse(settings.Hotkey, out var gesture) ? gesture : HotkeyGesture.Default);
}
