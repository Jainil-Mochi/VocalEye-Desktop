using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using VocalEye.Desktop.App.Services;

namespace VocalEye.Desktop.App.Controls;

public partial class TypingDots : UserControl
{
    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() => new DecorativePeer(this);

    public TypingDots()
    {
        InitializeComponent();
        Loaded += (_, _) => { MotionSettings.Changed += OnMotionChanged; Restart(); };
        Unloaded += (_, _) => { MotionSettings.Changed -= OnMotionChanged; Stop(); };
        IsVisibleChanged += (_, e) => { if ((bool)e.NewValue) Restart(); else Stop(); };
    }

    private void OnMotionChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(Restart);

    private void Restart()
    {
        if (!IsLoaded || !IsVisible) return;
        Stop();
        if (!MotionSettings.AnimationsEnabled) return; // static dots

        Animate(Dot1, Move1, 0);
        Animate(Dot2, Move2, 0.16);
        Animate(Dot3, Move3, 0.32);
    }

    private static void Animate(Ellipse dot, TranslateTransform move, double delaySeconds)
    {
        var up = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(1.2), RepeatBehavior = RepeatBehavior.Forever, BeginTime = TimeSpan.FromSeconds(delaySeconds) };
        up.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(0)));
        up.KeyFrames.Add(new EasingDoubleKeyFrame(-4, KeyTime.FromPercent(0.3), new SineEase { EasingMode = EasingMode.EaseOut }));
        up.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(0.6), new SineEase { EasingMode = EasingMode.EaseIn }));
        up.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(1)));
        move.BeginAnimation(TranslateTransform.YProperty, up);

        var glow = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(1.2), RepeatBehavior = RepeatBehavior.Forever, BeginTime = TimeSpan.FromSeconds(delaySeconds) };
        glow.KeyFrames.Add(new LinearDoubleKeyFrame(0.35, KeyTime.FromPercent(0)));
        glow.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromPercent(0.3)));
        glow.KeyFrames.Add(new LinearDoubleKeyFrame(0.35, KeyTime.FromPercent(0.6)));
        glow.KeyFrames.Add(new LinearDoubleKeyFrame(0.35, KeyTime.FromPercent(1)));
        dot.BeginAnimation(OpacityProperty, glow);
    }

    private void Stop()
    {
        foreach (var move in new[] { Move1, Move2, Move3 }) move.BeginAnimation(TranslateTransform.YProperty, null);
        foreach (var dot in new[] { Dot1, Dot2, Dot3 }) { dot.BeginAnimation(OpacityProperty, null); dot.Opacity = 0.7; }
    }
}
