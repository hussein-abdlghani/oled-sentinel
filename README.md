<p align="center"><img src="src/OLEDSentinel.App/Resources/app.png" width="96" alt="OLED Sentinel icon: a glowing pixel inside a shield"></p>

<h1 align="center">OLED Sentinel</h1>

<p align="center">
Covers an idle OLED display with true black and a little moving light.<br>
Move the mouse and your desktop is back.
</p>

<p align="center">
<a href="https://github.com/hussein-abdlghani/oled-sentinel/releases/latest/download/OLEDSentinel.exe"><b>Download OLEDSentinel.exe</b></a>
&nbsp;·&nbsp; <a href="https://github.com/hussein-abdlghani/oled-sentinel/releases/latest">Release notes and checksum</a>
</p>

<p align="center">
<a href="https://github.com/hussein-abdlghani/oled-sentinel/actions/workflows/ci.yml"><img src="https://github.com/hussein-abdlghani/oled-sentinel/actions/workflows/ci.yml/badge.svg?branch=main" alt="CI status"></a>
</p>

![Four of the thirty animations: Bioluminescence, Prism, Helix and Strange Attractor](docs/images/effects.png)

<sub>Drawn by the app's own WPF renderer in CI and cropped and brightened for this page. Not a photo of a display.</sub>

## Install

1. Download `OLEDSentinel.exe` and put it in a folder you intend to keep, for example `C:\Users\you\Apps`.
2. Double-click it.
3. Choose the display to protect and select **Save and start**.

That is all. It keeps running next to the clock and, unless you turn that off, starts when you sign in.

**Requirements:** Windows 11 on an Intel or AMD (x64) computer. No .NET runtime, installer or administrator rights.

**"Unknown publisher":** the file is not digitally signed, so SmartScreen may warn you. You can [verify](docs/RELEASE.md#verify-a-download) that a download was built by this repository before deciding to run it. On a computer managed by an employer or school, ask IT for approval; do not work around the policy.

## What happens when you step away

| No input for | Screen |
|---|---|
| 3 minutes | Black with a sparse animation. A new one every 2 minutes, each of the thirty once before any repeats. |
| 10 minutes | The animation gradually dims. |
| 20 minutes | Plain black. The animation stops completely. |

Times count from your last keyboard or mouse input anywhere in Windows. Any movement, click or key brings the desktop back, also from another display.

You can change the times, displays, brightness, frame rate (15, 30 or 60; default 30) and which animations play. With none selected the screen simply goes black.

![First-run window with display choice, schedule, live preview and animation list](docs/images/setup.png)

<sub>The real window, rendered in CI with sample display names.</sub>

**Tray icon:** double-click for settings. The menu has *Activate now*, *Pause* (15 minutes, 1 hour or until resumed), *About* and *Exit*.

## The animations

![Six of the ten cats: Whiskers in the Dark, Moonlit Companions, Kitty & Yarn, Feline Constellation, Dreaming Kitten and Pawprint Nebula](docs/images/cats.png)

<sub>Also drawn by the app's own renderer in CI, cropped and brightened.</sub>

Bioluminescence · Fireflies · Synapse · Helix · Prism · Lissajous · Fibonacci · Tesseract · Comet · Starfield · Orbital · Supernova · Aurora · Vortex · Chaos · Ripples · Digital Rain · Retro · Life · Strange Attractor

**Cats:** Caramel Wanderer · Dreaming Kitten · Biscuit Maker · Starlight Pounce · Feline Ballet · Whiskers in the Dark · Pawprint Nebula · Kitty & Yarn · Moonlit Companions · Feline Constellation

All are original and computed live: the tesseract is a real 4D projection, the pendulums obey physics, Life follows Conway's rules, and the cats walk with a real four-beat gait. For cats only, choose *Cats* above the animation list. Every effect is tested to leave at least 97% of the screen black and never to keep a pixel lit for long. [How they work](docs/ANIMATIONS.md)

## Good to know

- **It is no guarantee against burn-in.** It replaces static content with mostly black pixels. For long absences, letting the display sleep is better. Keep your monitor's own panel care switched on.
- **Watching a video counts as idle**, because there is no input. Use *Pause* first.
- **A key that wakes the screen also reaches the app underneath.** The overlay never takes focus. Prefer the mouse, or press Shift.
- **Programs that simulate input** to keep a computer awake also keep OLED Sentinel from activating.

### What it does not do

It does not simulate input, keep the computer awake, or change locking, power or security settings. Windows lock and display sleep always take priority. It has no network access, telemetry or updater, and runs with normal user rights.

## Update, move, remove

- **Update:** *Exit* from the tray menu, replace the EXE, start it again. Settings are kept, and new animations are switched on unless you had turned off more than half of the earlier ones. The app never checks for updates; on GitHub choose *Watch → Custom → Releases* to be told.
- **Move:** exit, move the EXE, start it once. The sign-in entry is corrected.
- **Remove:** turn off *Start when I sign in* and save, exit, delete the EXE. To remove settings and logs too, delete `%LOCALAPPDATA%\OLEDSentinel`.

Settings are in `%LOCALAPPDATA%\OLEDSentinel\settings.json`; a small local log is in `logs` next to it. The only other thing the app writes is one shortcut in your Startup folder.

## Status

Automated tests and a self-test of the packaged EXE pass on a hosted Windows Server 2025 machine with one virtual display. **Not verified yet:** appearance on a physical OLED, mixed-DPI and multi-monitor desks, real lock and sleep cycles, and resource use on real hardware. The [acceptance checklist](docs/TESTING.md#acceptance-checklist) covers these, and results are welcome as issues.

## Build it yourself

```powershell
pwsh scripts/build.ps1     # Windows with the .NET SDK version in global.json; creates dist\OLEDSentinel.exe
```

The core, including all animations, also builds and tests on macOS and Linux. See [Testing](docs/TESTING.md), [Architecture](docs/ARCHITECTURE.md), [Releasing](docs/RELEASE.md) and [Security](SECURITY.md). Bug reports are welcome; pull requests are [not accepted](CONTRIBUTING.md).

## About

OLED Sentinel was conceived and directed by Hussein Abdlghani. Implementation, tests, documentation and release automation were developed with Claude Code as an experiment in AI-assisted autonomous software delivery. The original brief is in [PLAN.md](PLAN.md).

[MIT License](LICENSE)
