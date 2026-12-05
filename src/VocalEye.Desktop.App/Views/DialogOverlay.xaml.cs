using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using VocalEye.Desktop.App.Services;

namespace VocalEye.Desktop.App.Views;

/// <summary>Shows the current in-app dialog over a dimmed window and puts focus on the safe button.</summary>
public partial class DialogOverlay : UserControl
{
    public DialogOverlay()
    {
        ThemeService.EnsurePaletteLoaded();
        InitializeComponent();
        Card.DataContextChanged += (_, _) => OnDialogChanged();
        Root.IsVisibleChanged += (_, e) => { if ((bool)e.NewValue) OnDialogChanged(); };
    }

    private void OnDialogChanged()
    {
        if (Card.DataContext is not DialogViewModel dialog) return;

        PlayEntrance();

        // A destructive dialog starts on Cancel, so Enter can never delete by accident; otherwise Confirm is the default.
        Dispatcher.BeginInvoke(() => (dialog.IsDestructive ? CancelButton : ConfirmButton).Focus(), DispatcherPriority.Input);
    }

    private void PlayEntrance()
    {
        if (!MotionSettings.AnimationsEnabled) return;
        Root.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.15)));
        var pop = new DoubleAnimation(0.94, 1, TimeSpan.FromSeconds(0.22)) { EasingFunction = new QuinticEase { EasingMode = EasingMode.EaseOut } };
        CardScale.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
        CardScale.BeginAnimation(ScaleTransform.ScaleYProperty, pop);
    }
}
