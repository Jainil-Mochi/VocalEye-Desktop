using System.Text.Json.Serialization;

namespace VocalEye.Desktop.Core.Settings;

/// <summary>How much the interface animates. Windows' own "Show animations" setting always wins over this.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MotionMode
{
    Expressive = 0,
    Subtle = 1,
    Off = 2
}
