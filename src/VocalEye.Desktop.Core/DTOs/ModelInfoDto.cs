namespace VocalEye.Desktop.Core.DTOs;

/// <summary>Item returned by GET /api/models: a model the user can pick (only providers that have a key).</summary>
public sealed class ModelInfoDto
{
    public string Provider { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public string? DisplayName { get; init; }
    public bool SupportsTools { get; init; }
    public bool SupportsStreaming { get; init; }
    public bool SupportsVision { get; init; }
    public bool IsDefault { get; init; }
}
