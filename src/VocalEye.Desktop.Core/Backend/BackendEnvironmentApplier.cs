using VocalEye.Desktop.Core.Interfaces;
using VocalEye.Desktop.Core.Settings;

namespace VocalEye.Desktop.Core.Backend;

/// <summary>
/// Sets the settings as environment variables of this process, which the backend child process inherits when it
/// is started. Variables set by an earlier call but no longer wanted are removed, so a deleted key really goes away.
/// </summary>
public sealed class BackendEnvironmentApplier : IBackendEnvironmentApplier
{
    private readonly ISettingsStore _settings;
    private readonly ISecretStore _secrets;
    private readonly Action<string, string?> _setVariable;
    private readonly HashSet<string> _applied = new(StringComparer.OrdinalIgnoreCase);

    public BackendEnvironmentApplier(ISettingsStore settings, ISecretStore secrets)
        : this(settings, secrets, (name, value) => Environment.SetEnvironmentVariable(name, value))
    {
    }

    public BackendEnvironmentApplier(ISettingsStore settings, ISecretStore secrets, Action<string, string?> setVariable)
    {
        _settings = settings;
        _secrets = secrets;
        _setVariable = setVariable;
    }

    public async Task ApplyCurrentAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _settings.LoadAsync(cancellationToken).ConfigureAwait(false);

        var secrets = new Dictionary<string, string>();
        foreach (var provider in ProviderCatalog.All.Where(p => p.RequiresApiKey))
        {
            var key = SecretKeys.Provider(provider.Id);
            if (await _secrets.GetAsync(key, cancellationToken).ConfigureAwait(false) is { Length: > 0 } value) secrets[key] = value;
        }
        if (await _secrets.GetAsync(SecretKeys.EmailPassword, cancellationToken).ConfigureAwait(false) is { Length: > 0 } password)
            secrets[SecretKeys.EmailPassword] = password;

        var wanted = BackendEnvironmentBuilder.Build(settings, secrets);

        foreach (var stale in _applied.Where(name => !wanted.ContainsKey(name)).ToList())
        {
            _setVariable(stale, null);
            _applied.Remove(stale);
        }
        foreach (var (name, value) in wanted)
        {
            _setVariable(name, value);
            _applied.Add(name);
        }
    }
}
