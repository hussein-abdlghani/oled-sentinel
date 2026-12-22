# Testing

## Automated

| Suite | Covers | Runs on |
|---|---|---|
| Core | Idle arithmetic and wraparound, every state transition, settings repair and storage, shuffle, display mapping, director lifecycle, the [animation contract](ANIMATIONS.md#contract), mathematical checks, icon, log | any OS |
| Windows | Overlay bounds, focus and screen pixels, activation and dismissal cycles, fault handling, frame-rate cap, all effects drawn by WPF, setup and settings windows, startup shortcut, single instance, file metadata | Windows |
| Package | One file, x64, no console, standard rights, version data, and `OLEDSentinel.exe --self-test` from an isolated folder. In CI also a normal first launch, a second launch and closing to the tray | Windows |

```powershell
pwsh scripts/build.ps1          # all of the above
```

```sh
# macOS or Linux: compile everything, run the core suite
dotnet build OLEDSentinel.slnx -c Release
dotnet tests/OLEDSentinel.Core.Tests/bin/Release/net10.0/OLEDSentinel.Core.Tests.dll
```

`--self-test [--report file]` checks bundled resources, native calls and the drawing of all effects without opening a window or changing anything. It exits with 0 on success.

## What CI cannot show

A hosted runner has one virtual display, no OLED, no sleep and no lock screen. These remain **unverified until someone completes the checklist below**: appearance on a real panel, mixed-DPI and multi-monitor coverage, real lock, sleep and reconnect behaviour, and CPU, GPU and memory use on real hardware.

## Acceptance checklist

No developer tools needed. Tick each item on the target computer.

**Start**
- [ ] `OLEDSentinel.exe` opens the setup window. No console, no runtime download. (An "unknown publisher" warning is expected.)
- [ ] Properties → Details shows OLED Sentinel and the right version. The shield icon is clear in Explorer and next to the clock.
- [ ] The display list shows the right names, resolutions and primary marker.
- [ ] After **Save and start** the window closes and the tray icon says "Watching" and the chosen display.

**Coverage** (use *Preview full screen*)
- [ ] The chosen display is black from edge to edge: no taskbar, seam or border. Other displays are untouched.
- [ ] Repeat with different scaling per display, with a display left of or above the primary, and with "All displays".
- [ ] The cursor disappears over the overlay and returns afterwards.

**Animations**
- [ ] Preview all thirty. They are smooth and clearly different, and nothing bright stands still.
- [ ] The ten cats look like cats and move like them: walking, kneading, pouncing, blinking.
- [ ] Bioluminescence and Prism look especially good.

**Cycle** (set 1, 2 and 3 minutes)
- [ ] Animation after 1 minute, gradual dimming after 2, plain black after 3.
- [ ] A small mouse movement returns to the desktop at once, from each stage, also when made on another display. The same for a key.
- [ ] The application you were using still has focus. *Known:* a key used to wake the screen also reaches that application, so prefer the mouse or Shift.

**Windows events**
- [ ] Lock (Win+L) while the overlay is visible: the lock screen appears normally, and unlocking shows the desktop.
- [ ] Sleep and resume: the desktop appears, not the overlay.
- [ ] Unplug the chosen display: nothing else is covered and the tray names the missing display. Plug it in: protection resumes.
- [ ] The monitor's own pixel cleaning still runs as usual.

**Resources** (Task Manager)
- [ ] CPU near 0% while watching and while fully black.
- [ ] Acceptable CPU and GPU use while animated. The log shows the time per frame.
- [ ] Memory is steady after ten or more cycles.

**Everyday use**
- [ ] Starting the EXE again opens Settings instead of a second copy.
- [ ] Start at sign-in works after signing out and in. Turning it off removes the entry.
- [ ] Exit, replace the EXE, start it: settings are kept.

Please report problems with the log from `%LOCALAPPDATA%\OLEDSentinel\logs`.
