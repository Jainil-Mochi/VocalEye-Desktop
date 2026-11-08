namespace VocalEye.Desktop.App.Services;

public interface IFolderPicker
{
    /// <summary>Shows a folder chooser. Returns the chosen path, or null if the user cancelled.</summary>
    string? PickFolder(string? initialPath);
}
