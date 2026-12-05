namespace VocalEye.Desktop.Core.Interfaces;

/// <summary>Short, self-dismissing messages shown inside the app (copied, saved, a result that needs a glance).</summary>
public interface IToastService
{
    void Show(string message, ToastKind kind = ToastKind.Info);
}
