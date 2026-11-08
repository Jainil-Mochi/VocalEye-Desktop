namespace VocalEye.Desktop.Core.Settings;

/// <summary>A user-added app the assistant may open: a friendly name mapped to an executable.</summary>
public sealed class AllowedAppSetting
{
    public string Name { get; set; } = string.Empty;
    public string Executable { get; set; } = string.Empty;
}
