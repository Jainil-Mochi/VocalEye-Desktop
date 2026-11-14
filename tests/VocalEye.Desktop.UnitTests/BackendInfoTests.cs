using System.Net;
using System.Text.Json;
using FluentAssertions;
using Moq;
using VocalEye.Desktop.App.Services;
using VocalEye.Desktop.App.ViewModels;
using VocalEye.Desktop.Core.Backend;
using VocalEye.Desktop.Core.DTOs;
using VocalEye.Desktop.Core.Exceptions;
using VocalEye.Desktop.Core.Interfaces;
using VocalEye.Desktop.Core.Settings;
using Xunit;


namespace VocalEye.Desktop.UnitTests;

public class BackendInfoTests
{
    private static BackendInfoSnapshot Parse(string json) => BackendInfoSnapshot.FromJson(JsonDocument.Parse(json).RootElement);

    [Fact]
    public void Info_is_read_tolerantly_with_the_documented_field_names()
    {
        var info = Parse("""{"version":"1.0","outputFolder":"C:\\Docs\\VocalEye","emailConfigured":true,"desktopCommandEnabled":false,"providers":["groq","gemini"]}""");

        info.OutputFolder.Should().Be(@"C:\Docs\VocalEye");
        info.EmailConfigured.Should().BeTrue();
        info.DesktopCommandsEnabled.Should().BeFalse();
        info.Providers.Should().Equal("groq", "gemini");
    }

    [Fact]
    public void Missing_or_oddly_named_fields_become_null_instead_of_failing()
    {
        Parse("""{"version":"1.0"}""").Should().Be(new BackendInfoSnapshot(null, null, null, null));
        Parse("""{"toolsOutputPath":"D:\\x"}""").OutputFolder.Should().Be(@"D:\x");   // any string field with "output" in its name
        Parse("[]").OutputFolder.Should().BeNull();
    }

    // ---- Settings screen: does the running backend match what was saved? ----

    private readonly Mock<ISettingsStore> _settings = new();
    private readonly Mock<IBackendInfoService> _info = new();
    private readonly AppSettings _stored = new();

    private SettingsViewModel Vm()
    {
        _settings.Setup(s => s.LoadAsync(It.IsAny<CancellationToken>())).ReturnsAsync(_stored);
        var models = new Mock<IModelCatalogService>();
        models.Setup(m => m.GetModelsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ModelInfoDto>());
        var tools = new Mock<IToolCatalogService>();
        tools.Setup(t => t.GetToolsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ToolDto>());
        return new SettingsViewModel(_settings.Object, Mock.Of<ISecretStore>(), Mock.Of<IBackendRestarter>(), models.Object, tools.Object,
            Mock.Of<IChatService>(), Mock.Of<IEmailTester>(), Mock.Of<IFolderProbe>(), Mock.Of<IFolderPicker>(), _info.Object);
    }

    [Fact]
    public async Task Different_output_folder_on_the_backend_is_called_out_with_the_likely_cause()
    {
        _stored.OutputDirectory = @"D:\MyFiles";
        _info.Setup(i => i.GetBackendInfoAsync(It.IsAny<CancellationToken>()))
             .ReturnsAsync(new BackendInfoSnapshot(@"C:\Users\me\Documents\VocalEye", null, null, null));
        var vm = Vm();

        await vm.OpenAsync();

        vm.HasBackendWarning.Should().BeTrue();
        vm.BackendWarning.Should().Contain(@"C:\Users\me\Documents\VocalEye").And.Contain(@"D:\MyFiles").And.Contain("LaunchBackend");
        vm.BackendInfoText.Should().Contain("output folder");
    }

    [Fact]
    public async Task Matching_folder_ignoring_case_and_trailing_slash_gives_no_warning()
    {
        _stored.OutputDirectory = @"d:\myfiles\";
        _info.Setup(i => i.GetBackendInfoAsync(It.IsAny<CancellationToken>()))
             .ReturnsAsync(new BackendInfoSnapshot(@"D:\MyFiles", null, null, null));
        var vm = Vm();

        await vm.OpenAsync();

        vm.HasBackendWarning.Should().BeFalse();
    }

    [Fact]
    public async Task Email_saved_here_but_missing_on_the_backend_is_called_out()
    {
        _stored.Email = new EmailSettings { Host = "smtp.gmail.com", FromAddress = "me@gmail.com" };
        _info.Setup(i => i.GetBackendInfoAsync(It.IsAny<CancellationToken>()))
             .ReturnsAsync(new BackendInfoSnapshot(null, false, null, null));
        var vm = Vm();

        await vm.OpenAsync();

        vm.BackendWarning.Should().Contain("no email settings");
    }

    [Fact]
    public async Task Backend_without_an_info_endpoint_just_shows_a_note_and_no_false_alarm()
    {
        _stored.OutputDirectory = @"D:\MyFiles";
        _info.Setup(i => i.GetBackendInfoAsync(It.IsAny<CancellationToken>()))
             .ThrowsAsync(new ChatApiException(ChatApiErrorKind.Http, "Not Found", null, HttpStatusCode.NotFound));
        var vm = Vm();

        await vm.OpenAsync();

        vm.HasBackendWarning.Should().BeFalse();
        vm.BackendInfoText.Should().Contain("Couldn't read");
    }
}
