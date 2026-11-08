namespace VocalEye.Desktop.Core.Settings;

/// <summary>The providers the bundled backend ships with. Azure OpenAI needs endpoint and model settings and is not offered here yet.</summary>
public static class ProviderCatalog
{
    public static IReadOnlyList<ProviderDefinition> All { get; } =
    [
        new("groq", "Groq", true, "Fast hosted models. Recommended while tool calls matter."),
        new("gemini", "Google Gemini", true, "Gemini 3 models can fail on tool calls; older Gemini models work."),
        new("openai", "OpenAI", true, "GPT models."),
        new("anthropic", "Anthropic", true, "Claude models."),
        new("ollama", "Ollama (local)", false, "Runs on your PC. Needs Ollama installed; the default address is usually fine.")
    ];
}
