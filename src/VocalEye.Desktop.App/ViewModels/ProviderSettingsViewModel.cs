using CommunityToolkit.Mvvm.ComponentModel;
using VocalEye.Desktop.Core.Settings;

namespace VocalEye.Desktop.App.ViewModels;

/// <summary>One provider row in Settings → Models. The saved key is never shown; the box only accepts a new one.</summary>
public partial class ProviderSettingsViewModel : ObservableObject
{
    public ProviderSettingsViewModel(ProviderDefinition definition)
    {
        Id = definition.Id;
        DisplayName = definition.DisplayName;
        RequiresApiKey = definition.RequiresApiKey;
        Hint = definition.Hint;
    }

    public string Id { get; }
    public string DisplayName { get; }
    public bool RequiresApiKey { get; }
    public string Hint { get; }
    public bool IsOllama => Id == "ollama";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(KeyStatus))]
    private bool _hasSavedKey;

    /// <summary>What the user typed into the key box; cleared once saved.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(KeyStatus))]
    private string _newKey = string.Empty;

    /// <summary>The user asked to remove the saved key on the next Save.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(KeyStatus))]
    private bool _clearKey;

    /// <summary>The backend currently lists models for this provider (so the key was picked up).</summary>
    [ObservableProperty] private bool _isAvailable;

    [ObservableProperty] private bool _isTesting;
    [ObservableProperty] private string _statusText = string.Empty;

    public string KeyStatus
    {
        get
        {
            if (!RequiresApiKey) return IsAvailable ? "Running" : "Not reachable yet";
            if (ClearKey) return "The key will be removed when you save.";
            if (!string.IsNullOrEmpty(NewKey)) return "New key will be saved when you save.";
            return HasSavedKey ? "Key saved" : "No key yet";
        }
    }

    partial void OnIsAvailableChanged(bool value) => OnPropertyChanged(nameof(KeyStatus));
}
