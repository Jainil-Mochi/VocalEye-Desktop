namespace VocalEye.Desktop.Infrastructure;

/// <summary>User data lives under the user's app-data folder, never the install folder, so updates and uninstalls keep it.</summary>
public static class AppDataPaths
{
    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VocalEye", "Desktop");

    public static string SettingsFile => Path.Combine(Root, "settings.json");
    public static string SecretsFile => Path.Combine(Root, "secrets.bin");
}
