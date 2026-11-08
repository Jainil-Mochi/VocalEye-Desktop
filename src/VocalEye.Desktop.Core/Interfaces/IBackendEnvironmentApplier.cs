namespace VocalEye.Desktop.Core.Interfaces;

/// <summary>
/// Puts the saved settings and secrets into the environment the backend will inherit when it is started
/// (Llm__Providers__groq__ApiKey and so on). Call it right before every backend start.
/// </summary>
public interface IBackendEnvironmentApplier
{
    Task ApplyCurrentAsync(CancellationToken cancellationToken = default);
}
