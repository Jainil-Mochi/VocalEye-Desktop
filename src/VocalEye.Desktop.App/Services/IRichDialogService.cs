namespace VocalEye.Desktop.App.Services;

/// <summary>An <see cref="IDialogService"/> that can also show custom button text and a destructive style.</summary>
public interface IRichDialogService : IDialogService
{
    Task<bool> ConfirmAsync(DialogRequest request);
}
