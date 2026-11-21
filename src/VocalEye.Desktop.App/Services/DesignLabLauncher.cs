using System.Windows;
using VocalEye.Desktop.App.Views;
using VocalEye.Desktop.Core.Interfaces;

namespace VocalEye.Desktop.App.Services;

public sealed class DesignLabLauncher : IDesignLabLauncher
{
    private readonly IThemeService _theme;
    private DesignLabWindow? _window;

    public DesignLabLauncher(IThemeService theme) => _theme = theme;

    public void Show()
    {
        if (_window is { IsLoaded: true })
        {
            _window.Activate();
            return;
        }

        _window = new DesignLabWindow(_theme) { Owner = Application.Current?.MainWindow };
        _window.Closed += (_, _) => _window = null;
        _window.Show();
    }
}
