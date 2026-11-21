namespace VocalEye.Desktop.App.ViewModels;

public enum StartupPhase
{
    /// <summary>The backend is being started and checked.</summary>
    Starting,
    /// <summary>Everything is ready; the opening screen is about to fade out.</summary>
    Succeeded,
    /// <summary>Something failed; the opening screen stays and offers Retry and Settings.</summary>
    Failed
}
