using FluentAssertions;
using VocalEye.Desktop.App.ViewModels;
using VocalEye.Desktop.Core.DTOs;
using Xunit;

namespace VocalEye.Desktop.UnitTests;

public class ModelOptionViewModelTests
{
    private static ModelOptionViewModel Option(string provider, string model, bool tools = true) =>
        new(new ModelInfoDto { Provider = provider, Model = model, DisplayName = model, SupportsTools = tools });

    [Fact]
    public void Normal_tool_capable_model_has_no_warning() => Option("groq", "llama-3.3-70b").HasWarning.Should().BeFalse();

    [Fact]
    public void Gemini_3_warns_about_tool_calls() =>
        Option("gemini", "gemini-3-pro").Warning.Should().Contain("Gemini 3");

    [Fact]
    public void Model_without_tool_support_warns() =>
        Option("ollama", "tiny", tools: false).Warning.Should().Contain("can't use tools");

    [Theory]
    [InlineData("groq/llama", true, "groq", "llama")]
    [InlineData("azure/gpt-4o/mini", true, "azure", "gpt-4o/mini")]
    [InlineData("noslash", false, "", "")]
    [InlineData("/x", false, "", "")]
    [InlineData("x/", false, "", "")]
    public void Key_parsing(string key, bool ok, string provider, string model)
    {
        ModelOptionViewModel.TryParseKey(key, out var p, out var m).Should().Be(ok);
        p.Should().Be(provider);
        m.Should().Be(model);
    }

    [Fact]
    public void Missing_display_name_falls_back_to_the_model_id() =>
        new ModelOptionViewModel(new ModelInfoDto { Provider = "p", Model = "m1" }).DisplayName.Should().Be("m1");
}
