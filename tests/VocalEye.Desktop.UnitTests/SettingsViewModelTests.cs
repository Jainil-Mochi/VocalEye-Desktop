using FluentAssertions;
using Moq;
using VocalEye.Desktop.App.Services;
using VocalEye.Desktop.App.ViewModels;
using VocalEye.Desktop.Core.DTOs;
using VocalEye.Desktop.Core.Exceptions;
using VocalEye.Desktop.Core.Interfaces;
using VocalEye.Desktop.Core.Settings;
using Xunit;

namespace VocalEye.Desktop.UnitTests;

public class SettingsViewModelTests
{
    private readonly Mock<ISettingsStore> _settings = new();
    private readonly Mock<ISecretStore> _secrets = new();
    private readonly Mock<IBackendRestarter> _restarter = new();
    private readonly Mock<IModelCatalogService> _models = new();
    private readonly Mock<IToolCatalogService> _tools = new();
    private readonly Mock<IChatService> _chat = new();
    private readonly Mock<IEmailTester> _email = new();
    private readonly Mock<IFolderProbe> _probe = new();
    private readonly Mock<IFolderPicker> _picker = new();
    private readonly AppSettings _stored = new();
    private AppSettings? _lastSaved;

    public SettingsViewModelTests()
    {
        _settings.Setup(s => s.LoadAsync(It.IsAny<CancellationToken>())).ReturnsAsync(_stored);
        _settings.Setup(s => s.SaveAsync(It.IsAny<AppSettings>(), It.IsAny<CancellationToken>()))
                 .Callback<AppSettings, CancellationToken>((a, _) => _lastSaved = a).Returns(Task.CompletedTask);
        _restarter.Setup(r => r.RestartAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _models.Setup(m => m.GetModelsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ModelInfoDto>());
        _tools.Setup(t => t.GetToolsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(
            [new ToolDto { Name = "send_email", Description = "d", Risk = "Destructive" }]);
    }

    private SettingsViewModel Vm() => new(_settings.Object, _secrets.Object, _restarter.Object, _models.Object,
        _tools.Object, _chat.Object, _email.Object, _probe.Object, _picker.Object);

    private static ProviderSettingsViewModel Provider(SettingsViewModel vm, string id) => vm.Providers.First(p => p.Id == id);

    [Fact]
    public async Task Load_fills_the_screen_and_shows_which_keys_are_saved_without_reading_their_values()
    {
        _stored.OutputDirectory = @"D:\Out";
        _stored.Email = new EmailSettings { Host = "smtp.x.com", Port = 2525, AllowedRecipientDomains = ["a.com", "b.org"] };
        _stored.CustomAllowedApps = [new AllowedAppSetting { Name = "firefox", Executable = "firefox.exe" }];
        _secrets.Setup(s => s.ContainsAsync(SecretKeys.Provider("groq"), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var vm = Vm();

        await vm.OpenAsync("Email");

        vm.SelectedSection.Should().Be("Email");
        vm.OutputDirectory.Should().Be(@"D:\Out");
        vm.EmailHost.Should().Be("smtp.x.com");
        vm.EmailAllowedDomains.Should().Be("a.com, b.org");
        vm.CustomApps.Should().ContainSingle();
        vm.Tools.Should().ContainSingle().Which.RiskKey.Should().Be("Destructive");
        Provider(vm, "groq").HasSavedKey.Should().BeTrue();
        Provider(vm, "openai").HasSavedKey.Should().BeFalse();
        _secrets.Verify(s => s.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Save_stores_only_typed_keys_clears_the_boxes_restarts_and_reports_the_result()
    {
        _models.Setup(m => m.GetModelsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(
            [new ModelInfoDto { Provider = "groq", Model = "llama", DisplayName = "Llama", IsDefault = true }]);
        var vm = Vm();
        await vm.OpenAsync();
        Provider(vm, "groq").NewKey = "  gsk_secret  ";
        bool? applied = null;
        vm.SettingsApplied += (_, ready) => applied = ready;

        await vm.SaveCommand.ExecuteAsync(null);

        _secrets.Verify(s => s.SetAsync(SecretKeys.Provider("groq"), "gsk_secret", It.IsAny<CancellationToken>()), Times.Once);
        _secrets.Verify(s => s.SetAsync(SecretKeys.Provider("openai"), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        Provider(vm, "groq").NewKey.Should().BeEmpty();
        Provider(vm, "groq").HasSavedKey.Should().BeTrue();
        _restarter.Verify(r => r.RestartAsync(It.IsAny<CancellationToken>()), Times.Once);
        applied.Should().BeTrue();
        vm.StatusMessage.Should().Contain("1 model").And.NotContain("gsk_secret");
        Provider(vm, "groq").IsAvailable.Should().BeTrue();
    }

    [Fact]
    public async Task Save_never_writes_a_secret_into_the_settings_file()
    {
        var vm = Vm();
        await vm.OpenAsync();
        Provider(vm, "groq").NewKey = "gsk_secret";
        vm.NewEmailPassword = "hunter2";
        vm.EmailHost = "smtp.x.com";
        vm.EmailFromAddress = "me@x.com";

        await vm.SaveCommand.ExecuteAsync(null);

        var json = System.Text.Json.JsonSerializer.Serialize(_lastSaved);
        json.Should().NotContain("gsk_secret").And.NotContain("hunter2");
        _secrets.Verify(s => s.SetAsync(SecretKeys.EmailPassword, "hunter2", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Removing_a_saved_key_deletes_it_on_save()
    {
        _secrets.Setup(s => s.ContainsAsync(SecretKeys.Provider("groq"), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var vm = Vm();
        await vm.OpenAsync();

        vm.ClearKeyCommand.Execute(Provider(vm, "groq"));
        Provider(vm, "groq").KeyStatus.Should().Contain("removed");
        await vm.SaveCommand.ExecuteAsync(null);

        _secrets.Verify(s => s.DeleteAsync(SecretKeys.Provider("groq"), It.IsAny<CancellationToken>()), Times.Once);
        Provider(vm, "groq").HasSavedKey.Should().BeFalse();
    }

    [Theory]
    [InlineData("folder", "relative\\path", null, null)]
    [InlineData("ollama", null, "localhost:11434", null)]
    [InlineData("port", null, null, "0")]
    public async Task Invalid_values_stop_the_save_before_anything_is_written_or_restarted(string kind, string? folder, string? ollama, string? port)
    {
        var vm = Vm();
        await vm.OpenAsync();
        if (folder is not null) vm.OutputDirectory = folder;
        if (ollama is not null) vm.OllamaEndpoint = ollama;
        if (port is not null) { vm.EmailHost = "smtp.x.com"; vm.EmailFromAddress = "me@x.com"; vm.EmailPort = int.Parse(port); }

        await vm.SaveCommand.ExecuteAsync(null);

        vm.HasValidationMessage.Should().BeTrue(kind);
        _settings.Verify(s => s.SaveAsync(It.IsAny<AppSettings>(), It.IsAny<CancellationToken>()), Times.Never);
        _restarter.Verify(r => r.RestartAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Backend_that_does_not_come_back_is_reported_honestly()
    {
        _restarter.Setup(r => r.RestartAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var vm = Vm();
        await vm.OpenAsync();
        bool? applied = null;
        vm.SettingsApplied += (_, ready) => applied = ready;

        await vm.SaveCommand.ExecuteAsync(null);

        applied.Should().BeFalse();
        vm.StatusMessage.Should().Contain("didn't come back");
    }

    [Fact]
    public async Task Testing_a_provider_that_the_backend_does_not_list_asks_to_save_first_without_calling_the_model()
    {
        var vm = Vm();
        await vm.OpenAsync();

        await vm.TestProviderCommand.ExecuteAsync(Provider(vm, "groq"));

        Provider(vm, "groq").StatusText.Should().Contain("Enter a key");
        _chat.Verify(c => c.StreamMessageAsync(It.IsAny<ChatRequestDto>(), It.IsAny<Action<string>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Testing_an_available_provider_uses_its_model_then_deletes_the_test_chat()
    {
        _models.Setup(m => m.GetModelsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            new ModelInfoDto { Provider = "groq", Model = "small", DisplayName = "Small" },
            new ModelInfoDto { Provider = "groq", Model = "big", DisplayName = "Big", IsDefault = true }
        ]);
        ChatRequestDto? sent = null;
        _chat.Setup(c => c.StreamMessageAsync(It.IsAny<ChatRequestDto>(), It.IsAny<Action<string>>(), It.IsAny<CancellationToken>()))
             .Returns<ChatRequestDto, Action<string>, CancellationToken>((r, _, _) =>
             {
                 sent = r;
                 return Task.FromResult(new ChatCompletedDto { Reply = "pong" });
             });
        var vm = Vm();
        await vm.OpenAsync();

        await vm.TestProviderCommand.ExecuteAsync(Provider(vm, "groq"));

        sent!.Model!.Model.Should().Be("big");
        Provider(vm, "groq").StatusText.Should().StartWith("Works");
        _chat.Verify(c => c.DeleteConversationAsync(sent.ConversationId!.Value, It.IsAny<CancellationToken>()), Times.Once);
        Provider(vm, "groq").IsTesting.Should().BeFalse();
    }

    [Fact]
    public async Task A_failing_provider_test_shows_the_friendly_reason()
    {
        _models.Setup(m => m.GetModelsAsync(It.IsAny<CancellationToken>())).ReturnsAsync([new ModelInfoDto { Provider = "groq", Model = "m" }]);
        _chat.Setup(c => c.StreamMessageAsync(It.IsAny<ChatRequestDto>(), It.IsAny<Action<string>>(), It.IsAny<CancellationToken>()))
             .ThrowsAsync(new ChatApiException(ChatApiErrorKind.Http, "Model call failed", "401 invalid api key", System.Net.HttpStatusCode.BadGateway));
        var vm = Vm();
        await vm.OpenAsync();

        await vm.TestProviderCommand.ExecuteAsync(Provider(vm, "groq"));

        Provider(vm, "groq").StatusText.Should().StartWith("Didn't work").And.Contain("model call failed");
    }

    [Fact]
    public async Task Email_test_uses_the_saved_password_when_none_is_typed()
    {
        _secrets.Setup(s => s.GetAsync(SecretKeys.EmailPassword, It.IsAny<CancellationToken>())).ReturnsAsync("saved-pass");
        _email.Setup(e => e.SendTestAsync(It.IsAny<EmailSettings>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((string?)null);
        var vm = Vm();
        await vm.OpenAsync();
        vm.EmailHost = "smtp.x.com";
        vm.EmailFromAddress = "me@x.com";

        await vm.TestEmailCommand.ExecuteAsync(null);

        _email.Verify(e => e.SendTestAsync(It.Is<EmailSettings>(s => s.Host == "smtp.x.com"), "saved-pass", It.IsAny<CancellationToken>()), Times.Once);
        vm.EmailStatus.Should().Contain("Test email sent to me@x.com");
    }

    [Fact]
    public async Task Email_test_without_a_server_does_not_call_the_tester()
    {
        var vm = Vm();
        await vm.OpenAsync();
        await vm.TestEmailCommand.ExecuteAsync(null);
        vm.EmailStatus.Should().Contain("Enter the SMTP server");
        _email.Verify(e => e.SendTestAsync(It.IsAny<EmailSettings>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("firefox", "firefox.exe", true)]
    [InlineData("my app", @"C:\Program Files\App\app.exe", true)]
    [InlineData("", "x.exe", false)]
    [InlineData("bad;name", "x.exe", false)]
    [InlineData("tool", "x.exe & calc", false)]
    [InlineData("tool", "-flag", false)]
    [InlineData("Notepad", "np.exe", false)]      // already built in
    public async Task Adding_an_allowed_app_is_validated(string name, string exe, bool accepted)
    {
        var vm = Vm();
        await vm.OpenAsync();
        vm.NewAppName = name;
        vm.NewAppExecutable = exe;

        vm.AddAppCommand.Execute(null);

        (vm.CustomApps.Count == 1).Should().Be(accepted);
    }

    [Fact]
    public async Task Duplicate_and_removed_apps()
    {
        var vm = Vm();
        await vm.OpenAsync();
        vm.NewAppName = "firefox"; vm.NewAppExecutable = "firefox.exe";
        vm.AddAppCommand.Execute(null);
        vm.NewAppName = "FireFox"; vm.NewAppExecutable = "other.exe";
        vm.AddAppCommand.Execute(null);
        vm.CustomApps.Should().HaveCount(1);

        vm.RemoveAppCommand.Execute(vm.CustomApps[0]);
        vm.CustomApps.Should().BeEmpty();
    }

    [Fact]
    public async Task Folder_browse_default_and_test()
    {
        _picker.Setup(p => p.PickFolder(It.IsAny<string?>())).Returns(@"E:\Docs");
        _probe.Setup(p => p.CheckWritable(@"E:\Docs")).Returns((string?)null);
        var vm = Vm();
        await vm.OpenAsync();

        vm.BrowseFolderCommand.Execute(null);
        vm.OutputDirectory.Should().Be(@"E:\Docs");
        vm.TestFolderCommand.Execute(null);
        vm.FolderStatus.Should().Contain("works");

        _probe.Setup(p => p.CheckWritable(@"E:\Docs")).Returns("Access denied");
        vm.TestFolderCommand.Execute(null);
        vm.FolderStatus.Should().Be("Access denied");

        vm.UseDefaultFolderCommand.Execute(null);
        vm.OutputDirectory.Should().BeEmpty();
    }

    [Fact]
    public async Task Settings_work_while_the_backend_is_down()
    {
        _models.Setup(m => m.GetModelsAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new ChatApiException(ChatApiErrorKind.Network, "down"));
        _tools.Setup(t => t.GetToolsAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new ChatApiException(ChatApiErrorKind.Network, "down"));
        var vm = Vm();

        await vm.OpenAsync();

        vm.IsLoading.Should().BeFalse();
        vm.AvailableModels.Should().BeEmpty();
        vm.Providers.Should().HaveCount(5);
    }

    [Fact]
    public async Task Close_raises_the_event()
    {
        var vm = Vm();
        var closed = false;
        vm.CloseRequested += (_, _) => closed = true;
        vm.CloseCommand.Execute(null);
        closed.Should().BeTrue();
        await Task.CompletedTask;
    }
}
