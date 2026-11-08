using VocalEye.Desktop.ApiClient;
using VocalEye.Desktop.Core.Interfaces;
using VocalEye.Desktop.Hosting;

namespace VocalEye.Desktop.App.Services;

/// <summary>Restarts the bundled backend so new keys and settings take effect (they are read at launch).</summary>
public sealed class BackendRestarter : IBackendRestarter
{
    private readonly BackendProcessManager _manager;
    private readonly IBackendConnection _connection;
    private readonly IBackendEnvironmentApplier _environment;

    public BackendRestarter(BackendProcessManager manager, IBackendConnection connection, IBackendEnvironmentApplier environment)
    {
        _manager = manager;
        _connection = connection;
        _environment = environment;
    }

    public async Task<bool> RestartAsync(CancellationToken cancellationToken)
    {
        await _manager.StopAsync();
        await _environment.ApplyCurrentAsync(cancellationToken);
        var ready = await _manager.StartAsync(cancellationToken);
        return ready && await _connection.CheckHealthAsync(cancellationToken);
    }
}
