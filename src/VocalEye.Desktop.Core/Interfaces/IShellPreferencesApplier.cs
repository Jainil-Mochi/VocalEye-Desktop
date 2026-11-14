using VocalEye.Desktop.Core.Shell;

namespace VocalEye.Desktop.Core.Interfaces;

public interface IShellPreferencesApplier
{
    /// <summary>Applies tray, notification and hotkey choices. Returns null on success, or a short reason (for example the shortcut is taken).</summary>
    string? Apply(ShellPreferences preferences);
}
