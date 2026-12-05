using CommunityToolkit.Mvvm.ComponentModel;

namespace VocalEye.Desktop.App.Services;

/// <summary>
/// In-app confirmation dialogs (replaces the Windows message box). One dialog is shown at a time; extra requests wait in a queue.
/// The main window shows <see cref="Current"/> in an overlay and disables everything behind it.
/// </summary>
public sealed partial class DialogCenter : ObservableObject, IRichDialogService
{
    private readonly Queue<DialogViewModel> _waiting = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOpen))]
    private DialogViewModel? _current;

    public bool IsOpen => Current is not null;

    public Task<bool> ConfirmAsync(string title, string message) =>
        ConfirmAsync(new DialogRequest(title, message, "Confirm"));

    public Task<bool> ConfirmAsync(DialogRequest request)
    {
        var dialog = new DialogViewModel(request, OnClosed);
        if (Current is null) Current = dialog;
        else _waiting.Enqueue(dialog);
        return dialog.Result;
    }

    private void OnClosed(DialogViewModel closed)
    {
        if (!ReferenceEquals(Current, closed)) return;
        Current = _waiting.Count > 0 ? _waiting.Dequeue() : null;
    }
}
