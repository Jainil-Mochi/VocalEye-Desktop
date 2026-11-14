using VocalEye.Desktop.Core.Settings;

namespace VocalEye.Desktop.Core.Interfaces;

public interface IThemeService
{
    /// <summary>True when the dark palette is currently applied.</summary>
    bool IsDark { get; }

    /// <summary>Switches the colour palette immediately. System follows Windows and keeps following it.</summary>
    void Apply(ThemeMode mode);
}
