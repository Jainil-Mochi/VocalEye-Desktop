using System.Text.Json;

namespace VocalEye.Desktop.Core.Backend;

/// <summary>
/// What the running backend says about itself (GET /api/info, slice B3). Read tolerantly: any field the backend
/// doesn't send stays null, and several likely spellings are accepted.
/// </summary>
public sealed record BackendInfoSnapshot(
    string? OutputFolder,
    bool? EmailConfigured,
    bool? DesktopCommandsEnabled,
    IReadOnlyList<string>? Providers)
{
    public static BackendInfoSnapshot FromJson(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object) return new BackendInfoSnapshot(null, null, null, null);

        var output = FindString(root, "outputFolder", "outputDirectory", "outputDir")
                     ?? root.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.String
                            && p.Name.Contains("output", StringComparison.OrdinalIgnoreCase))
                        .Select(p => p.Value.GetString()).FirstOrDefault();

        return new BackendInfoSnapshot(
            output,
            FindBool(root, "emailConfigured"),
            FindBool(root, "desktopCommandEnabled", "desktopCommandsEnabled"),
            FindStringList(root, "providers", "configuredProviders", "providerNames"));
    }

    private static JsonElement? Find(JsonElement obj, params string[] names)
    {
        foreach (var property in obj.EnumerateObject())
            if (names.Any(n => string.Equals(n, property.Name, StringComparison.OrdinalIgnoreCase)))
                return property.Value;
        return null;
    }

    private static string? FindString(JsonElement obj, params string[] names) =>
        Find(obj, names) is { ValueKind: JsonValueKind.String } v ? v.GetString() : null;

    private static bool? FindBool(JsonElement obj, params string[] names) =>
        Find(obj, names) is { } v && v.ValueKind is JsonValueKind.True or JsonValueKind.False ? v.GetBoolean() : null;

    private static IReadOnlyList<string>? FindStringList(JsonElement obj, params string[] names)
    {
        if (Find(obj, names) is not { ValueKind: JsonValueKind.Array } array) return null;
        return array.EnumerateArray().Select(e => e.ValueKind == JsonValueKind.String ? e.GetString() : null)
                    .Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!).ToList();
    }
}
