namespace VocalEye.Desktop.Core.Interfaces;

/// <summary>Protected storage for provider API keys and the email password. Values are never logged.</summary>
public interface ISecretStore
{
    Task<string?> GetAsync(string key, CancellationToken cancellationToken = default);
    Task SetAsync(string key, string value, CancellationToken cancellationToken = default);
    Task DeleteAsync(string key, CancellationToken cancellationToken = default);
    Task<bool> ContainsAsync(string key, CancellationToken cancellationToken = default);
}
