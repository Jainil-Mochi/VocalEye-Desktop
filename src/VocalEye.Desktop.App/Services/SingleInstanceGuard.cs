namespace VocalEye.Desktop.App.Services;

/// <summary>
/// Makes sure only one VocalEye runs (a second one would start a second backend). Launching it again
/// asks the running copy to come to the front instead.
/// </summary>
public sealed class SingleInstanceGuard : IDisposable
{
    private const string MutexName = @"Local\VocalEye.Desktop.SingleInstance.v1";
    private const string ShowEventName = @"Local\VocalEye.Desktop.Show.v1";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _showEvent;
    private readonly CancellationTokenSource _stop = new();

    private SingleInstanceGuard(Mutex mutex, EventWaitHandle showEvent)
    {
        _mutex = mutex;
        _showEvent = showEvent;
    }

    /// <summary>Returns a guard for the first instance, or null when another instance is already running (it has been asked to show itself).</summary>
    public static SingleInstanceGuard? TryAcquire()
    {
        var mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        if (!createdNew)
        {
            mutex.Dispose();
            try
            {
                using var existing = EventWaitHandle.OpenExisting(ShowEventName);
                existing.Set();
            }
            catch (Exception ex) when (ex is WaitHandleCannotBeOpenedException or UnauthorizedAccessException) { /* the other copy is still starting */ }
            return null;
        }

        return new SingleInstanceGuard(mutex, new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName));
    }

    /// <summary>Calls <paramref name="onSecondLaunch"/> (on a background thread) whenever another launch was attempted.</summary>
    public void StartListening(Action onSecondLaunch)
    {
        var thread = new Thread(() =>
        {
            var handles = new[] { _showEvent, _stop.Token.WaitHandle };
            while (WaitHandle.WaitAny(handles) == 0) onSecondLaunch();
        })
        { IsBackground = true, Name = "VocalEye single-instance listener" };
        thread.Start();
    }

    public void Dispose()
    {
        _stop.Cancel();
        try { _mutex.ReleaseMutex(); } catch (ApplicationException) { /* not owned by this thread */ }
        _mutex.Dispose();
        _showEvent.Dispose();
        _stop.Dispose();
    }
}
