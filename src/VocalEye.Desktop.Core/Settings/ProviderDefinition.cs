namespace VocalEye.Desktop.Core.Settings;

public sealed record ProviderDefinition(string Id, string DisplayName, bool RequiresApiKey, string Hint);
