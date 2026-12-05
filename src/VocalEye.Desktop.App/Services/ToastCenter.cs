using System.Collections.ObjectModel;
using VocalEye.Desktop.Core.Interfaces;

namespace VocalEye.Desktop.App.Services;

/// <summary>
/// In-app toasts: a few short messages stacked in a corner that dismiss themselves. At most three show at once
/// (the oldest is dropped). Created on the UI thread; <see cref="Show"/> can be called from any thread.
/// </summary>
public sealed class ToastCenter : IToastService
{
    public const int MaxVisible = 3;

    private readonly SynchronizationContext? _ui;
    private readonly Func<TimeSpan, Task> _delay;
    private readonly TimeSpan _lifetime;

    public ToastCenter() : this(Task.Delay, TimeSpan.FromSeconds(4.5)) { }

    public ToastCenter(Func<TimeSpan, Task> delay, TimeSpan lifetime)
    {
        _ui = SynchronizationContext.Current;
        _delay = delay;
        _lifetime = lifetime;
    }

    public ObservableCollection<ToastViewModel> Items { get; } = [];

    public void Show(string message, ToastKind kind = ToastKind.Info)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        if (_ui is not null && SynchronizationContext.Current != _ui) _ui.Post(_ => Add(message, kind), null);
        else Add(message, kind);
    }

    private void Add(string message, ToastKind kind)
    {
        // Errors stay a little longer than quick confirmations.
        var lifetime = kind == ToastKind.Error ? _lifetime * 1.6 : _lifetime;
        var toast = new ToastViewModel(message, kind, Dismiss);

        Items.Add(toast);
        while (Items.Count > MaxVisible) Items.RemoveAt(0);

        _ = ExpireAsync(toast, lifetime);
    }

    private async Task ExpireAsync(ToastViewModel toast, TimeSpan lifetime)
    {
        await _delay(lifetime).ConfigureAwait(false);
        if (_ui is not null) _ui.Post(_ => Dismiss(toast), null);
        else Dismiss(toast);
    }

    public void Dismiss(ToastViewModel toast) => Items.Remove(toast);
}
