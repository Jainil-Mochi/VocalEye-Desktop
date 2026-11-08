using VocalEye.Desktop.Core.Interfaces;

namespace VocalEye.Desktop.Infrastructure;

public sealed class DirectoryFolderProbe : IFolderProbe
{
    public string? CheckWritable(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path) || path.StartsWith(@"\\", StringComparison.Ordinal))
            return "Enter a full local folder path, for example C:\\Users\\you\\Documents\\VocalEye.";

        try
        {
            Directory.CreateDirectory(path);
            var probe = Path.Combine(path, $".vocaleye-write-test-{Guid.NewGuid():N}");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            return null;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or ArgumentException or NotSupportedException)
        {
            return "That folder can't be written to: " + ex.Message;
        }
    }
}
