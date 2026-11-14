using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using VocalEye.Desktop.App.ViewModels;
using VocalEye.Desktop.Core.Interfaces;
using VocalEye.Desktop.Core.Settings;
using VocalEye.Desktop.Core.Shell;
using System.IO;


namespace VocalEye.Desktop.App.Services;

/// <summary>
/// Everything that makes VocalEye feel like a Windows app: tray icon and run-in-background, the global shortcut,
/// remembering the window position, notifications when the window is out of sight, and a dark title bar in dark mode.
/// </summary>
public sealed class WindowShell : IWindowShell, IShellPreferencesApplier, IAppActivity, IDisposable
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 0x5645;          // "VE"
    private const uint ModNoRepeat = 0x4000;
    private const int DwmUseImmersiveDarkMode = 20;

    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    private readonly ISettingsStore _settings;
    private readonly ThemeService _theme;
    private readonly TrayService _tray;

    private Window? _window;
    private HwndSource? _source;
    private ShellPreferences _prefs = ShellPreferences.From(new AppSettings());
    private bool _exiting;
    private bool _hotkeyRegistered;

    public WindowShell(ISettingsStore settings, ThemeService theme, TrayService tray)
    {
        _settings = settings;
        _theme = theme;
        _tray = tray;
    }

    public bool IsForeground => _window is { IsVisible: true, IsActive: true, WindowState: not WindowState.Minimized };

    public void Attach(Window window)
    {
        _window = window;

        // Startup only: a tiny local file, read before the window is shown so it can open where it was.
        var saved = _settings.LoadAsync().GetAwaiter().GetResult();
        _prefs = ShellPreferences.From(saved);

        _theme.Apply(_prefs.Theme);
        _theme.ThemeChanged += (_, _) => ApplyTitleBarTheme();

        ApplyPlacement(window, saved.Window);

        var handle = new WindowInteropHelper(window).EnsureHandle(); // gives us an HWND before the window is shown
        _source = HwndSource.FromHwnd(handle);
        _source?.AddHook(WndProc);
        ApplyTitleBarTheme();

        _tray.NotificationsEnabled = _prefs.NotificationsEnabled;
        _tray.OpenRequested += (_, _) => ShowMainWindow();
        _tray.NewChatRequested += (_, _) => WithViewModel(vm => vm.Chat.NewChatCommand.Execute(null), show: true);
        _tray.SettingsRequested += (_, _) => WithViewModel(vm => vm.OpenSettingsCommand.Execute(null), show: true);
        _tray.QuitRequested += (_, _) => RequestExit();
        _tray.Show();

        RegisterHotkey();

        window.Closing += OnClosing;
        window.Closed += (_, _) => Dispose();
        Application.Current.SessionEnding += (_, _) => _exiting = true; // never block logoff or shutdown
    }

    // ───────────────────────── Show / exit ─────────────────────────

    public void ShowMainWindow()
    {
        var window = _window;
        if (window is null) return;

        if (!window.IsVisible) window.Show();
        if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
        window.Activate();
        window.Topmost = true;   // Windows only lets a background app take focus through this nudge
        window.Topmost = false;
        window.Focus();
    }

    public void RequestExit()
    {
        _exiting = true;
        _window?.Close();
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        SavePlacement();
        if (_exiting || !_prefs.CloseToTray) return;

        e.Cancel = true;      // keep running in the tray: the shortcut and approvals still work
        _window?.Hide();
        ShowTrayHintOnce();
    }

    private void ShowTrayHintOnce()
    {
        var settings = _settings.LoadAsync().GetAwaiter().GetResult();
        if (settings.TrayHintShown) return;
        settings.TrayHintShown = true;
        _settings.SaveAsync(settings).GetAwaiter().GetResult();
        _tray.ShowTrayHint();
    }

    private void WithViewModel(Action<MainViewModel> action, bool show)
    {
        if (show) ShowMainWindow();
        if (_window?.DataContext is MainViewModel vm) action(vm);
    }

    // ───────────────────────── Preferences ─────────────────────────

    public string? Apply(ShellPreferences preferences)
    {
        _prefs = preferences;
        _tray.NotificationsEnabled = preferences.NotificationsEnabled;
        return RegisterHotkey();
    }

    private string? RegisterHotkey()
    {
        UnregisterHotkey();
        if (!_prefs.HotkeyEnabled || _source is null) return null;
        if (!_prefs.Hotkey.IsValid || !_prefs.Hotkey.TryGetVirtualKey(out var vk)) return "That shortcut isn't valid.";

        var modifiers = (uint)_prefs.Hotkey.Modifiers | ModNoRepeat;
        if (!RegisterHotKey(_source.Handle, HotkeyId, modifiers, vk))
            return $"{_prefs.Hotkey} is already used by another app. Pick a different shortcut.";

        _hotkeyRegistered = true;
        return null;
    }

    private void UnregisterHotkey()
    {
        if (_hotkeyRegistered && _source is not null) UnregisterHotKey(_source.Handle, HotkeyId);
        _hotkeyRegistered = false;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            WithViewModel(vm => vm.Chat.FocusComposerCommand.Execute(null), show: true);
        }
        return IntPtr.Zero;
    }

    // ───────────────────────── Window position and look ─────────────────────────

    private static void ApplyPlacement(Window window, WindowPlacementSettings? saved)
    {
        var fit = WindowPlacementCalculator.Fit(saved,
            SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight,
            window.MinWidth, window.MinHeight);
        if (fit is null) return; // first run, or the saved spot is no longer on any screen: keep the default

        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = fit.Left;
        window.Top = fit.Top;
        window.Width = fit.Width;
        window.Height = fit.Height;
        if (fit.IsMaximized) window.WindowState = WindowState.Maximized;
    }

    private void SavePlacement()
    {
        var window = _window;
        if (window is null) return;

        var bounds = window.WindowState == WindowState.Normal
            ? new Rect(window.Left, window.Top, window.Width, window.Height)
            : window.RestoreBounds;
        if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0) return;

        try
        {
            var settings = _settings.LoadAsync().GetAwaiter().GetResult(); // reload so other settings are never overwritten
            settings.Window = new WindowPlacementSettings
            {
                Left = bounds.Left, Top = bounds.Top, Width = bounds.Width, Height = bounds.Height,
                IsMaximized = window.WindowState == WindowState.Maximized
            };
            _settings.SaveAsync(settings).GetAwaiter().GetResult();
        }
        catch (IOException) { /* remembering the position is a convenience */ }
    }

    private void ApplyTitleBarTheme()
    {
        if (_source is null) return;
        var dark = _theme.IsDark ? 1 : 0;
        _ = DwmSetWindowAttribute(_source.Handle, DwmUseImmersiveDarkMode, ref dark, sizeof(int)); // ignored on old Windows builds
    }

    public void Dispose()
    {
        UnregisterHotkey();
        _source?.RemoveHook(WndProc);
        _tray.Dispose();
        _theme.Dispose();
    }
}
