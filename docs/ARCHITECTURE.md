# Architecture

Two projects matter. **Core** decides; **App** talks to Windows. Core is ordinary cross-platform .NET, so everything that can be wrong in an interesting way is testable without a desktop.

```text
 GetLastInputInfo, lock, sleep, display events
                    │
                    ▼
        ProtectionController (App) ──── settings, tray, windows
             │ time + input tick
             ▼
        ProtectionMachine (Core) ──► state + intensity
             │
             ▼
   OverlayWindow per display ◄── SceneRenderer ◄── Scene ◄── AnimationDirector ◄── Effect
          (App, WPF)                (App)         (Core)          (Core)           (Core)
```

If you come from Java: a `.csproj` is roughly a Maven module, `Program.cs` holds `main` and wires objects by hand instead of a DI container, `record` is the same idea as in Java, and `Dispatcher` is WPF's event dispatch thread.

## States

| State | Overlay | Rendering | Input poll |
|---|---|---|---|
| Disabled, Paused | none | none | 1 s |
| Monitoring | none | none | 1 s |
| Animated | black + effect | at the FPS cap | 50 ms |
| Dimmed | black + fading effect | at the FPS cap | 50 ms |
| Blackout | black | stopped | 50 ms |
| Suspended (locked, asleep, display missing) | none | none | 1 s |

`ProtectionMachine.Tick(now, lastInputTick)` is called by the poll timer and returns the state plus an intensity from 0 to 1. It owns no timer. Details worth knowing:

- **Thresholds are total inactivity.** Manual activation starts at the beginning of the animated stage and progresses from there.
- **Tick wraparound.** Windows reports the last input as a 32-bit value that wraps after 49.7 days. `IdleTracker` uses it only at the moment it changes and measures from a 64-bit clock.
- **Manual activation** ignores input for 750 ms, because the click that triggered it is input too.
- **Gaps** of more than 15 s between ticks mean the machine slept. The idle period restarts instead of acting on stale time. Unlock, resume and display changes do the same.
- **Unreadable input** never activates protection, and three failed reads in a row remove a visible overlay.

## Windows integration

- **Overlay.** A borderless, opaque, topmost window placed in physical pixels with `SetWindowPos`. While moving to a monitor with another DPI, WPF would rescale it, so `WM_WINDOWPOSCHANGING` always restores the monitor's exact bounds. Drawing uses the window's own device-independent size.
- **Focus.** `WS_EX_NOACTIVATE`: the overlay never takes focus, so there is nothing to restore. The cost is that a *key* used to wake the screen also reaches the application underneath, while clicks on the overlay are absorbed.
- **Cursor.** Hidden by answering `WM_SETCURSOR` for this window only. The global cursor counter is untouched.
- **Displays** are identified by the device path from `QueryDisplayConfig`. A missing display is reported, never substituted.
- **Startup** is one shortcut in the user's Startup folder. **Single instance** uses a session-local mutex and an event that asks the first instance to open its settings.

## Rendering

An `Effect` simulates in steps of at most 1/60 s and writes lines, discs, glows and rings into a `Scene`: a fixed array, capped at 4096 primitives. `SceneRenderer` replays the scene into a single `DrawingVisual`. Colours, alphas and widths are quantised so frozen brushes and pens are reused; the cache is cleared when it grows too large.

`FrameClock` waits on a high-resolution timer in a background thread and posts at most one pending frame to the UI thread. WPF's own per-frame event was avoided because it would run at the monitor's refresh rate, and `DispatcherTimer` is too coarse for 60 FPS.

`AnimationDirector` fades the old effect to black, disposes it, and only then creates the next one. With several displays, each gets its own instance of the same effect.

When an overlay goes away the controller logs the frame count and the average and worst UI time per frame. Those are the numbers to quote about performance on a given machine.

## Failure handling

Exceptions while showing or drawing end in `ProtectionController.FailSafe`: log, remove all overlays, restart the idle period. After three faults protection pauses and the tray icon says so.

## Files

`%LOCALAPPDATA%\OLEDSentinel\settings.json` is written to a temporary file and then moved into place. Out-of-range values are repaired. A damaged file or one from a newer version is backed up (three are kept) and setup must be confirmed again, so no display is covered on a guess. `logs\` holds at most two files of about 256 KB.

The overlay repaints itself 0.2 s after it appears and every 2 s, also while plain black. WPF presents an unchanging window only once, and Windows occasionally loses that frame (about 1 in 25 times on hosted CI machines).

## Example: adding an effect

```csharp
public sealed class Pulse : Effect
{
    private Vector2 _at;

    protected override void Reset() => _at = RandomPoint(100 * U);   // create state for Area

    protected override void Step(float dt) => _at.X = (_at.X + 40 * U * dt) % Area.Width;

    public override void Draw(Scene scene) =>
        scene.Glow(_at, 30 * U, new Rgb(90, 210, 255), 0.5f + 0.3f * MathF.Sin(Time));
}
```

Add one line at the end of `EffectCatalog.All`. The order matters: settings files store how many effects existed when they were saved, so an update can tell which ones are new. New effects start enabled, unless the user had turned off more than half of the earlier ones.

Settings, shuffle, previews, the self-test and the contract tests pick it up from there. Update the two tests that pin the number and identifiers, and [ANIMATIONS.md](ANIMATIONS.md).
