using System.Diagnostics;
using System.Windows.Threading;
using Microsoft.Win32.SafeHandles;
using OledSentinel.App.Interop;

namespace OledSentinel.App.Rendering;

/// <summary>
/// Calls back on the UI thread at a capped rate. CompositionTarget.Rendering would run at the monitor's
/// refresh rate (up to 240 Hz here) and DispatcherTimer is too coarse for 60 FPS, so a small background
/// thread waits on a high-resolution timer. Frames are dropped, never queued, when the UI is busy.
/// </summary>
internal sealed class FrameClock : IDisposable
{
    private readonly Dispatcher _dispatcher;
    private readonly Action<double> _onFrame;
    private readonly ManualResetEvent _stop = new(false);
    private readonly Thread _thread;
    private readonly long _interval;
    private long _lastFrame = Stopwatch.GetTimestamp();
    private int _pending;
    private volatile bool _stopped;

    /// <param name="onFrame">Receives the elapsed seconds since the previous frame.</param>
    public FrameClock(Dispatcher dispatcher, int fps, Action<double> onFrame)
    {
        _dispatcher = dispatcher;
        _onFrame = onFrame;
        _interval = Stopwatch.Frequency / Math.Clamp(fps, 1, 60);
        _thread = new Thread(Run) { IsBackground = true, Name = "OLED Sentinel frame clock" };
        _thread.Start();
    }

    public void Dispose()
    {
        if (_stopped)
        {
            return;
        }

        _stopped = true;
        _stop.Set();
        // The thread only ever posts to the dispatcher, so joining from the UI thread cannot deadlock.
        _thread.Join();
        _stop.Dispose();
    }

    private void Run()
    {
        using SafeWaitHandle handle = NativeMethods.CreateWaitableTimerEx(
            0, 0, NativeMethods.CREATE_WAITABLE_TIMER_HIGH_RESOLUTION, NativeMethods.TIMER_ALL_ACCESS);
        using EventWaitHandle? timer = handle.IsInvalid ? null : new EventWaitHandle(false, EventResetMode.AutoReset);
        if (timer is not null)
        {
            timer.SafeWaitHandle.Dispose();
            timer.SafeWaitHandle = handle;
        }

        WaitHandle[] both = timer is null ? [_stop] : [_stop, timer];
        long next = Stopwatch.GetTimestamp();
        while (!_stopped)
        {
            long now = Stopwatch.GetTimestamp();
            next += _interval;
            if (next < now)
            {
                next = now + _interval; // Fell behind (sleep, load): do not try to catch up.
            }

            double wait = (next - now) / (double)Stopwatch.Frequency;
            long due = -(long)(wait * 10_000_000); // Relative time in 100 ns units.
            bool armed = timer is not null && NativeMethods.SetWaitableTimer(handle, ref due, 0, 0, 0, false);
            if (armed ? WaitHandle.WaitAny(both) == 0 : _stop.WaitOne(TimeSpan.FromSeconds(wait)))
            {
                return;
            }

            if (Interlocked.CompareExchange(ref _pending, 1, 0) == 0)
            {
                _dispatcher.BeginInvoke(DispatcherPriority.Render, Tick);
            }
        }
    }

    private void Tick()
    {
        try
        {
            if (!_stopped)
            {
                long now = Stopwatch.GetTimestamp();
                double elapsed = (now - _lastFrame) / (double)Stopwatch.Frequency;
                _lastFrame = now;
                _onFrame(elapsed);
            }
        }
        finally
        {
            Volatile.Write(ref _pending, 0);
        }
    }
}
