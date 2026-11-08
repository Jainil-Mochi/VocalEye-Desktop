using System.Text.Json;
using VocalEye.Desktop.Core.Interfaces;
using VocalEye.Desktop.Core.Settings;

namespace VocalEye.Desktop.Infrastructure;

public sealed class JsonFileSettingsStore : ISettingsStore
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly string _path;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public JsonFileSettingsStore() : this(AppDataPaths.SettingsFile) { }

    public JsonFileSettingsStore(string path) => _path = path;

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!File.Exists(_path)) return new AppSettings();
            try
            {
                await using var stream = File.OpenRead(_path);
                return await JsonSerializer.DeserializeAsync<AppSettings>(stream, Options, cancellationToken).ConfigureAwait(false)
                       ?? new AppSettings();
            }
            catch (JsonException)
            {
                // Keep the unreadable file for inspection and start from defaults instead of failing to launch.
                TryMove(_path, _path + ".bad");
                return new AppSettings();
            }
        }
        finally { _gate.Release(); }
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var temp = _path + ".tmp";
            await using (var stream = File.Create(temp))
                await JsonSerializer.SerializeAsync(stream, settings, Options, cancellationToken).ConfigureAwait(false);
            File.Move(temp, _path, overwrite: true); // replace in one step so a crash can't leave half a file
        }
        finally { _gate.Release(); }
    }

    private static void TryMove(string from, string to)
    {
        try { File.Move(from, to, overwrite: true); } catch (IOException) { /* best effort */ }
    }
}
