namespace VocalEye.Desktop.Core.Settings;

/// <summary>Everything the app remembers except secrets.</summary>
public sealed class AppSettings
{
    public string? OutputDirectory { get; set; }
    public string? DefaultProvider { get; set; }
    public string? DefaultModel { get; set; }
    public string? OllamaEndpoint { get; set; }
    public bool DesktopCommandsEnabled { get; set; } = true;
    public List<AllowedAppSetting> CustomAllowedApps { get; set; } = [];
    public EmailSettings Email { get; set; } = new();

    /// <summary>conversationId → "provider/model", so each chat reopens with the model it last used.</summary>
    public Dictionary<string, string> ConversationModels { get; set; } = [];
}
