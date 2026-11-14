using System.Windows;

namespace VocalEye.Desktop.App.Services;

/// <summary>Owns the "desktop experience": tray icon, run in background, global hotkey, window position, notifications.</summary>
public interface IWindowShell
{
    /// <summary>Call once from the MainWindow constructor, right after InitializeComponent() and before anything else subscribes to Closing.</summary>
    void Attach(Window window);

    /// <summary>Shows the window, restores it from the tray or the taskbar and brings it to the front.</summary>
    void ShowMainWindow();

    /// <summary>Really quits (the window's normal shutdown, including stopping the backend, then runs).</summary>
    void RequestExit();
}
