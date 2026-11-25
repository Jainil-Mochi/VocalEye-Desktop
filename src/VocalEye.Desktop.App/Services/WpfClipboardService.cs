using System.Runtime.InteropServices;
using System.Windows;
using VocalEye.Desktop.Core.Interfaces;

namespace VocalEye.Desktop.App.Services;

public sealed class WpfClipboardService : IClipboardService
{
    public bool TrySetText(string text)
    {
        // The clipboard is shared with every other program; it can be briefly locked, so try a few times.
        for (var attempt = 0; attempt < 4; attempt++)
        {
            try
            {
                Clipboard.SetText(text);
                return true;
            }
            catch (COMException) { Thread.Sleep(40); }
        }
        return false;
    }
}
