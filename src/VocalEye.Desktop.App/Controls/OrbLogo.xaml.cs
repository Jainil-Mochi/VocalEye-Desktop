using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using VocalEye.Desktop.App.Services;

namespace VocalEye.Desktop.App.Controls;

/// <summary>
/// The VocalEye logo: a glowing orb that breathes. <see cref="State"/> changes how it moves.
/// Animations stop while the control is hidden and respect <see cref="MotionSettings"/>.
/// </summary>
public partial class OrbLogo : UserControl
{
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(
        nameof(State), typeof(OrbState), typeof(OrbLogo),
        new PropertyMetadata(OrbState.Idle, (d, _) => ((OrbLogo)d).Restart()));

    /// <summary>
    /// False = hold the pose and don't animate (cheap, for orbs that are only decoration, like a chat avatar).
    /// </summary>
    public static readonly DependencyProperty AnimatedProperty = DependencyProperty.Register(
        nameof(Animated), typeof(bool), typeof(OrbLogo),
        new PropertyMetadata(true, (d, _) => ((OrbLogo)d).Restart()));

    public bool Animated
    {
        get => (bool)GetValue(AnimatedProperty);
        set => SetValue(AnimatedProperty, value);
    }

    public OrbState State
    {
        get => (OrbState)GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() => new DecorativePeer(this);

    public OrbLogo()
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

        var animate = Animated && MotionSettings.AnimationsEnabled;
        var scale = MotionSettings.Scale;

        switch (State)
        {
            case OrbState.Idle:
                Settle(glow: 0.75, ring: 0, tint: 0);
                if (animate) Breathe(1 + 0.07 * scale, TimeSpan.FromSeconds(1.7), glowFrom: 0.55, glowTo: 0.95);
                break;

            case OrbState.Working:
                Settle(glow: 0.85, ring: 0.9, tint: 0);
                if (animate)
                {
                    Breathe(1 + 0.1 * scale, TimeSpan.FromSeconds(0.8), glowFrom: 0.7, glowTo: 1.0);
                    RingRotate.BeginAnimation(RotateTransform.AngleProperty,
                        new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1.8)) { RepeatBehavior = RepeatBehavior.Forever });
                }
                break;

            case OrbState.Error:
                Settle(glow: 0.25, ring: 0, tint: 0.6);
                if (animate) Breathe(1 + 0.025 * scale, TimeSpan.FromSeconds(2.6), glowFrom: 0.2, glowTo: 0.32);
                break;

            case OrbState.Success:
                Settle(glow: 0.85, ring: 0, tint: 0);
                if (animate)
                {
                    Ripple.Opacity = 0.9;
                    var grow = new DoubleAnimation(1, 1.9, TimeSpan.FromSeconds(0.7)) { EasingFunction = new QuinticEase { EasingMode = EasingMode.EaseOut } };
                    var fade = new DoubleAnimation(0.9, 0, TimeSpan.FromSeconds(0.7));
                    fade.Completed += (_, _) => { if (State == OrbState.Success) State = OrbState.Idle; };
                    RippleScale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
                    RippleScale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
                    Ripple.BeginAnimation(OpacityProperty, fade);
                }
                else State = OrbState.Idle;
                break;
        }
    }

    private void Breathe(double peak, TimeSpan period, double glowFrom, double glowTo)
    {
        var ease = new SineEase { EasingMode = EasingMode.EaseInOut };
        DoubleAnimation Loop(double from, double to) => new(from, to, period)
        { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = ease };

        BreathScale.BeginAnimation(ScaleTransform.ScaleXProperty, Loop(1, peak));
        BreathScale.BeginAnimation(ScaleTransform.ScaleYProperty, Loop(1, peak));
        Glow.BeginAnimation(OpacityProperty, Loop(glowFrom, glowTo));
    }

    private void Settle(double glow, double ring, double tint)
    {
        Glow.Opacity = glow;
        Ring.Opacity = ring;
        Tint.Opacity = tint;
        Ripple.Opacity = 0;
    }

    private void Stop()
    {
        BreathScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        BreathScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        RippleScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        RippleScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        RingRotate.BeginAnimation(RotateTransform.AngleProperty, null);
        Glow.BeginAnimation(OpacityProperty, null);
        Ripple.BeginAnimation(OpacityProperty, null);
        BreathScale.ScaleX = BreathScale.ScaleY = 1;
        RippleScale.ScaleX = RippleScale.ScaleY = 1;
    }
}
