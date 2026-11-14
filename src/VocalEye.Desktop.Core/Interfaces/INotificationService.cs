namespace VocalEye.Desktop.Core.Interfaces;

public interface INotificationService
{
    /// <summary>Shows a Windows notification (when the user hasn't turned notifications off). Clicking it brings VocalEye to the front.</summary>
    void Notify(string title, string message);
}
