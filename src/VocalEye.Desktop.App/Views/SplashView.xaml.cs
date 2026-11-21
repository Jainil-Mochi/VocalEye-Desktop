using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using VocalEye.Desktop.App.Services;
using VocalEye.Desktop.App.ViewModels;

namespace VocalEye.Desktop.App.Views;

/// <summary>
/// The opening screen. The logo orb, wordmark and checklist animate in; when startup succeeds the whole screen
/// fades away to reveal the app, and it comes back (with Retry and Settings) if the backend fails.
/// All motion respects <see cref="MotionSettings"/>.
/// </summary>
public partial class SplashView : UserControl
{
    private StartupViewModel? _startup;

    public SplashView()
    {
        ThemeService.EnsurePaletteLoaded();
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => PlayEntrance();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_startup is not null) _startup.PropertyChanged -= OnStartupChanged;
        _startup = (e.NewValue as MainViewModel)?.Startup;
        if (_startup is not null) _startup.PropertyChanged += OnStartupChanged;
    }

    private void OnStartupChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(StartupViewModel.IsVisible) || _startup is null) return;
        if (_startup.IsVisible) FadeIn(); else FadeOut();
    }

    // ───────────────────────── Motion ─────────────────────────

    private static TimeSpan Scaled(double seconds) => TimeSpan.FromSeconds(seconds * Math.Max(MotionSettings.Scale, 0.01));

    private static readonly IEasingFunction EaseOut = new QuinticEase { EasingMode = EasingMode.EaseOut };

    /// <summary>The first impression: orb grows and fades in, then the name, then the checklist.</summary>
    private void PlayEntrance()
    {
        if (!MotionSettings.AnimationsEnabled)
        {
            OrbHost.Opacity = Wordmark.Opacity = StepsPanel.Opacity = 1;
            return;
        }

        OrbHost.Opacity = Wordmark.Opacity = StepsPanel.Opacity = 0;

        OrbHost.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Scaled(0.6)) { EasingFunction = EaseOut });
        OrbScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.7, 1, Scaled(0.7)) { EasingFunction = EaseOut });
        OrbScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.7, 1, Scaled(0.7)) { EasingFunction = EaseOut });

        Wordmark.BeginAnimation(OpacityProperty,
            new DoubleAnimation(0, 1, Scaled(0.5)) { BeginTime = Scaled(0.3), EasingFunction = EaseOut });
        WordMove.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(12, 0, Scaled(0.5)) { BeginTime = Scaled(0.3), EasingFunction = EaseOut });

        StepsPanel.BeginAnimation(OpacityProperty,
            new DoubleAnimation(0, 1, Scaled(0.5)) { BeginTime = Scaled(0.55), EasingFunction = EaseOut });
    }

    /// <summary>Hand-off into the app: the screen eases up and fades, revealing the chat underneath.</summary>
    private void FadeOut()
    {
        if (!MotionSettings.AnimationsEnabled)
        {
            Visibility = Visibility.Collapsed;
            return;
        }

        var fade = new DoubleAnimation(1, 0, Scaled(0.45)) { EasingFunction = EaseOut };
        fade.Completed += (_, _) =>
        {
            if (_startup is { IsVisible: false })
            {
                // Release the animations (they hold their end value) and reset for the next time the screen is shown.
                BeginAnimation(OpacityProperty, null);
                RootScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                RootScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                Opacity = 1;
                RootScale.ScaleX = RootScale.ScaleY = 1;
                Visibility = Visibility.Collapsed;
            }
        };
        RootScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, 1.035, Scaled(0.45)) { EasingFunction = EaseOut });
        RootScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, 1.035, Scaled(0.45)) { EasingFunction = EaseOut });
        BeginAnimation(OpacityProperty, fade);
    }

    /// <summary>Coming back after a failure (for example the backend did not return after Save and apply).</summary>
    private void FadeIn()
    {
        BeginAnimation(OpacityProperty, null);
        RootScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        RootScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        RootScale.ScaleX = RootScale.ScaleY = 1;
        Visibility = Visibility.Visible;

        if (!MotionSettings.AnimationsEnabled) { Opacity = 1; return; }
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Scaled(0.25)));
    }

    // ───────────────────────── Buttons ─────────────────────────

    private void OnCopyDetails(object sender, RoutedEventArgs e)
    {
        var text = string.IsNullOrWhiteSpace(_startup?.Details) ? _startup?.Message : _startup?.Details;
        if (string.IsNullOrWhiteSpace(text)) return;

        try { Clipboard.SetText($"VocalEye: {_startup?.Message}\n{text}"); }
        catch (COMException) { /* the clipboard was busy; nothing is lost, the text is still on screen */ }
    }
}
