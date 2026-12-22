namespace OledSentinel.App.Startup;

/// <summary>One instance per logon session. A second launch asks the first to open its settings, then exits.</summary>
internal sealed class SingleInstance : IDisposable
{
    private readonly Mutex _mutex;
    private readonly EventWaitHandle _show;
    private RegisteredWaitHandle? _registration;

    public SingleInstance(string name = "OLEDSentinel-7c1f0b52")
    {
        // "Local\" scopes the names to the current logon session.
        _mutex = new Mutex(true, $@"Local\{name}", out bool created);
        _show = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\{name}-show");
        IsFirst = created;
    }

    public bool IsFirst { get; }

    public void AskFirstToShow() => _show.Set();

    public void OnShowRequested(Action action) =>
        _registration = ThreadPool.RegisterWaitForSingleObject(_show, (_, _) => action(), null, Timeout.Infinite, false);

    public void Dispose()
    {
        _registration?.Unregister(null);
        _show.Dispose();
        if (IsFirst)
        {
            _mutex.ReleaseMutex();
        }

        _mutex.Dispose();
    }
}
