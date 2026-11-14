using System.Text;
using FluentAssertions;
using VocalEye.Desktop.Core.Settings;
using VocalEye.Desktop.Infrastructure;
using Xunit;

namespace VocalEye.Desktop.UnitTests;

public sealed class StorageTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "vocaleye-tests-" + Guid.NewGuid().ToString("N"));

    public StorageTests() => Directory.CreateDirectory(_dir);
    public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } }

    [Fact]
    public async Task Settings_round_trip_including_email_and_apps()
    {
        var store = new JsonFileSettingsStore(Path.Combine(_dir, "s.json"));
        await store.SaveAsync(new AppSettings
        {
            OutputDirectory = @"D:\Out", DefaultProvider = "groq", DefaultModel = "m", DesktopCommandsEnabled = false,
            CustomAllowedApps = [new AllowedAppSetting { Name = "firefox", Executable = "firefox.exe" }],
            Email = new EmailSettings { Host = "smtp.x.com", Port = 2525, AllowedRecipientDomains = ["a.com"] },
            ConversationModels = { ["id1"] = "groq/m" }
        });

        var loaded = await store.LoadAsync();
        loaded.OutputDirectory.Should().Be(@"D:\Out");
        loaded.DesktopCommandsEnabled.Should().BeFalse();
        loaded.CustomAllowedApps.Should().ContainSingle().Which.Executable.Should().Be("firefox.exe");
        loaded.Email.Port.Should().Be(2525);
        loaded.Email.AllowedRecipientDomains.Should().Equal("a.com");
        loaded.ConversationModels["id1"].Should().Be("groq/m");
    }

    [Fact]
    public async Task Missing_or_corrupt_settings_file_gives_defaults_and_keeps_the_bad_copy()
    {
        var path = Path.Combine(_dir, "s.json");
        var store = new JsonFileSettingsStore(path);
        (await store.LoadAsync()).DesktopCommandsEnabled.Should().BeTrue();

        await File.WriteAllTextAsync(path, "{ not json");
        (await store.LoadAsync()).Email.Port.Should().Be(587);
        File.Exists(path + ".bad").Should().BeTrue();
    }

    [Fact]
    public async Task Secrets_round_trip_and_the_file_never_contains_the_plain_text()
    {
        var path = Path.Combine(_dir, "secrets.bin");
        var store = new DpapiSecretStore(path);
        await store.SetAsync("provider:groq", "gsk_super_secret_value");
        await store.SetAsync("email:password", "hunter2-hunter2");

        (await store.GetAsync("provider:groq")).Should().Be("gsk_super_secret_value");
        (await store.ContainsAsync("email:password")).Should().BeTrue();

        var raw = Encoding.UTF8.GetString(await File.ReadAllBytesAsync(path));
        raw.Should().NotContain("gsk_super_secret_value").And.NotContain("hunter2");

        // A new instance (like an app restart) still reads them.
        (await new DpapiSecretStore(path).GetAsync("provider:groq")).Should().Be("gsk_super_secret_value");
    }

    [Fact]
    public async Task Deleting_a_secret_removes_it()
    {
        var store = new DpapiSecretStore(Path.Combine(_dir, "secrets.bin"));
        await store.SetAsync("k", "v");
        await store.DeleteAsync("k");
        (await store.ContainsAsync("k")).Should().BeFalse();
        (await store.GetAsync("k")).Should().BeNull();
    }

    [Fact]
    public async Task Unreadable_secrets_file_starts_empty_instead_of_crashing()
    {
        var path = Path.Combine(_dir, "secrets.bin");
        await File.WriteAllBytesAsync(path, [1, 2, 3, 4, 5]);
        var store = new DpapiSecretStore(path);

        (await store.GetAsync("anything")).Should().BeNull();
        File.Exists(path + ".bad").Should().BeTrue();
        await store.SetAsync("k", "v"); // and it is usable again
        (await store.GetAsync("k")).Should().Be("v");
    }

    [Fact]
    public void Folder_probe_accepts_a_writable_folder_and_rejects_relative_or_network_paths()
    {
        var probe = new DirectoryFolderProbe();
        probe.CheckWritable(Path.Combine(_dir, "out")).Should().BeNull();
        Directory.Exists(Path.Combine(_dir, "out")).Should().BeTrue();
        probe.CheckWritable(@"relative\path").Should().NotBeNull();
        probe.CheckWritable(@"\\server\share").Should().NotBeNull();
    }
}
