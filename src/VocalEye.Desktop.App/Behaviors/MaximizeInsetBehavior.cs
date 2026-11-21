using System.Windows;

namespace VocalEye.Desktop.App.Behaviors;

/// <summary>
/// A borderless (WindowChrome) window that is maximized extends a few pixels past the screen edge; this pads the
/// chosen root element by the same amount while maximized, so nothing is cut off. Set on the window's root element.
/// </summary>
public static class MaximizeInsetBehavior
{
    public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
        "Enabled", typeof(bool), typeof(MaximizeInsetBehavior), new PropertyMetadata(false, OnEnabledChanged));

    public static bool GetEnabled(DependencyObject d) => (bool)d.GetValue(EnabledProperty);
    public static void SetEnabled(DependencyObject d, bool value) => d.SetValue(EnabledProperty, value);

    private static void OnEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element || e.NewValue is not true) return;

        element.Loaded += (_, _) =>
        {
            var window = Window.GetWindow(element);
            if (window is null) return;
            window.StateChanged += (_, _) => Apply(window, element);
            Apply(window, element);
        };
    }

    private static void Apply(Window window, FrameworkElement element) =>
        element.Margin = window.WindowState == WindowState.Maximized
            ? SystemParameters.WindowResizeBorderThickness
            : new Thickness(0);
}
