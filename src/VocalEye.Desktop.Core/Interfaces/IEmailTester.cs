using VocalEye.Desktop.Core.Settings;

namespace VocalEye.Desktop.Core.Interfaces;

public interface IEmailTester
{
    /// <summary>Sends a short test email from the configured address to itself. Returns null on success, or a user-facing error.</summary>
    Task<string?> SendTestAsync(EmailSettings settings, string password, CancellationToken cancellationToken);
}
