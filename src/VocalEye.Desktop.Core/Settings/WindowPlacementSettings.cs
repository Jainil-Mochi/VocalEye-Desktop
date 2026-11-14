namespace VocalEye.Desktop.Core.Settings;

/// <summary>Where the main window was last, in device-independent units.</summary>
public sealed class WindowPlacementSettings
{
    public double Left { get; set; }
    public double Top { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public bool IsMaximized { get; set; }
}
