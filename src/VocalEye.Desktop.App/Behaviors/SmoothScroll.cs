using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using VocalEye.Desktop.App.Services;

namespace VocalEye.Desktop.App.Behaviors;

/// <summary>
/// Eased mouse-wheel scrolling. Set <c>SmoothScroll.IsEnabled="True"</c> on a ScrollViewer, or on any control that
/// contains one (ListBox, ItemsControl). Off when animations are off (the normal instant scroll is used instead).
/// </summary>
public static class SmoothScroll
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(SmoothScroll), new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(DependencyObject d) => (bool)d.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(DependencyObject d, bool value) => d.SetValue(IsEnabledProperty, value);

    private sealed class State
    {
        public required ScrollViewer Viewer { get; init; }
        public double Target;
        public bool FollowEnd;      // keep chasing the bottom while content grows (used by "jump to latest")
        public bool Running;
        public TimeSpan LastTick;
        public EventHandler? Handler;
    }

    private static readonly ConditionalWeakTable<ScrollViewer, State> States = new();

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element || e.NewValue is not true) return;
        if (element.IsLoaded) Attach(element);
        else element.Loaded += OnLoaded;
    }

    private static void OnLoaded(object sender, RoutedEventArgs e)
    {
        var element = (FrameworkElement)sender;
        element.Loaded -= OnLoaded;
        Attach(element);
    }

    private static void Attach(FrameworkElement element)
    {
        if (element is not ScrollViewer) element.ApplyTemplate();
        var viewer = element as ScrollViewer ?? FindDescendant<ScrollViewer>(element);
        if (viewer is null) return;

        viewer.PreviewMouseWheel -= OnWheel;
        viewer.PreviewMouseWheel += OnWheel;
        viewer.PreviewMouseDown -= OnMouseDown;
        viewer.PreviewMouseDown += OnMouseDown;
        viewer.PreviewKeyDown -= OnKeyDown;
        viewer.PreviewKeyDown += OnKeyDown;
    }

    private static void OnWheel(object sender, MouseWheelEventArgs e)
    {
        if (e.Handled || !MotionSettings.AnimationsEnabled || Keyboard.Modifiers != ModifierKeys.None) return;

        var viewer = (ScrollViewer)sender;
        if (viewer.ScrollableHeight <= 0) return;

        var state = StateOf(viewer);
        state.FollowEnd = false;
        if (!state.Running) state.Target = viewer.VerticalOffset;
        state.Target = SmoothScrollMath.Target(state.Target, e.Delta, viewer.ScrollableHeight);

        e.Handled = true; // we move the view ourselves, in small eased steps
        Start(state);
    }

    // Grabbing the scroll bar or pressing a key takes over from the animation.
    private static void OnMouseDown(object sender, MouseButtonEventArgs e) => Stop(StateOf((ScrollViewer)sender));
    private static void OnKeyDown(object sender, KeyEventArgs e) => Stop(StateOf((ScrollViewer)sender));

    /// <summary>Glides to the bottom (and keeps following it while the content grows). Instant when animations are off.</summary>
    public static void AnimateToEnd(ScrollViewer viewer)
    {
        if (!MotionSettings.AnimationsEnabled)
        {
            viewer.ScrollToEnd();
            return;
        }

        var state = StateOf(viewer);
        state.FollowEnd = true;
        state.Target = viewer.ScrollableHeight;
        Start(state);
    }

    private static State StateOf(ScrollViewer viewer)
    {
        if (States.TryGetValue(viewer, out var existing)) return existing;
        var state = new State { Viewer = viewer };
        state.Handler = (_, args) => Tick(state, (RenderingEventArgs)args);
        States.Add(viewer, state);
        return state;
    }

    private static void Start(State state)
    {
        if (state.Running) return;
        state.Running = true;
        state.LastTick = TimeSpan.Zero;
        CompositionTarget.Rendering += state.Handler;
    }

    private static void Stop(State state)
    {
        if (!state.Running) return;
        state.Running = false;
        state.FollowEnd = false;
        CompositionTarget.Rendering -= state.Handler;
    }

    private static void Tick(State state, RenderingEventArgs args)
    {
        var viewer = state.Viewer;
        var dt = state.LastTick == TimeSpan.Zero ? 1.0 / 60 : (args.RenderingTime - state.LastTick).TotalSeconds;
        state.LastTick = args.RenderingTime;
        if (dt <= 0) return; // two callbacks for the same frame

        if (state.FollowEnd) state.Target = viewer.ScrollableHeight;
        state.Target = Math.Min(state.Target, viewer.ScrollableHeight);

        var next = SmoothScrollMath.Next(viewer.VerticalOffset, state.Target, dt);
        viewer.ScrollToVerticalOffset(next);

        if (Math.Abs(next - state.Target) < 0.5 && !state.FollowEnd) Stop(state);
        else if (state.FollowEnd && Math.Abs(next - viewer.ScrollableHeight) < 0.5) Stop(state);
    }

    private static T? FindDescendant<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match) return match;
            if (FindDescendant<T>(child) is { } deeper) return deeper;
        }
        return null;
    }
}
