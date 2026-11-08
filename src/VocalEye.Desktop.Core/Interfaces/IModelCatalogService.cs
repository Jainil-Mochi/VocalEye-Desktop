using VocalEye.Desktop.Core.DTOs;

namespace VocalEye.Desktop.Core.Interfaces;

/// <summary>GET /api/models. An empty list means first-run setup is needed.</summary>
public interface IModelCatalogService
{
    Task<IReadOnlyList<ModelInfoDto>> GetModelsAsync(CancellationToken cancellationToken);
}
