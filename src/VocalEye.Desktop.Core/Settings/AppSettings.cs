namespace VocalEye.Desktop.Core.Settings;

/// <summary>Everything the app remembers except secrets.</summary>
public sealed class AppSettings
{
    public string? OutputDirectory { get; set; }
    public string? DefaultProvider { get; set; }
    public string? DefaultModel { get; set; }
    public string? OllamaEndpoint { get; set; }

    // Desktop experience (Phase 5)
    public ThemeMode Theme { get; set; } = ThemeMode.Dark;
    public bool CloseToTray { get; set; } = true;
    public bool NotificationsEnabled { get; set; } = true;
    public bool HotkeyEnabled { get; set; } = true;
    public string Hotkey { get; set; } = "Ctrl+Alt+Space";
    public MotionMode Motion { get; set; } = MotionMode.Expressive;
    public bool SidebarCollapsed { get; set; }
    public bool TrayHintShown { get; set; }
    public WindowPlacementSettings? Window { get; set; }
    public bool DesktopCommandsEnabled { get; set; } = true;
    public List<AllowedAppSetting> CustomAllowedApps { get; set; } = [];
    public EmailSettings Email { get; set; } = new();

    /// <summary>conversationId → "provider/model", so each chat reopens with the model it last used.</summary>
    public Dictionary<string, string> ConversationModels { get; set; } = [];
}
