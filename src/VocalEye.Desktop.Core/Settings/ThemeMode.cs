using System.Text.Json.Serialization;

namespace VocalEye.Desktop.Core.Settings;

/// <summary>Which colour theme to use. System follows the Windows "app mode" setting.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ThemeMode
{
    Dark = 0,
    Light = 1,
    System = 2
}
