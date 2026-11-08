using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using VocalEye.Desktop.ApiClient;
using VocalEye.Desktop.Core.Interfaces;
using VocalEye.Desktop.Hosting;

namespace VocalEye.Desktop.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IBackendConnection _connection;
    private readonly BackendProcessManager _manager;
    private readonly IBackendEnvironmentApplier _environment;
    private readonly ILogger<MainViewModel> _logger;
    private CancellationTokenSource? _cts;
    private bool _setupPromptShown;

    [ObservableProperty] private string title = "VocalEye Desktop";
    [ObservableProperty] private string connectionStatus = "Not connected";
    [ObservableProperty] private string backendDetails = "Backend information has not been loaded.";
    [ObservableProperty] private bool isConnected;
    [ObservableProperty] private bool isBusy;

    /// <summary>True while the Settings screen is shown on top of the dashboard or the chat.</summary>
    [ObservableProperty] private bool isSettingsOpen;

    /// <summary>Phase 2/3 chat, shown once the backend is connected.</summary>
    public ChatViewModel Chat { get; }

    /// <summary>Phase 4 settings screen.</summary>
    public SettingsViewModel Settings { get; }

    public MainViewModel(
        IBackendConnection connection,
        BackendProcessManager manager,
        ILogger<MainViewModel> logger,
        ChatViewModel chat,
        SettingsViewModel settings,
        IBackendEnvironmentApplier environment)
    {
        _connection = connection;
        _manager = manager;
        _logger = logger;
        _environment = environment;
        Chat = chat;
        Settings = settings;

        Chat.OpenSettingsRequested += async (_, _) => await ShowSettingsAsync("Models");
        Settings.CloseRequested += (_, _) => IsSettingsOpen = false;
        Settings.SettingsApplied += async (_, backendReady) => await OnSettingsAppliedAsync(backendReady);
    }

    public async Task InitializeAsync()
    {
        _cts = new CancellationTokenSource();
        await ConnectAsync(_cts.Token);
    }

    [RelayCommand]
    private async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy) return;
        IsBusy = true;
        ConnectionStatus = "Connecting...";
        PublishStatusToChat();

        var loadChat = false;
        try
        {
            // Saved keys and settings are handed to the backend through its environment at launch.
            await _environment.ApplyCurrentAsync(cancellationToken);

            var ready = await _manager.StartAsync(cancellationToken);
            IsConnected = ready && await _connection.CheckHealthAsync(cancellationToken);
            ConnectionStatus = IsConnected ? "Connected" : "Backend unavailable";

            if (IsConnected)
            {
                var info = await _connection.GetInfoAsync(cancellationToken);
                BackendDetails = info is null
                    ? "Backend is healthy; optional /api/info endpoint did not return data."
                    : $"{info.Name} | Version: {info.Version} | Environment: {info.Environment}";
                loadChat = true;
            }
            else
            {
                BackendDetails = "Check BaseUrl, backend startup, and the /health endpoint in appsettings.json.";
            }
        }
        catch (OperationCanceledException)
        {
            ConnectionStatus = "Connection cancelled";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Connection check failed.");
            IsConnected = false;
            ConnectionStatus = "Connection failed";
            BackendDetails = ex.Message;
        }
        finally
        {
            IsBusy = false;
            PublishStatusToChat();
        }

        if (loadChat)
        {
            try
            {
                await Chat.InitializeAsync();
                // First run: no provider key yet, so open Settings instead of leaving the user at a chat that can't answer.
                if (Chat.NeedsSetup && !_setupPromptShown)
                {
                    _setupPromptShown = true;
                    await ShowSettingsAsync("Models");
                }
            }
            catch (Exception ex) { _logger.LogError(ex, "Loading the chat failed."); }
        }
    }

    [RelayCommand]
    private Task OpenSettingsAsync() => ShowSettingsAsync("Models");

    private async Task ShowSettingsAsync(string section)
    {
        IsSettingsOpen = true;
        try { await Settings.OpenAsync(section); }
        catch (Exception ex) { _logger.LogError(ex, "Loading settings failed."); }
    }

    private async Task OnSettingsAppliedAsync(bool backendReady)
    {
        IsConnected = backendReady;
        ConnectionStatus = backendReady ? "Connected" : "Backend unavailable";
        PublishStatusToChat();
        if (!backendReady) return;

        try { await Chat.ReloadModelsAsync(); }
        catch (Exception ex) { _logger.LogError(ex, "Reloading models failed."); }
    }

    private void PublishStatusToChat()
    {
        Chat.IsConnected = IsConnected;
        Chat.ConnectionStatus = ConnectionStatus;
    }

    public async Task ShutdownAsync()
    {
        if (_cts is not null)
        {
            await _cts.CancelAsync();
            _cts.Dispose();
            _cts = null;
        }
        await _manager.StopAsync();
    }
}
