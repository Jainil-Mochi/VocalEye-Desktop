using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;

namespace VocalEye.Desktop.App.ViewModels;

/// <summary>
/// Drives the opening screen from the REAL startup progress (not a fake bar): three checklist steps, a "taking
/// longer than usual" hint, a failure state, and a minimum display time so the screen never just flashes.
/// </summary>
public partial class StartupViewModel : ObservableObject
{
    public static readonly IReadOnlyList<string> StepTitles =
        ["Starting the backend", "Checking it is healthy", "Loading your models and chats"];

    private readonly Func<TimeSpan, CancellationToken, Task> _delay;
    private readonly TimeSpan _slowAfter;
    private readonly TimeSpan _minVisible;
    private readonly TimeSpan _successHold;
    private readonly Stopwatch _visibleFor = new();
    private CancellationTokenSource? _slowCts;

    public StartupViewModel(
        Func<TimeSpan, CancellationToken, Task>? delay = null,
        TimeSpan? slowAfter = null,
        TimeSpan? minVisible = null,
        TimeSpan? successHold = null)
    {
        _delay = delay ?? Task.Delay;
        _slowAfter = slowAfter ?? TimeSpan.FromSeconds(8);
        _minVisible = minVisible ?? TimeSpan.FromMilliseconds(1200);   // enough for the logo to play its entrance
        _successHold = successHold ?? TimeSpan.FromMilliseconds(500);  // the orb's success ripple
        foreach (var title in StepTitles) Steps.Add(new StartupStepViewModel(title));
    }

    public ObservableCollection<StartupStepViewModel> Steps { get; } = [];

    /// <summary>True while the opening screen is on screen (it fades out when this becomes false).</summary>
    [ObservableProperty] private bool _isVisible = true;

    [ObservableProperty] private StartupPhase _phase = StartupPhase.Starting;
    [ObservableProperty] private string _message = "Starting up…";
    [ObservableProperty] private string _details = string.Empty;

    /// <summary>Shown when starting takes longer than expected.</summary>
    [ObservableProperty] private bool _showSlowHint;

    /// <summary>Starts (or restarts, for a retry) the opening sequence.</summary>
    public void Begin()
    {
        foreach (var step in Steps) step.State = StartupStepState.Pending;
        Phase = StartupPhase.Starting;
        Message = "Starting up…";
        Details = string.Empty;
        ShowSlowHint = false;
        IsVisible = true;
        _visibleFor.Restart();
        StartSlowTimer();
    }

    /// <summary>Marks every earlier step done and this one active.</summary>
    public void StepStarted(int index)
    {
        for (var i = 0; i < Steps.Count; i++)
            Steps[i].State = i < index ? StartupStepState.Done : i == index ? StartupStepState.Active : StartupStepState.Pending;
    }

    /// <summary>The step failed: the screen stays, with the reason and Retry / Settings.</summary>
    public void Fail(int index, string message, string details)
    {
        CancelSlowTimer();
        for (var i = 0; i < Steps.Count; i++)
            Steps[i].State = i < index ? StartupStepState.Done : i == index ? StartupStepState.Failed : StartupStepState.Pending;

        Phase = StartupPhase.Failed;
        Message = message;
        Details = details;
        ShowSlowHint = false;
        IsVisible = true;
    }

    /// <summary>Everything worked: finish the checklist, let the success ripple play, then hide the screen.</summary>
    public async Task FinishAsync()
    {
        CancelSlowTimer();
        ShowSlowHint = false;
        foreach (var step in Steps) step.State = StartupStepState.Done;
        Phase = StartupPhase.Succeeded;
        Message = "Ready";

        var remaining = _minVisible - _visibleFor.Elapsed;
        if (remaining > TimeSpan.Zero) await _delay(remaining, CancellationToken.None);
        await _delay(_successHold, CancellationToken.None);

        if (Phase == StartupPhase.Succeeded) IsVisible = false; // a failure that arrived meanwhile keeps the screen
    }

    private void StartSlowTimer()
    {
        CancelSlowTimer();
        _slowCts = new CancellationTokenSource();
        _ = RunSlowTimerAsync(_slowCts.Token);
    }

    private async Task RunSlowTimerAsync(CancellationToken token)
    {
        try { await _delay(_slowAfter, token); }
        catch (OperationCanceledException) { return; }

        if (!token.IsCancellationRequested && Phase == StartupPhase.Starting) ShowSlowHint = true;
    }

    private void CancelSlowTimer()
    {
        _slowCts?.Cancel();
        _slowCts?.Dispose();
        _slowCts = null;
    }
}
