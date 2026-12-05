using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net.Mail;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VocalEye.Desktop.App.Services;
using VocalEye.Desktop.Core.Backend;
using VocalEye.Desktop.Core.DTOs;
using VocalEye.Desktop.Core.Exceptions;
using VocalEye.Desktop.Core.Interfaces;
using VocalEye.Desktop.Core.Settings;

namespace VocalEye.Desktop.App.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    public static readonly IReadOnlyList<string> BuiltInApps =
        ["notepad", "calculator", "paint", "file explorer", "chrome", "edge", "word", "excel", "powerpoint"];

    private static readonly char[] ForbiddenExecutableChars = ['"', '<', '>', '|', '&', ';', '\r', '\n'];

    private readonly ISettingsStore _settings;
    private readonly ISecretStore _secrets;
    private readonly IBackendRestarter _restarter;
    private readonly IModelCatalogService _modelCatalog;
    private readonly IToolCatalogService _toolCatalog;
    private readonly IChatService _chat;
    private readonly IEmailTester _emailTester;
    private readonly IFolderProbe _folderProbe;
    private readonly IFolderPicker _folderPicker;
    private readonly IBackendInfoService? _backendInfo;
    private readonly IToastService? _toasts;

    public SettingsViewModel(ISettingsStore settings, ISecretStore secrets, IBackendRestarter restarter,
        IModelCatalogService modelCatalog, IToolCatalogService toolCatalog, IChatService chat,
        IEmailTester emailTester, IFolderProbe folderProbe, IFolderPicker folderPicker,
        IBackendInfoService? backendInfo = null, PreferencesViewModel? preferences = null,
        IToastService? toasts = null)
    {
        _toasts = toasts;
        _backendInfo = backendInfo;
        Preferences = preferences;
        _settings = settings;
        _secrets = secrets;
        _restarter = restarter;
        _modelCatalog = modelCatalog;
        _toolCatalog = toolCatalog;
        _chat = chat;
        _emailTester = emailTester;
        _folderProbe = folderProbe;
        _folderPicker = folderPicker;

        foreach (var definition in ProviderCatalog.All) Providers.Add(new ProviderSettingsViewModel(definition));
    }

    public IReadOnlyList<string> Sections { get; } = ["Models", "Email", "Tools", "Folders", "General"];

    /// <summary>Settings → General (theme, tray, notifications, shortcut). Null in tests that don't need it.</summary>
    public PreferencesViewModel? Preferences { get; }
    public ObservableCollection<ProviderSettingsViewModel> Providers { get; } = [];
    public ObservableCollection<ModelOptionViewModel> AvailableModels { get; } = [];
    public ObservableCollection<ToolInfoViewModel> Tools { get; } = [];
    public ObservableCollection<AllowedAppViewModel> CustomApps { get; } = [];
    public string BuiltInAppsText { get; } = string.Join(", ", BuiltInApps);

    /// <summary>Raised when the user leaves Settings.</summary>
    public event EventHandler? CloseRequested;
    /// <summary>Raised after Save finished; the argument says whether the backend is running again.</summary>
    public event EventHandler<bool>? SettingsApplied;

    [ObservableProperty] private string _selectedSection = "Models";

    // Models
    [ObservableProperty] private string _ollamaEndpoint = string.Empty;
    [ObservableProperty] private ModelOptionViewModel? _selectedDefaultModel;

    // Email
    [ObservableProperty] private string _emailHost = string.Empty;
    [ObservableProperty] private int _emailPort = 587;
    [ObservableProperty] private bool _emailUseStartTls = true;
    [ObservableProperty] private string _emailUsername = string.Empty;
    [ObservableProperty] private string _emailFromAddress = string.Empty;
    [ObservableProperty] private string _emailFromName = "VocalEye";
    [ObservableProperty] private string _emailAllowedDomains = string.Empty;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(EmailPasswordStatus))] private string _newEmailPassword = string.Empty;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(EmailPasswordStatus))] private bool _hasSavedEmailPassword;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(EmailPasswordStatus))] private bool _clearEmailPassword;
    [ObservableProperty] private string _emailStatus = string.Empty;
    [ObservableProperty] private bool _isTestingEmail;

    // Tools
    [ObservableProperty] private bool _desktopCommandsEnabled = true;
    [ObservableProperty] private string _newAppName = string.Empty;
    [ObservableProperty] private string _newAppExecutable = string.Empty;
    [ObservableProperty] private string _appsMessage = string.Empty;

    // Folders
    [ObservableProperty] private string _outputDirectory = string.Empty;
    [ObservableProperty] private string _folderStatus = string.Empty;

    // General
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private bool _isLoading;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private bool _isSaving;

    [ObservableProperty] private string _statusMessage = string.Empty;

    /// <summary>What the running backend reports it is using (from /api/info).</summary>
    [ObservableProperty] private string _backendInfoText = string.Empty;

    /// <summary>Set when the backend's real configuration doesn't match what was saved here.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasBackendWarning))]
    private string _backendWarning = string.Empty;

    public bool HasBackendWarning => BackendWarning.Length > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasValidationMessage))]
    private string _validationMessage = string.Empty;

    public bool HasValidationMessage => ValidationMessage.Length > 0;

    public string EmailPasswordStatus =>
        ClearEmailPassword ? "The password will be removed when you save."
        : !string.IsNullOrEmpty(NewEmailPassword) ? "New password will be saved when you save."
        : HasSavedEmailPassword ? "Password saved" : "No password yet";

    // ───────────────────────── Loading ─────────────────────────

    public async Task OpenAsync(string? section = null)
    {
        if (section is not null) SelectedSection = section;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsLoading = true;
        ValidationMessage = string.Empty;
        try
        {
            var s = await _settings.LoadAsync();

            OllamaEndpoint = s.OllamaEndpoint ?? string.Empty;
            OutputDirectory = s.OutputDirectory ?? string.Empty;
            DesktopCommandsEnabled = s.DesktopCommandsEnabled;

            CustomApps.Clear();
            foreach (var app in s.CustomAllowedApps) CustomApps.Add(new AllowedAppViewModel(app.Name, app.Executable));

            EmailHost = s.Email.Host ?? string.Empty;
            EmailPort = s.Email.Port;
            EmailUseStartTls = s.Email.UseStartTls;
            EmailUsername = s.Email.Username ?? string.Empty;
            EmailFromAddress = s.Email.FromAddress ?? string.Empty;
            EmailFromName = s.Email.FromName ?? string.Empty;
            EmailAllowedDomains = string.Join(", ", s.Email.AllowedRecipientDomains);

            foreach (var provider in Providers)
            {
                provider.HasSavedKey = provider.RequiresApiKey && await _secrets.ContainsAsync(SecretKeys.Provider(provider.Id));
                provider.NewKey = string.Empty;
                provider.ClearKey = false;
                provider.StatusText = string.Empty;
            }
            HasSavedEmailPassword = await _secrets.ContainsAsync(SecretKeys.EmailPassword);
            NewEmailPassword = string.Empty;
            ClearEmailPassword = false;

            if (Preferences is not null) await Preferences.LoadAsync();
            await RefreshCatalogsAsync(s.DefaultProvider, s.DefaultModel);
            await CheckBackendMatchesAsync(s);
        }
        finally { IsLoading = false; }
    }

    /// <summary>Reads GET /api/models and GET /api/tools. Failures leave the lists empty; Settings still works offline.</summary>
    private async Task RefreshCatalogsAsync(string? defaultProvider, string? defaultModel)
    {
        AvailableModels.Clear();
        try
        {
            foreach (var dto in await _modelCatalog.GetModelsAsync(CancellationToken.None))
                AvailableModels.Add(new ModelOptionViewModel(dto));
        }
        catch (ChatApiException) { /* backend not running: the model list stays empty */ }

        SelectedDefaultModel = AvailableModels.FirstOrDefault(m =>
            string.Equals(m.Provider, defaultProvider, StringComparison.OrdinalIgnoreCase)
            && string.Equals(m.Model, defaultModel, StringComparison.OrdinalIgnoreCase));

        foreach (var provider in Providers)
            provider.IsAvailable = AvailableModels.Any(m => string.Equals(m.Provider, provider.Id, StringComparison.OrdinalIgnoreCase));

        Tools.Clear();
        try
        {
            foreach (var dto in await _toolCatalog.GetToolsAsync(CancellationToken.None))
                Tools.Add(new ToolInfoViewModel(dto));
        }
        catch (ChatApiException) { /* same: shown empty */ }
    }

    // ───────────────────────── Does the backend really use these settings? ─────────────────────────

    private const string NotStartedByAppHint =
        " VocalEye Desktop may not have started this backend. Close any backend you started yourself (Visual Studio or a terminal), "
        + "make sure Backend:LaunchBackend is true in appsettings.json, then press Save and apply again.";

    /// <summary>Compares what the backend reports (GET /api/info) with what is saved, so a mismatch is visible instead of silent.</summary>
    private async Task CheckBackendMatchesAsync(AppSettings expected)
    {
        BackendWarning = string.Empty;
        if (_backendInfo is null) return;

        BackendInfoSnapshot info;
        try { info = await _backendInfo.GetBackendInfoAsync(CancellationToken.None); }
        catch (ChatApiException)
        {
            BackendInfoText = "Couldn't read what the running backend is using (no /api/info).";
            return;
        }

        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(info.OutputFolder)) parts.Add($"output folder {info.OutputFolder}");
        if (info.EmailConfigured is { } email) parts.Add(email ? "email configured" : "email not configured");
        if (info.Providers is { Count: > 0 } providers) parts.Add("providers " + string.Join(", ", providers));
        BackendInfoText = parts.Count == 0 ? string.Empty : "The running backend is using: " + string.Join("; ", parts) + ".";

        var problems = new List<string>();

        if (!string.IsNullOrWhiteSpace(expected.OutputDirectory) && !string.IsNullOrWhiteSpace(info.OutputFolder)
            && !SamePath(expected.OutputDirectory, info.OutputFolder))
            problems.Add($"it saves files to {info.OutputFolder}, not {expected.OutputDirectory.Trim()}");

        if (expected.Email.IsConfigured && info.EmailConfigured == false)
            problems.Add("it has no email settings");

        if (!expected.DesktopCommandsEnabled && info.DesktopCommandsEnabled == true)
            problems.Add("it still allows opening apps and pages");

        if (info.Providers is not null)
            foreach (var provider in Providers.Where(p => p.RequiresApiKey && p.HasSavedKey))
                if (!info.Providers.Contains(provider.Id, StringComparer.OrdinalIgnoreCase))
                    problems.Add($"it doesn't know the saved {provider.DisplayName} key");

        if (problems.Count > 0)
            BackendWarning = "The running backend isn't using your saved settings: " + string.Join("; ", problems) + "." + NotStartedByAppHint;
    }

    private static bool SamePath(string a, string b)
    {
        static string Norm(string p) => Path.GetFullPath(p.Trim()).TrimEnd('\\', '/');
        try { return string.Equals(Norm(a), Norm(b), StringComparison.OrdinalIgnoreCase); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) { return false; }
    }

    // ───────────────────────── Navigation ─────────────────────────

    [RelayCommand]
    private void SelectSection(string? section)
    {
        if (!string.IsNullOrEmpty(section)) SelectedSection = section;
    }

    [RelayCommand]
    private void Close() => CloseRequested?.Invoke(this, EventArgs.Empty);

    // ───────────────────────── Save ─────────────────────────

    private bool CanSave() => !IsSaving && !IsLoading;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        ValidationMessage = Validate() ?? string.Empty;
        if (HasValidationMessage) return;

        IsSaving = true;
        StatusMessage = "Saving…";
        try
        {
            var settings = await _settings.LoadAsync(); // start from the stored copy so per-chat model choices survive
            settings.OutputDirectory = NullIfBlank(OutputDirectory);
            settings.OllamaEndpoint = NullIfBlank(OllamaEndpoint);
            settings.DefaultProvider = SelectedDefaultModel?.Provider;
            settings.DefaultModel = SelectedDefaultModel?.Model;
            settings.DesktopCommandsEnabled = DesktopCommandsEnabled;
            settings.CustomAllowedApps = CustomApps.Select(a => new AllowedAppSetting { Name = a.Name, Executable = a.Executable }).ToList();
            settings.Email = BuildEmailSettings();
            await _settings.SaveAsync(settings);

            foreach (var provider in Providers.Where(p => p.RequiresApiKey))
            {
                if (provider.ClearKey)
                {
                    await _secrets.DeleteAsync(SecretKeys.Provider(provider.Id));
                    provider.HasSavedKey = false;
                }
                else if (!string.IsNullOrWhiteSpace(provider.NewKey))
                {
                    await _secrets.SetAsync(SecretKeys.Provider(provider.Id), provider.NewKey.Trim());
                    provider.HasSavedKey = true;
                }
                provider.NewKey = string.Empty;
                provider.ClearKey = false;
            }

            if (ClearEmailPassword)
            {
                await _secrets.DeleteAsync(SecretKeys.EmailPassword);
                HasSavedEmailPassword = false;
            }
            else if (!string.IsNullOrEmpty(NewEmailPassword))
            {
                await _secrets.SetAsync(SecretKeys.EmailPassword, NewEmailPassword);
                HasSavedEmailPassword = true;
            }
            NewEmailPassword = string.Empty;
            ClearEmailPassword = false;

            StatusMessage = "Restarting the backend so the changes take effect…";
            var ready = await _restarter.RestartAsync(CancellationToken.None);

            await RefreshCatalogsAsync(settings.DefaultProvider, settings.DefaultModel);
            if (ready) await CheckBackendMatchesAsync(settings);
            StatusMessage = ready
                ? $"Saved. {AvailableModels.Count} model{(AvailableModels.Count == 1 ? string.Empty : "s")} available."
                : "Saved, but the backend didn't come back. Check the log, then press Save again.";
            _toasts?.Show(ready ? StatusMessage : "Saved, but the backend didn't come back.", ready ? ToastKind.Success : ToastKind.Warning);
            SettingsApplied?.Invoke(this, ready);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            StatusMessage = "Couldn't save: " + ex.Message; // never includes key values
        }
        finally { IsSaving = false; }
    }

    private string? Validate()
    {
        if (!string.IsNullOrWhiteSpace(OutputDirectory))
        {
            var path = OutputDirectory.Trim();
            if (!Path.IsPathRooted(path) || path.StartsWith(@"\\", StringComparison.Ordinal))
                return "The output folder must be a full local path, like C:\\Users\\you\\Documents\\VocalEye.";
        }

        if (!string.IsNullOrWhiteSpace(OllamaEndpoint)
            && !(Uri.TryCreate(OllamaEndpoint.Trim(), UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"))
            return "The Ollama address must start with http:// or https://, for example http://localhost:11434.";

        var anyEmail = !string.IsNullOrWhiteSpace(EmailHost) || !string.IsNullOrWhiteSpace(EmailFromAddress);
        if (anyEmail)
        {
            if (string.IsNullOrWhiteSpace(EmailHost)) return "Email: enter the SMTP server (for example smtp.gmail.com).";
            if (string.IsNullOrWhiteSpace(EmailFromAddress)) return "Email: enter the From address.";
            if (EmailPort is < 1 or > 65535) return "Email: the port must be between 1 and 65535 (587 is the usual one).";
            if (!IsValidEmail(EmailFromAddress)) return "Email: the From address isn't a valid email address.";
            if (ParseDomains(EmailAllowedDomains).Any(d => d.Contains('@')))
                return "Email: list domains only (like example.com), not full addresses.";
        }
        return null;
    }

    private EmailSettings BuildEmailSettings() => new()
    {
        Host = NullIfBlank(EmailHost),
        Port = EmailPort,
        UseStartTls = EmailUseStartTls,
        Username = NullIfBlank(EmailUsername),
        FromAddress = NullIfBlank(EmailFromAddress),
        FromName = NullIfBlank(EmailFromName),
        AllowedRecipientDomains = ParseDomains(EmailAllowedDomains).ToList()
    };

    // ───────────────────────── Provider test ─────────────────────────

    [RelayCommand]
    private async Task TestProviderAsync(ProviderSettingsViewModel? provider)
    {
        if (provider is null || provider.IsTesting) return;

        if (!provider.IsAvailable)
        {
            provider.StatusText = provider.RequiresApiKey && !provider.HasSavedKey && string.IsNullOrWhiteSpace(provider.NewKey)
                ? "Enter a key and press Save first."
                : "Press Save first so the backend picks this up, then test again.";
            return;
        }

        var model = AvailableModels.Where(m => string.Equals(m.Provider, provider.Id, StringComparison.OrdinalIgnoreCase))
                                   .OrderByDescending(m => m.IsDefault).First();
        provider.IsTesting = true;
        provider.StatusText = "Testing…";
        var testConversation = Guid.NewGuid();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(75));
        try
        {
            var done = await _chat.StreamMessageAsync(new ChatRequestDto
            {
                ConversationId = testConversation,
                Message = "Reply with exactly one word: pong",
                Model = new ModelSelectionDto { Provider = model.Provider, Model = model.Model }
            }, _ => { }, cts.Token);

            provider.StatusText = string.IsNullOrWhiteSpace(done.Reply)
                ? "The model answered, but with an empty reply."
                : $"Works. {model.DisplayName} answered.";
        }
        catch (ChatApiException ex) { provider.StatusText = "Didn't work: " + ChatErrorFormatter.Format(ex); }
        catch (OperationCanceledException) { provider.StatusText = "Didn't work: no answer within 75 seconds."; }
        finally
        {
            provider.IsTesting = false;
            try { await _chat.DeleteConversationAsync(testConversation, CancellationToken.None); } // keep the history clean
            catch (Exception) { /* the test chat may stay visible if deleting isn't available */ }
        }
    }

    [RelayCommand]
    private void ClearKey(ProviderSettingsViewModel? provider)
    {
        if (provider is null) return;
        provider.NewKey = string.Empty;
        provider.ClearKey = provider.HasSavedKey;
    }

    [RelayCommand]
    private void UndoClearKey(ProviderSettingsViewModel? provider)
    {
        if (provider is not null) provider.ClearKey = false;
    }

    // ───────────────────────── Email ─────────────────────────

    [RelayCommand]
    private void RemoveEmailPassword()
    {
        NewEmailPassword = string.Empty;
        ClearEmailPassword = HasSavedEmailPassword;
    }

    [RelayCommand]
    private async Task TestEmailAsync()
    {
        if (IsTestingEmail) return;
        var problem = Validate();
        if (problem is not null && problem.StartsWith("Email", StringComparison.Ordinal)) { EmailStatus = problem; return; }
        if (string.IsNullOrWhiteSpace(EmailHost) || string.IsNullOrWhiteSpace(EmailFromAddress))
        {
            EmailStatus = "Enter the SMTP server and the From address first.";
            return;
        }

        IsTestingEmail = true;
        EmailStatus = "Sending a test email to yourself…";
        try
        {
            var password = !string.IsNullOrEmpty(NewEmailPassword)
                ? NewEmailPassword
                : ClearEmailPassword ? string.Empty : await _secrets.GetAsync(SecretKeys.EmailPassword) ?? string.Empty;

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var error = await _emailTester.SendTestAsync(BuildEmailSettings(), password, cts.Token);
            EmailStatus = error ?? $"Test email sent to {EmailFromAddress.Trim()}. Check your inbox (and spam).";
        }
        catch (OperationCanceledException) { EmailStatus = "The mail server didn't answer in time."; }
        finally { IsTestingEmail = false; }
    }

    // ───────────────────────── Tools: allowed apps ─────────────────────────

    [RelayCommand]
    private void AddApp()
    {
        var name = NewAppName.Trim();
        var exe = NewAppExecutable.Trim();

        if (name.Length is 0 or > 40 || !name.All(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_'))
        {
            AppsMessage = "Give the app a short name using letters, numbers, spaces, - or _.";
            return;
        }
        if (exe.Length == 0 || exe.IndexOfAny(ForbiddenExecutableChars) >= 0 || exe.StartsWith('-'))
        {
            AppsMessage = "Enter the program name or full path, like firefox.exe. No arguments or special characters.";
            return;
        }
        if (BuiltInApps.Contains(name, StringComparer.OrdinalIgnoreCase)
            || CustomApps.Any(a => a.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            AppsMessage = $"\"{name}\" is already in the list.";
            return;
        }

        CustomApps.Add(new AllowedAppViewModel(name, exe));
        NewAppName = string.Empty;
        NewAppExecutable = string.Empty;
        AppsMessage = "Added. Press Save to apply it. The assistant will still ask before opening it.";
    }

    [RelayCommand]
    private void RemoveApp(AllowedAppViewModel? app)
    {
        if (app is null) return;
        CustomApps.Remove(app);
        AppsMessage = "Removed. Press Save to apply it.";
    }

    // ───────────────────────── Folders ─────────────────────────

    [RelayCommand]
    private void BrowseFolder()
    {
        var picked = _folderPicker.PickFolder(OutputDirectory);
        if (picked is not null)
        {
            OutputDirectory = picked;
            FolderStatus = string.Empty;
        }
    }

    [RelayCommand]
    private void UseDefaultFolder()
    {
        OutputDirectory = string.Empty;
        FolderStatus = "The backend's default (Documents\\VocalEye) will be used.";
    }

    [RelayCommand]
    private void TestFolder()
    {
        if (string.IsNullOrWhiteSpace(OutputDirectory))
        {
            FolderStatus = "Nothing to test: the default folder is used.";
            return;
        }
        FolderStatus = _folderProbe.CheckWritable(OutputDirectory.Trim()) ?? "This folder works. VocalEye can save files here.";
    }

    // ───────────────────────── Helpers ─────────────────────────

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static IEnumerable<string> ParseDomains(string text) =>
        text.Split([',', ';', ' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static bool IsValidEmail(string value)
    {
        try { return new MailAddress(value.Trim()).Address == value.Trim(); }
        catch (FormatException) { return false; }
    }
}
