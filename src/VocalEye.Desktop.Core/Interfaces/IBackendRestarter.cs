namespace VocalEye.Desktop.Core.Interfaces;

public interface IBackendRestarter
{
    /// <summary>Stops the backend, applies the saved settings, starts it again and waits until /health answers.</summary>
    Task<bool> RestartAsync(CancellationToken cancellationToken);
}
