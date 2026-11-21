using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using VocalEye.Desktop.App.Services;

namespace VocalEye.Desktop.App.Controls;

/// <summary>A skeleton placeholder: a soft bar with a light sweep. Size it with Width/Height; corner radius via <see cref="Radius"/>.</summary>
public sealed class ShimmerBlock : Grid
{
    public static readonly DependencyProperty RadiusProperty = DependencyProperty.Register(
        nameof(Radius), typeof(double), typeof(ShimmerBlock), new PropertyMetadata(6.0, (d, _) => ((ShimmerBlock)d).ApplyRadius()));

    private readonly Border _base = new();
    private readonly Rectangle _sweep = new() { Width = 90, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly TranslateTransform _move = new();

    public double Radius
    {
        get => (double)GetValue(RadiusProperty);
        set => SetValue(RadiusProperty, value);
    }

    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() => new DecorativePeer(this);

    public ShimmerBlock()
    {
        ClipToBounds = true;
        Height = 12;
        IsHitTestVisible = false;
        Focusable = false;

        _base.SetResourceReference(Border.BackgroundProperty, "SurfaceHoverBrush");
        _sweep.RenderTransform = _move;
        _sweep.Fill = new LinearGradientBrush(
            new GradientStopCollection
            {
                new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 0),
                new GradientStop(Color.FromArgb(0x26, 0xFF, 0xFF, 0xFF), 0.5),
                new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 1)
            }, new Point(0, 0), new Point(1, 0));

        Children.Add(_base);
        Children.Add(_sweep);
        ApplyRadius();

        Loaded += (_, _) => { MotionSettings.Changed += OnMotionChanged; Restart(); };
        Unloaded += (_, _) => { MotionSettings.Changed -= OnMotionChanged; Stop(); };
        IsVisibleChanged += (_, e) => { if ((bool)e.NewValue) Restart(); else Stop(); };
        SizeChanged += (_, _) => Restart();
    }

    private void ApplyRadius()
    {
        _base.CornerRadius = new CornerRadius(Radius);
        _sweep.RadiusX = _sweep.RadiusY = Radius;
    }

    private void OnMotionChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(Restart);

    private void Restart()
    {
        if (!IsLoaded || !IsVisible || ActualWidth <= 0) return;
        Stop();
        if (!MotionSettings.AnimationsEnabled) { _sweep.Visibility = Visibility.Collapsed; return; }

        _sweep.Visibility = Visibility.Visible;
        _move.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-_sweep.Width, ActualWidth, TimeSpan.FromSeconds(1.4))
        { RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });
    }

    private void Stop() => _move.BeginAnimation(TranslateTransform.XProperty, null);
}
