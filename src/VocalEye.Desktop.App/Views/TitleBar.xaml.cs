using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace VocalEye.Desktop.App.Views;

/// <summary>Custom title bar: logo, sidebar toggle, connection pill and the three window buttons.</summary>
public partial class TitleBar : UserControl
{
    private Window? _window;

    public TitleBar()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            _window = Window.GetWindow(this);
            if (_window is null) return;
            _window.StateChanged += (_, _) => UpdateMaximizeButton();
            UpdateMaximizeButton();
        };
    }

    private void OnMinimize(object sender, RoutedEventArgs e)
    {
        if (_window is not null) _window.WindowState = WindowState.Minimized;
    }

    private void OnMaximizeRestore(object sender, RoutedEventArgs e)
    {
        if (_window is null) return;
        _window.WindowState = _window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    // Goes through Window.Closing, so "close to tray" applies exactly as with the normal close button.
    private void OnClose(object sender, RoutedEventArgs e) => _window?.Close();

    private void UpdateMaximizeButton()
    {
        var maximized = _window?.WindowState == WindowState.Maximized;
        MaximizeButton.Content = (string)FindResource(maximized ? "GlyphRestore" : "GlyphMaximize");
        AutomationProperties.SetName(MaximizeButton, maximized ? "Restore" : "Maximize");
    }
}
