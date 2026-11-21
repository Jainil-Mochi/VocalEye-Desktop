using System.Windows;
using VocalEye.Desktop.Core.Settings;

namespace VocalEye.Desktop.App.Services;

/// <summary>
/// One switch for all decorative motion. Animations run only when the user's choice allows it AND Windows
/// "Show animations in Windows" is on. Controls check <see cref="AnimationsEnabled"/> and listen to <see cref="Changed"/>.
/// </summary>
public static class MotionSettings
{
    private static MotionMode _mode = MotionMode.Expressive;

    public static event EventHandler? Changed;

    public static MotionMode Mode
    {
        get => _mode;
        set
        {
            if (_mode == value) return;
            _mode = value;
            Changed?.Invoke(null, EventArgs.Empty);
        }
    }

    public static bool AnimationsEnabled => _mode != MotionMode.Off && SystemParameters.ClientAreaAnimation;

    /// <summary>1 for Expressive, 0.6 for Subtle (shorter, smaller moves), 0 when animations are off.</summary>
    public static double Scale => !AnimationsEnabled ? 0 : _mode == MotionMode.Subtle ? 0.6 : 1;
}
