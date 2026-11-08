namespace VocalEye.Desktop.Core.Interfaces;

public interface IFolderProbe
{
    /// <summary>Checks the folder exists (creating it if needed) and can be written to. Returns null on success, or an error.</summary>
    string? CheckWritable(string path);
}
