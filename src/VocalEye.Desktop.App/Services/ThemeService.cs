using Microsoft.Win32;
using System.Net.NetworkInformation;
using System.Windows;
using VocalEye.Desktop.Core.Interfaces;
using VocalEye.Desktop.Core.Settings;
using ThemeMode = VocalEye.Desktop.Core.Settings.ThemeMode;
using System.IO;

namespace VocalEye.Desktop.App.Services;

/// <summary>
/// Swaps Palette.Dark.xaml / Palette.Light.xaml in the application resources. Views use DynamicResource,
/// so everything restyles instantly. In System mode it follows the Windows "app mode" setting live.
/// </summary>
public sealed class ThemeService : IThemeService, IDisposable
{
    private const string DarkUri = "/VocalEye.Desktop.App;component/Themes/Palette.Dark.xaml";
    private const string LightUri = "/VocalEye.Desktop.App;component/Themes/Palette.Light.xaml";
    private const string ControlsUri = "/VocalEye.Desktop.App;component/Themes/Controls.xaml";

    private ThemeMode _mode = ThemeMode.Dark;
    private bool _subscribed;

    public bool IsDark { get; private set; } = true;

    /// <summary>
    /// Makes sure a palette is loaded even if nothing called <see cref="Apply"/> yet (for example the window shell
    /// isn't attached). Without a palette the views have no background or text colours and look broken.
    /// Views call this from their constructors; it does nothing when a palette is already there.
    /// </summary>
    public static void EnsurePaletteLoaded()
    {
        var app = Application.Current;
        if (app is null) return; // design time

        if (!app.Dispatcher.CheckAccess())
        {
            app.Dispatcher.Invoke(EnsurePaletteLoaded);
            return;
        }

        EnsureDesignSystem(app);

        var resources = app.Resources.MergedDictionaries;
        if (resources.Any(d => d.Source?.OriginalString.Contains("Themes/Palette.", StringComparison.OrdinalIgnoreCase) == true)) return;
        resources.Add(new ResourceDictionary { Source = new Uri(DarkUri, UriKind.Relative) });
    }

    /// <summary>Loads design tokens and the restyled base controls (scroll bars, tooltips, menus, buttons) once, app-wide.</summary>
    private static void EnsureDesignSystem(Application app)
    {
        var resources = app.Resources.MergedDictionaries;
        if (resources.Any(d => d.Source?.OriginalString.Contains("Themes/Controls.xaml", StringComparison.OrdinalIgnoreCase) == true)) return;
        resources.Add(new ResourceDictionary { Source = new Uri(ControlsUri, UriKind.Relative) });
    }

    /// <summary>Raised after the palette changed (the window uses it to switch the title bar).</summary>
    public event EventHandler? ThemeChanged;

    public void Apply(ThemeMode mode)
    {
        var app = Application.Current;
        if (app is null) return; // design time or a test without WPF
        if (!app.Dispatcher.CheckAccess())
        {
            app.Dispatcher.Invoke(() => Apply(mode));
            return;
        }

        _mode = mode;
        UpdateSystemSubscription();
        Reapply();
    }

    private void Reapply()
    {
        var dark = _mode switch
        {
            ThemeMode.Dark => true,
            ThemeMode.Light => false,
            _ => WindowsPrefersDark()
        };

        EnsureDesignSystem(Application.Current);
        var resources = Application.Current.Resources.MergedDictionaries;
        foreach (var old in resources.Where(d => d.Source?.OriginalString.Contains("Themes/Palette.", StringComparison.OrdinalIgnoreCase) == true).ToList())
            resources.Remove(old);
        resources.Add(new ResourceDictionary { Source = new Uri(dark ? DarkUri : LightUri, UriKind.Relative) });

        IsDark = dark;
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    private static bool WindowsPrefersDark()
    {
        try
        {
            var value = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme", 1);
            return value is int light && light == 0;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    private void UpdateSystemSubscription()
    {
        var wantSubscription = _mode == ThemeMode.System;
        if (wantSubscription && !_subscribed) SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        else if (!wantSubscription && _subscribed) SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        _subscribed = wantSubscription;
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color or UserPreferenceCategory.VisualStyle)
            Application.Current?.Dispatcher.BeginInvoke(Reapply);
    }

    public void Dispose()
    {
        if (_subscribed) SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        _subscribed = false;
    }
}
