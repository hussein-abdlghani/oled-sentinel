using System.Diagnostics;
using System.Windows.Threading;
using Microsoft.Win32;
using OledSentinel.App.Displays;
using OledSentinel.App.Interop;
using OledSentinel.App.Rendering;
using OledSentinel.App.Views;
using OledSentinel.Core.Animation;
using OledSentinel.Core.Configuration;
using OledSentinel.Core.Diagnostics;
using OledSentinel.Core.Displays;
using OledSentinel.Core.Protection;
using OledSentinel.Core.Shuffle;

namespace OledSentinel.App;

/// <summary>
/// Connects <see cref="ProtectionMachine"/> to Windows: polls input, listens for session, power and
/// display changes, and creates or destroys overlays to match the current state. UI thread only.
/// </summary>
internal sealed class ProtectionController : IDisposable
{
    private const int MaxFaults = 3;
    private const int ReassertTicks = 40;

    private static readonly TimeSpan IdlePoll = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan VisiblePoll = TimeSpan.FromMilliseconds(50);

    private readonly FileLog _log;
    private readonly Func<uint?> _readInput;
    private readonly ProtectionMachine _machine;
    private readonly ShuffleBag _bag = new(new Random());
    private readonly Scene _scene = new();
    private readonly DispatcherTimer _poll = new(DispatcherPriority.Normal);
    private readonly DispatcherTimer _settle = new(DispatcherPriority.Normal) { Interval = TimeSpan.FromSeconds(2) };
    private readonly List<OverlayWindow> _overlays = [];

    private Settings _settings;
    private Settings? _preview;
    private string? _previewEffect;
    private DisplayResolution _displays = new([], []);
    private AnimationDirector? _director;
    private FrameClock? _clock;
    private ProtectionState _state;
    private float _level;
    private bool _locked;
    private bool _disconnected;
    private bool _disposed;
    private int _faults;
    private int _ticksSincePlace;
    private long _frames;
    private double _frameMs;
    private double _worstFrameMs;

    public ProtectionController(Settings settings, FileLog log, Func<uint?>? readInput = null)
    {
        _settings = settings;
        _log = log;
        _readInput = readInput ?? InputReader.LastInputTick;
        _machine = new ProtectionMachine(settings.ToPolicy());
        _state = _machine.Current.State;
        _poll.Tick += (_, _) => Poll();
        _poll.Interval = IdlePoll;
        _settle.Tick += (_, _) =>
        {
            _settle.Stop();
            RefreshDisplays();
        };
    }

    /// <summary>Raised on the UI thread whenever <see cref="Status"/> or the state may have changed.</summary>
    public event Action? Changed;

    /// <summary>Something the user should know about although no window is open.</summary>
    public event Action<string>? Notice;

    public ProtectionState State => _state;

    public bool IsPaused => _machine.IsPaused;

    public bool OverlayVisible => _overlays.Count > 0;

    public bool IsRendering => _clock is not null;

    public string Status => _state switch
    {
        ProtectionState.Disabled => _settings.SetupCompleted ? "Protection is off" : "Setup not finished",
        ProtectionState.Paused => "Paused",
        ProtectionState.Suspended when _machine.Blocks.HasFlag(BlockReason.NoTargetDisplay) =>
            $"Waiting for {(_displays.Missing.Count > 0 ? _displays.Missing[0].Name : "a display")}",
        ProtectionState.Suspended => "Suspended",
        ProtectionState.Monitoring when _displays.Missing.Count > 0 => $"Watching ({_displays.Missing[0].Name} not connected)",
        ProtectionState.Monitoring => $"Watching {(_settings.AllDisplays ? "all displays" : string.Join(", ", _displays.Targets.Select(d => d.Name)))}",
        _ => "Protecting",
    };

    public void Start()
    {
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        RefreshDisplays();
        _poll.Start();
    }

    public void Apply(Settings settings)
    {
        _settings = settings;
        EndPreview();
        HideOverlays();
        _machine.UpdatePolicy(settings.ToPolicy());
        _machine.Dismiss(Environment.TickCount64);
        RefreshDisplays();
    }

    /// <summary>Shows the overlay now, optionally with unsaved settings and one specific effect.</summary>
    /// <returns>Null on success, otherwise the reason it could not be shown.</returns>
    public string? ActivateNow(Settings? draft = null, string? effectId = null)
    {
        HideOverlays();
        _preview = draft;
        _previewEffect = effectId;
        ProtectionPolicy policy = (draft ?? _settings).ToPolicy();
        _machine.UpdatePolicy(policy with { HasAnimations = policy.HasAnimations || effectId is not null });
        RefreshDisplays();
        if (_displays.Targets.Count == 0)
        {
            EndPreview();
            RefreshDisplays();
            return "None of the chosen displays is connected.";
        }

        if (!_machine.ActivateNow(Environment.TickCount64))
        {
            EndPreview();
            return "The session is not available right now.";
        }

        Poll();
        return null;
    }

    public void Pause(TimeSpan? duration)
    {
        _machine.Pause(Environment.TickCount64, duration);
        Poll();
    }

    public void Resume()
    {
        _faults = 0;
        _machine.Resume(Environment.TickCount64);
        Poll();
    }

    /// <summary>Removes any overlay immediately, whatever went wrong.</summary>
    public void FailSafe(string context, Exception exception)
    {
        _log.Error(context, exception);
        HideOverlays();
        EndPreview();
        _machine.Dismiss(Environment.TickCount64);
        if (++_faults >= MaxFaults)
        {
            _machine.Pause(Environment.TickCount64);
            Notice?.Invoke("Protection was paused after repeated display errors. See the log for details.");
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        // SystemEvents holds static references, so these must be removed explicitly.
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        _poll.Stop();
        _settle.Stop();
        HideOverlays();
    }

    private void Poll()
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            ProtectionSnapshot snapshot = _machine.Tick(Environment.TickCount64, _readInput());
            _level = snapshot.Level;
            if (snapshot.OverlayVisible)
            {
                ShowOverlays();
                Reassert();
            }
            else
            {
                HideOverlays();
                EndPreview();
            }

            if (snapshot.Rendering)
            {
                StartAnimation();
            }
            else
            {
                StopAnimation();
            }

            if (snapshot.State != _state)
            {
                _log.Info($"State {_state} -> {snapshot.State}");
                _state = snapshot.State;
            }

            _poll.Interval = snapshot.OverlayVisible ? VisiblePoll : IdlePoll;
        }
        catch (Exception e)
        {
            FailSafe("Overlay failed", e);
        }

        Changed?.Invoke();
    }

    private void ShowOverlays()
    {
        if (_overlays.Count > 0)
        {
            return;
        }

        _ticksSincePlace = ReassertTicks - 5;
        foreach (DisplayInfo display in _displays.Targets)
        {
            OverlayWindow overlay = new(display);
            overlay.InputReceived += OnOverlayInput;
            _overlays.Add(overlay);
            overlay.ShowOnDisplay();
        }
    }

    private void OnOverlayInput()
    {
        _log.Info("Input on the overlay");
        _machine.Dismiss(Environment.TickCount64);
        _poll.Dispatcher.BeginInvoke(Poll);
    }

    /// <summary>Runs 0.2 s after the overlay appears and every 2 s from then on.</summary>
    private void Reassert()
    {
        if (++_ticksSincePlace >= ReassertTicks)
        {
            _ticksSincePlace = 0;
            foreach (OverlayWindow overlay in _overlays)
            {
                overlay.Place();
                overlay.Repaint();
            }
        }
    }

    private void HideOverlays()
    {
        StopAnimation();
        OverlayWindow[] closing = [.. _overlays];
        _overlays.Clear();
        foreach (OverlayWindow overlay in closing)
        {
            overlay.InputReceived -= OnOverlayInput;
            overlay.Close();
        }
    }

    private void StartAnimation()
    {
        if (_clock is not null)
        {
            return;
        }

        Settings active = _preview ?? _settings;
        _director = new AnimationDirector([.. _overlays.Select(o => o.Surface.Area)], NextEffect, active.ShuffleSeconds, new Random());
        (_frames, _frameMs, _worstFrameMs) = (0, 0, 0);
        _clock = new FrameClock(_poll.Dispatcher, active.Fps, OnFrame);
    }

    private EffectDescriptor? NextEffect()
    {
        Settings active = _preview ?? _settings;
        string? id = _previewEffect ?? _bag.Next(active.EnabledAnimations(), active.Shuffle);
        _log.Info($"Effect {id ?? "none"}");
        return id is null ? null : EffectCatalog.Find(id);
    }

    private void OnFrame(double elapsed)
    {
        if (_director is null)
        {
            return;
        }

        try
        {
            long started = Stopwatch.GetTimestamp();
            _director.Advance(elapsed);
            float level = _level * (_preview ?? _settings).BrightnessPercent / 100f;
            for (int i = 0; i < _overlays.Count; i++)
            {
                AnimationSurface surface = _overlays[i].Surface;
                _director.Resize(i, surface.Area);
                _scene.Clear();
                _director.Draw(i, _scene, level);
                surface.Present(_scene);
            }

            double ms = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            _frames++;
            _frameMs += ms;
            _worstFrameMs = Math.Max(_worstFrameMs, ms);
        }
        catch (Exception e)
        {
            FailSafe("Rendering failed", e);
        }
    }

    private void StopAnimation()
    {
        if (_clock is null)
        {
            return;
        }

        _clock.Dispose();
        _clock = null;
        _director?.Dispose();
        _director = null;
        _overlays.ForEach(o => o.Surface.Clear());
        _log.Info($"Rendered {_frames} frames; UI time per frame {_frameMs / Math.Max(1, _frames):F2} ms average, {_worstFrameMs:F1} ms worst");
    }

    private void EndPreview()
    {
        if (_preview is null && _previewEffect is null)
        {
            return;
        }

        _preview = null;
        _previewEffect = null;
        _machine.UpdatePolicy(_settings.ToPolicy());
        RefreshDisplays();
    }

    private void RefreshDisplays()
    {
        Settings active = _preview ?? _settings;
        DisplayResolution before = _displays;
        _displays = DisplaySelector.Resolve(active, DisplayService.GetDisplays());
        if (!before.Targets.SequenceEqual(_displays.Targets))
        {
            HideOverlays(); // Rebuilt by the next poll if still needed.
            _log.Info($"Displays: {string.Join("; ", _displays.Targets.Select(d => $"{d.Name} {d.Bounds.Width}x{d.Bounds.Height} at {d.Bounds.Left},{d.Bounds.Top}"))}"
                + (_displays.Missing.Count > 0 ? $" ({_displays.Missing.Count} not connected)" : ""));
        }

        // Before setup nothing is selected yet; that is "not set up", not "display missing".
        bool missing = active.SetupCompleted && _displays.Targets.Count == 0;
        _machine.SetBlocked(BlockReason.NoTargetDisplay, missing, Environment.TickCount64);
        Changed?.Invoke();
    }

    private void Post(Action action) => _poll.Dispatcher.BeginInvoke(() =>
    {
        if (!_disposed)
        {
            action();
            Poll();
        }
    });

    private void OnSessionSwitch(object sender, SessionSwitchEventArgs e) => Post(() =>
    {
        switch (e.Reason)
        {
            case SessionSwitchReason.SessionLock:
                _locked = true;
                break;
            case SessionSwitchReason.SessionUnlock or SessionSwitchReason.SessionLogon:
                _locked = false;
                break;
            case SessionSwitchReason.ConsoleDisconnect or SessionSwitchReason.RemoteDisconnect:
                _disconnected = true;
                break;
            case SessionSwitchReason.ConsoleConnect or SessionSwitchReason.RemoteConnect:
                _disconnected = false;
                break;
        }

        _log.Info($"Session {e.Reason}");
        _machine.SetBlocked(BlockReason.SessionUnavailable, _locked || _disconnected, Environment.TickCount64);
    });

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode != PowerModes.StatusChange)
        {
            Post(() =>
            {
                _log.Info($"Power {e.Mode}");
                _machine.SetBlocked(BlockReason.Sleeping, e.Mode == PowerModes.Suspend, Environment.TickCount64);
            });
        }
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e) => Post(() =>
    {
        _log.Info("Display settings changed");
        // Bounds may have changed under a visible overlay, and docks report several changes in a row.
        HideOverlays();
        _machine.Dismiss(Environment.TickCount64);
        RefreshDisplays();
        _settle.Stop();
        _settle.Start();
    });
}
