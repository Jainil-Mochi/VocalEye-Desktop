using CommunityToolkit.Mvvm.Input;

namespace VocalEye.Desktop.App.Services;

/// <summary>One open confirmation. Its commands complete <see cref="Result"/>.</summary>
public sealed partial class DialogViewModel
{
    private readonly TaskCompletionSource<bool> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Action<DialogViewModel> _closed;

    public DialogViewModel(DialogRequest request, Action<DialogViewModel> closed)
    {
        Title = request.Title;
        Message = request.Message;
        ConfirmText = request.ConfirmText;
        CancelText = request.CancelText;
        IsDestructive = request.IsDestructive;
        _closed = closed;
    }

    public string Title { get; }
    public string Message { get; }
    public string ConfirmText { get; }
    public string CancelText { get; }
    public bool IsDestructive { get; }

    public Task<bool> Result => _completion.Task;

    [RelayCommand]
    private void Confirm() => Complete(true);

    [RelayCommand]
    private void Cancel() => Complete(false);

    private void Complete(bool answer)
    {
        if (!_completion.TrySetResult(answer)) return; // already answered
        _closed(this);
    }
}
