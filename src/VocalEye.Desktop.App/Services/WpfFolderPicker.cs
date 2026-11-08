using System.IO;
using Microsoft.Win32;

namespace VocalEye.Desktop.App.Services;

public sealed class WpfFolderPicker : IFolderPicker
{
    public string? PickFolder(string? initialPath)
    {
        var dialog = new OpenFolderDialog { Title = "Choose the folder for files VocalEye creates" };
        if (!string.IsNullOrWhiteSpace(initialPath) && Directory.Exists(initialPath))
            dialog.InitialDirectory = initialPath;
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }
}
