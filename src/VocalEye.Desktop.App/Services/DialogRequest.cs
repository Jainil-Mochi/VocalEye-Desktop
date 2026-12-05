namespace VocalEye.Desktop.App.Services;

/// <summary>What an in-app confirmation shows. A destructive request gets a red confirm button and starts on Cancel.</summary>
public sealed record DialogRequest(
    string Title,
    string Message,
    string ConfirmText = "OK",
    string CancelText = "Cancel",
    bool IsDestructive = false);
