namespace VocalEye.Desktop.Core.Interfaces;

public interface IAppActivity
{
    /// <summary>True only when the main window is visible, not minimised and the active window.</summary>
    bool IsForeground { get; }
}
