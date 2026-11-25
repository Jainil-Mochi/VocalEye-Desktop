namespace VocalEye.Desktop.Core.Interfaces;

public interface IClipboardService
{
    /// <summary>Puts text on the clipboard. Returns false (instead of throwing) when the clipboard is busy.</summary>
    bool TrySetText(string text);
}
