using VocalEye.Desktop.Core.DTOs;

namespace VocalEye.Desktop.App.ViewModels;

/// <summary>One entry of the model picker, with a warning when the model is a poor fit for tools.</summary>
public sealed class ModelOptionViewModel
{
    public ModelOptionViewModel(ModelInfoDto dto)
    {
        Provider = dto.Provider;
        Model = dto.Model;
        DisplayName = string.IsNullOrWhiteSpace(dto.DisplayName) ? dto.Model : dto.DisplayName!;
        SupportsTools = dto.SupportsTools;
        SupportsVision = dto.SupportsVision;
        IsDefault = dto.IsDefault;
    }

    public string Provider { get; }
    public string Model { get; }
    public string DisplayName { get; }
    public bool SupportsTools { get; }
    public bool SupportsVision { get; }
    public bool IsDefault { get; }

    public string Key => $"{Provider}/{Model}";
    public string Label => $"{DisplayName}  ·  {Provider}";

    /// <summary>Known limits the user should see before picking the model. Empty when there is nothing to warn about.</summary>
    public string Warning
    {
        get
        {
            if (!SupportsTools) return "This model can't use tools, so it can't create files, send email or open apps.";
            if (Provider.Equals("gemini", StringComparison.OrdinalIgnoreCase) && Model.Contains("gemini-3", StringComparison.OrdinalIgnoreCase))
                return "Tool calls can fail on Gemini 3 models (known limit). Use a Groq or older Gemini model when you need tools.";
            return string.Empty;
        }
    }
    public bool HasWarning => Warning.Length > 0;

    public static bool TryParseKey(string? key, out string provider, out string model)
    {
        provider = model = string.Empty;
        var slash = key?.IndexOf('/') ?? -1;
        if (key is null || slash <= 0 || slash == key.Length - 1) return false;
        provider = key[..slash];
        model = key[(slash + 1)..];
        return true;
    }
}
