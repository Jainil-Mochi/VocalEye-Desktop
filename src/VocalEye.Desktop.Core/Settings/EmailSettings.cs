using System.Text.Json.Serialization;

namespace VocalEye.Desktop.Core.Settings;

/// <summary>SMTP settings without the password (the password is stored with <see cref="SecretKeys.EmailPassword"/>).</summary>
public sealed class EmailSettings
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public bool UseStartTls { get; set; } = true;
    public string? Username { get; set; }
    public string? FromAddress { get; set; }
    public string? FromName { get; set; } = "VocalEye";
    public List<string> AllowedRecipientDomains { get; set; } = [];

    [JsonIgnore]
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(FromAddress);
}
