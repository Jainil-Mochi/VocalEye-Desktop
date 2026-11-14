using VocalEye.Desktop.Core.Settings;

namespace VocalEye.Desktop.Core.Shell;

/// <summary>
/// Decides whether a saved window position is still usable (monitors get unplugged, resolutions change).
/// Returns a placement that is guaranteed to be reachable, or null to fall back to the default centred window.
/// </summary>
public static class WindowPlacementCalculator
{
    private const double MinVisibleWidth = 120;
    private const double MinVisibleHeight = 60;

    public static WindowPlacementSettings? Fit(
        WindowPlacementSettings? saved,
        double screenLeft, double screenTop, double screenWidth, double screenHeight,
        double minWidth, double minHeight)
    {
        if (saved is null) return null;
        if (!IsFinite(saved.Left) || !IsFinite(saved.Top) || !IsFinite(saved.Width) || !IsFinite(saved.Height)) return null;
        if (saved.Width < minWidth || saved.Height < minHeight) return null;

        var screenRight = screenLeft + screenWidth;
        var screenBottom = screenTop + screenHeight;

        var width = Math.Min(saved.Width, screenWidth);
        var height = Math.Min(saved.Height, screenHeight);

        // The title bar must stay reachable: some of the top edge on screen, and a slice of width on screen.
        var titleBarVisible = saved.Top >= screenTop - 1 && saved.Top <= screenBottom - MinVisibleHeight;
        var horizontallyVisible = saved.Left + width >= screenLeft + MinVisibleWidth && saved.Left <= screenRight - MinVisibleWidth;
        if (!titleBarVisible || !horizontallyVisible) return null;

        return new WindowPlacementSettings { Left = saved.Left, Top = saved.Top, Width = width, Height = height, IsMaximized = saved.IsMaximized };
    }

    private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
}
