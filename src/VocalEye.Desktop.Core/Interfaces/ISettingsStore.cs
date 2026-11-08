using VocalEye.Desktop.Core.Settings;

namespace VocalEye.Desktop.Core.Interfaces;

/// <summary>Non-secret settings (a JSON file under the user's app-data folder). Secrets live in <see cref="ISecretStore"/>.</summary>
public interface ISettingsStore
{
    Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);
}
