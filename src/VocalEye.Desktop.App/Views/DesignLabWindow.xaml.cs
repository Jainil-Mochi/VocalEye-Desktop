using System.Windows;
using VocalEye.Desktop.App.Controls;
using VocalEye.Desktop.App.Services;
using VocalEye.Desktop.Core.Interfaces;
// Inside a Window, the bare name ThemeMode means WPF's own (experimental) Window.ThemeMode property, so use an alias.
using AppThemeMode = VocalEye.Desktop.Core.Settings.ThemeMode;

namespace VocalEye.Desktop.App.Views;

/// <summary>A page that shows every colour, type size, control and loader, so the look can be reviewed in one place.</summary>
public partial class DesignLabWindow : Window
{
    private readonly IThemeService _theme;

    public DesignLabWindow(IThemeService theme)
    {
        ThemeService.EnsurePaletteLoaded();
        _theme = theme;
        InitializeComponent();
        for (var i = 1; i <= 40; i++) ScrollSample.Items.Add($"Scroll sample row {i}");
    }

    private void OnDark(object sender, RoutedEventArgs e) => _theme.Apply(AppThemeMode.Dark);
    private void OnLight(object sender, RoutedEventArgs e) => _theme.Apply(AppThemeMode.Light);
    private void OnSystem(object sender, RoutedEventArgs e) => _theme.Apply(AppThemeMode.System);
    private void OnPlaySuccess(object sender, RoutedEventArgs e) => SuccessOrb.State = OrbState.Success;
}
