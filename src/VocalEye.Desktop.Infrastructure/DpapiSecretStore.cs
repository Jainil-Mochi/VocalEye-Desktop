using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using VocalEye.Desktop.Core.Interfaces;

namespace VocalEye.Desktop.Infrastructure;

/// <summary>
/// Stores secrets in one file encrypted with Windows DPAPI (current-user scope): only this Windows user, on this
/// PC, can read it. Needs the System.Security.Cryptography.ProtectedData package.
/// </summary>
public sealed class DpapiSecretStore : ISecretStore
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("VocalEye.Desktop.Secrets.v1");
    private readonly string _path;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public DpapiSecretStore() : this(AppDataPaths.SecretsFile) { }

    public DpapiSecretStore(string path) => _path = path;

    public async Task<string?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        var all = await ReadAllAsync(cancellationToken).ConfigureAwait(false);
        return all.TryGetValue(key, out var value) ? value : null;
    }

    public async Task<bool> ContainsAsync(string key, CancellationToken cancellationToken = default) =>
        (await ReadAllAsync(cancellationToken).ConfigureAwait(false)).ContainsKey(key);

    public Task SetAsync(string key, string value, CancellationToken cancellationToken = default) =>
        MutateAsync(all => all[key] = value, cancellationToken);

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default) =>
        MutateAsync(all => all.Remove(key), cancellationToken);

    private async Task MutateAsync(Action<Dictionary<string, string>> change, CancellationToken ct)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var all = await ReadUnlockedAsync(ct).ConfigureAwait(false);
            change(all);

            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var plain = JsonSerializer.SerializeToUtf8Bytes(all);
            try
            {
                var protectedBytes = ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);
                var temp = _path + ".tmp";
                await File.WriteAllBytesAsync(temp, protectedBytes, ct).ConfigureAwait(false);
                File.Move(temp, _path, overwrite: true);
            }
            finally { CryptographicOperations.ZeroMemory(plain); }
        }
        finally { _gate.Release(); }
    }

    private async Task<Dictionary<string, string>> ReadAllAsync(CancellationToken ct)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try { return await ReadUnlockedAsync(ct).ConfigureAwait(false); }
        finally { _gate.Release(); }
    }

    private async Task<Dictionary<string, string>> ReadUnlockedAsync(CancellationToken ct)
    {
        if (!File.Exists(_path)) return [];
        try
        {
            var protectedBytes = await File.ReadAllBytesAsync(_path, ct).ConfigureAwait(false);
            var plain = ProtectedData.Unprotect(protectedBytes, Entropy, DataProtectionScope.CurrentUser);
            try { return JsonSerializer.Deserialize<Dictionary<string, string>>(plain) ?? []; }
            finally { CryptographicOperations.ZeroMemory(plain); }
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            // Unreadable (different Windows user, damaged file): keep it aside and start empty, so the user can re-enter keys.
            try { File.Move(_path, _path + ".bad", overwrite: true); } catch (IOException) { }
            return [];
        }
    }
}
