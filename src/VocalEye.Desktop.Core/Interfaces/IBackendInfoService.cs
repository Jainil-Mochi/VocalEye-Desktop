using VocalEye.Desktop.Core.Backend;

namespace VocalEye.Desktop.Core.Interfaces;

public interface IBackendInfoService
{
    /// <summary>GET /api/info: what the running backend is actually using. Throws ChatApiException on HTTP/network errors.</summary>
    Task<BackendInfoSnapshot> GetBackendInfoAsync(CancellationToken cancellationToken);
}
