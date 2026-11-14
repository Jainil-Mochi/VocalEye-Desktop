using FluentAssertions;
using Moq;
using VocalEye.Desktop.Core.Backend;
using VocalEye.Desktop.Core.Interfaces;
using VocalEye.Desktop.Core.Settings;
using Xunit;


namespace VocalEye.Desktop.UnitTests;

public class BackendEnvironmentTests
{
    private static readonly Dictionary<string, string> NoSecrets = [];

    [Fact]
    public void Nothing_set_emits_only_the_desktop_command_switch_so_backend_defaults_stay()
    {
        var env = BackendEnvironmentBuilder.Build(new AppSettings(), NoSecrets);
        env.Should().ContainSingle().Which.Should().Be(new KeyValuePair<string, string>("Tools__Desktop__ExecuteLocally", "true"));
    }

    [Fact]
    public void Provider_keys_use_the_double_underscore_names_and_blank_keys_are_skipped()
    {
        var env = BackendEnvironmentBuilder.Build(new AppSettings(), new Dictionary<string, string>
        {
            [SecretKeys.Provider("groq")] = "  gsk_abc  ",
            [SecretKeys.Provider("openai")] = "   "
        });
        env["Llm__Providers__groq__ApiKey"].Should().Be("gsk_abc");
        env.Should().NotContainKey("Llm__Providers__openai__ApiKey");
    }

    [Fact]
    public void Default_model_output_folder_and_ollama_endpoint_are_mapped()
    {
        var env = BackendEnvironmentBuilder.Build(new AppSettings
        {
            DefaultProvider = "groq", DefaultModel = "llama-3.3-70b-versatile",
            OutputDirectory = @"D:\Out", OllamaEndpoint = "http://localhost:11434"
        }, NoSecrets);

        env["Llm__Default__Provider"].Should().Be("groq");
        env["Llm__Default__Model"].Should().Be("llama-3.3-70b-versatile");
        env["Tools__Output__OutputDirectory"].Should().Be(@"D:\Out");
        env["Llm__Providers__ollama__Endpoint"].Should().Be("http://localhost:11434");
    }

    [Fact]
    public void A_default_provider_without_a_model_is_not_emitted()
    {
        var env = BackendEnvironmentBuilder.Build(new AppSettings { DefaultProvider = "groq" }, NoSecrets);
        env.Keys.Should().NotContain(k => k.StartsWith("Llm__Default"));
    }

    [Fact]
    public void Email_settings_password_and_domains_are_mapped_only_when_configured()
    {
        var settings = new AppSettings
        {
            Email = new EmailSettings
            {
                Host = "smtp.gmail.com", Port = 587, UseStartTls = true, Username = "me@gmail.com",
                FromAddress = "me@gmail.com", FromName = "Me", AllowedRecipientDomains = ["example.com", " corp.org "]
            }
        };
        var env = BackendEnvironmentBuilder.Build(settings, new Dictionary<string, string> { [SecretKeys.EmailPassword] = "app-pass" });

        env["Tools__Email__Host"].Should().Be("smtp.gmail.com");
        env["Tools__Email__Port"].Should().Be("587");
        env["Tools__Email__UseStartTls"].Should().Be("true");
        env["Tools__Email__Password"].Should().Be("app-pass");
        env["Tools__Email__AllowedRecipientDomains__0"].Should().Be("example.com");
        env["Tools__Email__AllowedRecipientDomains__1"].Should().Be("corp.org");

        BackendEnvironmentBuilder.Build(new AppSettings(), NoSecrets).Keys.Should().NotContain(k => k.StartsWith("Tools__Email"));
    }

    [Fact]
    public void Custom_apps_and_the_desktop_switch_are_mapped()
    {
        var env = BackendEnvironmentBuilder.Build(new AppSettings
        {
            DesktopCommandsEnabled = false,
            CustomAllowedApps = [new AllowedAppSetting { Name = "firefox", Executable = "firefox.exe" }]
        }, NoSecrets);
        env["Tools__Desktop__ExecuteLocally"].Should().Be("false");
        env["Tools__Desktop__AllowedApps__firefox"].Should().Be("firefox.exe");
    }

    [Fact]
    public async Task Applier_sets_wanted_variables_and_removes_ones_that_are_no_longer_wanted()
    {
        var settings = new Mock<ISettingsStore>();
        var secrets = new Mock<ISecretStore>();
        var current = new AppSettings();
        settings.Setup(s => s.LoadAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => current);
        secrets.Setup(s => s.GetAsync(SecretKeys.Provider("groq"), It.IsAny<CancellationToken>())).ReturnsAsync("gsk_1");

        var vars = new Dictionary<string, string?>();
        var applier = new BackendEnvironmentApplier(settings.Object, secrets.Object, (n, v) => vars[n] = v);

        await applier.ApplyCurrentAsync();
        vars["Llm__Providers__groq__ApiKey"].Should().Be("gsk_1");

        // The user deletes the key: the variable must be cleared, not left behind.
        secrets.Setup(s => s.GetAsync(SecretKeys.Provider("groq"), It.IsAny<CancellationToken>())).ReturnsAsync((string?)null);
        await applier.ApplyCurrentAsync();
        vars["Llm__Providers__groq__ApiKey"].Should().BeNull();
    }
}
