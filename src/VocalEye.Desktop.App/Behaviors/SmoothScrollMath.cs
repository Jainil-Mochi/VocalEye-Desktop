namespace VocalEye.Desktop.App.Behaviors;

/// <summary>The arithmetic behind eased wheel scrolling. Pure, so it can be unit tested without a window.</summary>
public static class SmoothScrollMath
{
    /// <summary>How far one wheel notch (delta 120) moves the target, in device-independent pixels.</summary>
    public const double PixelsPerNotch = 96;

    /// <summary>How quickly the view catches up with the target (higher = snappier).</summary>
    public const double Rate = 14;

    /// <summary>The new scroll target after a wheel turn, kept inside the scrollable range. Wheel up (positive delta) scrolls up.</summary>
    public static double Target(double currentTarget, int wheelDelta, double maxOffset) =>
        Math.Clamp(currentTarget - wheelDelta / 120.0 * PixelsPerNotch, 0, Math.Max(0, maxOffset));

    /// <summary>
    /// One animation step: move a fraction of the remaining distance (exponential ease-out, independent of frame rate).
    /// Snaps to the target when it is less than half a pixel away, so the animation always finishes.
    /// </summary>
    public static double Next(double current, double target, double deltaSeconds, double rate = Rate)
    {
        if (deltaSeconds <= 0) return current;
        var alpha = 1 - Math.Exp(-rate * deltaSeconds);
        var next = current + (target - current) * alpha;
        return Math.Abs(target - next) < 0.5 ? target : next;
    }
}
