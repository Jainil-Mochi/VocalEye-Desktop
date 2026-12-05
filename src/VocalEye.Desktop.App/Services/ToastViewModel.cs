using CommunityToolkit.Mvvm.Input;
using VocalEye.Desktop.Core.Interfaces;

namespace VocalEye.Desktop.App.Services;

public sealed partial class ToastViewModel
{
    private readonly Action<ToastViewModel> _dismiss;

    public ToastViewModel(string message, ToastKind kind, Action<ToastViewModel> dismiss)
    {
        Message = message;
        Kind = kind;
        _dismiss = dismiss;
    }

    public string Message { get; }
    public ToastKind Kind { get; }
    public string KindKey => Kind.ToString();

    /// <summary>Icon for the kind (Segoe Fluent Icons / Segoe MDL2 Assets).</summary>
    public string Glyph => Kind switch
    {
        ToastKind.Success => "\uE73E",   // check
        ToastKind.Warning => "\uE7BA",   // warning triangle
        ToastKind.Error => "\uEA39",     // error badge
        _ => "\uE946"                    // info
    };

    /// <summary>What a screen reader announces.</summary>
    public string AccessibleName => $"{Kind}: {Message}";

    [RelayCommand]
    private void Dismiss() => _dismiss(this);
}
