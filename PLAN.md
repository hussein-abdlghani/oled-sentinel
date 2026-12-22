# OLED Sentinel — One-Shot Implementation & Delivery Contract

> **Mission:** Build, test, document, publish, and maintain a polished, open-source Windows OLED screensaver utility. The owner should not need to write code, install a Windows SDK, manually configure a repository, or operate a CI pipeline. The desired outcome is a real, downloadable `OLEDSentinel.exe` in a successful public GitHub Release.

## 1. Your role and operating mode

You are Claude Code, running on the owner's **Mac**. You are the implementation engineer, test engineer, build/release engineer, repository maintainer, and technical writer for this project. Hussein is the product owner and final Windows acceptance tester.

This is an implementation assignment, not a request for a proposal or for a pile of source files. Execute the work autonomously, from an empty project directory to an actual GitHub release. Do not stop after scaffolding, completing source code, or writing a CI workflow. Use GitHub's hosted Windows runner as your native build/test environment and close the CI feedback loop yourself.

The owner wants a **full AI-authored codebase** with honest attribution. Treat this as a small but professionally engineered public project, not an excuse to invent needless infrastructure.

### Definition of done

- [ ] A new, public GitHub repository exists under the owner's authenticated personal account, with the full source code, a clean commit history, and useful repository metadata.
- [ ] The complete Windows application is implemented, including all **20 distinct, functional procedural animations**.
- [ ] There is a polished first-run experience, system tray integration, settings, monitor selection, shuffle behavior, and automatic startup support.
- [ ] Automated tests exist, pass on Windows CI, and meaningfully validate behavior.
- [ ] A production Release build passes on a standard GitHub-hosted Windows x64 runner.
- [ ] GitHub Releases contains a non-draft, downloadable v1.0.0 release (or agreed initial semantic version), with the **single portable, self-contained executable**, SHA-256 checksum, and clear release notes.
- [ ] README, AGENTS.md, CLAUDE.md, license, CI workflow, test instructions, architecture notes, and relevant contribution guidance are committed.
- [ ] You independently verify the repository URL, successful run, release URL, assets, and checksum. Do not report a release based only on a successful local build.
- [ ] Any Windows desktop / physical OLED validation not executed is transparently listed as pending owner acceptance. CI success must not be described as proof of visual quality or hardware behavior.

The owner's ideal flow is: give you this file → authorize GitHub once if necessary → go make coffee → return to repository and release links → download and double-click the EXE on an authorized Windows device.

## 2. Product definition

**Name:** OLED Sentinel  
**Repository:** `oled-sentinel` (if unavailable, choose an obvious unique suffix and report it; never overwrite an unrelated project)  
**Primary platform:** Windows 11 x64  
**Development host:** macOS, including Apple Silicon  
**Implementation:** C#, .NET 10 LTS, WPF  
**License:** MIT (do not import incompatible third-party assets or code)  
**Distribution:** `OLEDSentinel.exe`, self-contained and single-file, unsigned

OLED Sentinel is a regular desktop utility running in the logged-in user's interactive Windows session. After a configurable period of input inactivity, it displays a fullscreen, pitch-black overlay on the selected display(s), with beautiful, sparse animations. When genuine user input resumes, the overlay dismisses immediately and the normal desktop returns. The process stays in the tray to repeat the cycle.

The primary use case is an external 27-inch 4K QD-OLED attached to a Windows laptop, but do not hardcode the owner's monitor model, resolution, display numbering, or hardware.

### Non-goals and important boundaries

- No Windows service, driver, kernel component, native screensaver registration, or custom login screen.
- No artificial input, mouse jigglers, activity simulation, prevention of session locking, policy bypass, power-plan modifications, or attempts to run on the secure desktop.
- The utility does **not** own system wakefulness. Separately approved utilities or OS settings may manage that responsibility. Windows locking, display sleep, suspend, and monitor maintenance remain authoritative.
- No system-wide certificate trust changes, security exclusions, antivirus bypasses, or administrator dependency. If enterprise policy prevents execution, startup registration, or other operations, fail gracefully and document the appropriate approval route.
- No networking or telemetry in the distributed application; no cloud service, accounts, advertisements, subscriptions, paid services, updater daemon, or internet-dependent animations.
- No claim that animations eliminate burn-in. Display sleep or turning the monitor off is preferable for extended absence. OLED Sentinel does not replace the monitor manufacturer's OLED care or panel refresh routines.
- Keep scope deliberately focused. Do not add a plugin marketplace, dependency injection framework, web server, complex installer, database, or needless abstraction.

## 3. Bootstrap the repository and permissions

Work only in the designated project directory and repository. Inspect existing contents and Git state first. Never publish unrelated files, an existing work repository, credentials, private configuration, or sensitive local-path details.

1. Verify the installed Git and GitHub CLI (`gh`). Install missing prerequisites through the normal Mac package manager if permitted; do not use insecure downloads or global permissions hacks. Check the .NET SDK if useful, but prefer native Windows CI for the canonical build.
2. Check authentication with `gh auth status` and determine the authenticated personal account. If authentication is missing, help Hussein complete `gh auth login` through the browser. If necessary, request the permissions needed to push workflow changes (GitHub CLI authentication may need the workflow scope). Never request passwords, raw tokens pasted into chat, or secrets stored in the repo. Verify HTTPS credential integration if needed.
3. Initialize the new repository with default branch `main`. Preserve the existing configured Git identity; if absent, request or scope a valid repository-local identity instead of silently editing global or inventing an email. Use the user's GitHub no-reply address if appropriate and verifiable.
4. Make professional, logically grouped commits. Retain Claude Code's official commit attribution and Co-authored-by trailer. Do not fabricate identities, emails, signatures, or claims of human authorship.
5. Create the public repository using GitHub CLI, e.g. `gh repo create OWNER/oled-sentinel --public --source=. --remote=origin --push`, only after checking that the directory, contents, repository name, owner and remote are correct. The owner's instructions authorize publishing **this new project only**. If an existing remote or nonempty destination is ambiguous, stop for confirmation rather than overwrite.
6. Configure a succinct repository description, relevant topics (oled, screensaver, windows, wpf, dotnet, csharp, procedural-animation), useful About information and appropriate default branch. Avoid unnecessary repo settings churn.
7. Operate the project through Git and `gh`. No MCP server, GitHub App, personal token in source, or paid service should be required.

A user authentication challenge or a permission prompt may require human interaction; request only that prerequisite, then continue. Do not globally disable security safeguards. No force-push, destructive history rewrite, repository deletion, deletion/replacement of already-published versioned assets, or account-wide changes.

## 4. Architecture and technology

Use a small, understandable solution. Suggested layout (adapt names if warranted):

```text
oled-sentinel/
├── PLAN.md
├── README.md
├── AGENTS.md
├── CLAUDE.md
├── LICENSE
├── CHANGELOG.md
├── CONTRIBUTING.md
├── .gitignore
├── .editorconfig
├── global.json
├── Directory.Build.props
├── OLEDSentinel.sln (or .slnx)
├── src/
│   ├── OLEDSentinel.Core/
│   │   ├── Configuration/
│   │   ├── Idle/
│   │   ├── Protection/
│   │   ├── Animation/
│   │   └── Shuffle/
│   └── OLEDSentinel.App/
│       ├── Animations/
│       ├── Displays/
│       ├── Interop/
│       ├── Rendering/
│       ├── Startup/
│       ├── Tray/
│       ├── Views/
│       ├── Resources/
│       └── app.manifest
├── tests/
│   ├── OLEDSentinel.Core.Tests/
│   └── OLEDSentinel.Windows.Tests/ (if appropriate)
├── scripts/
│   ├── build.ps1
│   └── smoke-test.ps1
├── docs/
│   ├── ARCHITECTURE.md
│   ├── ANIMATIONS.md
│   ├── TESTING.md
│   └── RELEASE.md
└── .github/
    └── workflows/
        ├── ci.yml
        └── release.yml
```

Use a plain `net10.0` core for business logic and deterministic simulation mathematics where practical, and a `net10.0-windows` WPF desktop app for Windows integration and rendering. WinForms `NotifyIcon`/display APIs are acceptable for limited native interop if they simplify the implementation. Keep UI thread ownership explicit and dispose resources correctly. Use current stable packages only when genuinely useful; prefer framework APIs. Pin/test an appropriate .NET 10 SDK via `global.json` and document how to update it.

Enable nullable reference types. Keep warnings visible; make project-owned compiler warnings errors where reasonable. Keep style consistent. The architecture should be readable by a Java/Spring engineer who is new to .NET.

Prefer a small explicit composition root over a DI container. Separate policy decisions, clock/input abstractions, animation simulation, drawing, platform integration and presentation. Do not introduce layers merely to satisfy the suggested directory layout.

### Protection lifecycle

A clear state machine should model at least:

- **Disabled / Paused:** no activation, no rendering.
- **Monitoring:** normal desktop; inexpensive idle polling.
- **Animated protection:** selected display(s) covered by black overlay and current effect.
- **Dimmed protection:** same overlay with capped/fading intensity.
- **Blackout:** black overlay, animation engine stopped.
- **Suspended / session unavailable:** overlay hidden/disposed as appropriate, no rendering; wait for a valid interactive session.

Implement input detection using the documented Win32 `GetLastInputInfo` API (last input for the current logon session). Check errors; do not interpret failed reads as huge inactivity. Handle DWORD tick arithmetic and long uptimes/wraparound correctly; use a monotonic time source for animation/timing and inject clocks for tests. Poll approximately once per second while idle-monitoring; while the overlay is visible, use an appropriately faster lightweight interval independently of animation frames (e.g. 30–100 ms) so dismissal remains responsive even in blackout. Avoid a busy loop.

Do not rely on mouse movement confined to the overlay; any actual resumed input in the session should dismiss it, including input on another connected monitor. Any manual activation must not immediately cancel itself because of the click that triggered it: establish a baseline and detect subsequent actual activity. Do not globally hook or record keystrokes, synthesize/replay input, or intercept secure key combinations.

On resume, stop rendering immediately and hide/close the overlay rather than exit the app. Preserve applications and desktop state. Handle input focus carefully: do not steal focus unnecessarily or forward clicks to another app; use a documented best-effort focus restoration strategy if focus was changed. Never use invasive focus tricks. Test the actual mouse/keyboard behavior manually. Esc should provide an obvious dismissal route wherever supported.

Use appropriate session and power notifications to handle Windows lock, unlock, sleep, resume, display topology changes, and user logoff. Windows lock takes priority; no overlay should cover the lock screen or interrupt secure desktop. Resume monitoring safely, recalculating state rather than instantly flashing an overlay after a topology/session transition. Unsubscribe from events on exit.

### Defaults (editable)

- Protection enabled: true after first-run setup.
- Activate: after **3 minutes total input inactivity**.
- Normal animated protection: total idle 3–10 minutes.
- Dimmed protection: 10–20 minutes, with gradual dimming and/or reduced density.
- Full black: total idle >= 20 minutes; stop the rendering/animation timer entirely. Keep only lightweight necessary monitoring.
- Shuffle all animations; change approximately every 2 minutes while animated; graceful brief fade through black. Never briefly reveal underlying desktop during transition.
- Default FPS cap: 30 (allow 15/30/60; do not render at the 240 Hz monitor refresh rate unless explicitly designed and justified — 60 is the highest supported cap initially).
- Launch at sign-in: first-run option enabled by default; make it clearly visible and confirmable. Do not register startup before setup consent.
- User may configure thresholds, FPS, enabled animation set, shuffle, brightness within supported caps, and target display(s). Validate ordered thresholds, sensible bounds, and all-enabled/all-disabled behavior. Document that thresholds refer to total inactivity, not elapsed time since overlay activation, except explicitly identified preview/manual activation timing.

## 5. Windowing, display selection, and first-run UX

Create a sleek, original, restrained dark UI: black/charcoal surfaces, subtle violet/cyan accent, legible typography, polished spacing, accessible labels and keyboard navigation. No clutter or decorative claims. Application metadata/icon should match this identity. No externally fetched imagery.

First launch opens a concise settings/setup screen with display selection, idle threshold, animation shuffle, startup toggle, and immediate preview/test button. Show detected displays with recognizable names where available (friendly monitor name, resolution, primary/external indicator). Do not guess a selected OLED merely because a monitor is external. If selection is ambiguous, let the user choose. Explain the startup toggle and persist settings only after successful validation.

After saving, close settings to tray and start monitoring. Future launches are quiet unless there is a recoverable configuration issue requiring attention. Provide a real functional Settings window for changing preferences and seeing the current selected monitor/status.

Window behavior:

- Cover the full selected monitor bounds, not just its work area. True undecorated, borderless, topmost black window in the interactive desktop, no visible taskbar button, no taskbar/desktop gaps, no window chrome.
- Support selecting one display or all displays. Use a correct DPI-aware multi-monitor strategy; explicitly handle WPF device-independent units vs native physical-pixel monitor bounds and negative coordinate offsets. Store a stable display identity where available and handle mapping failures. Per-monitor DPI awareness must be validated on mixed-scaling arrangements.
- Cursor should be hidden over the visible overlay and restored on every exit/dismissal path. Hide it locally, without leaking a global cursor-hide count.
- No focus stealing, no overlays on unintended monitors. Do not unexpectedly cover the primary monitor if a chosen display disappears. Suspend protection for an unavailable chosen monitor, indicate that status in the tray/settings, and recover when an appropriate display returns.
- Use an opaque black background (`#000000`), not transparency or a dark-gray approximation. Preserve true black in the rendering surface; note that final hardware behavior/OS color pipeline is not guaranteed solely by a color constant.
- Prefer hardware-accelerated WPF rendering and a suitable DPI-correct drawing surface. Avoid unnecessary full-window transparency, costly full-screen blur/bitmap effects, and per-frame allocation of thousands of WPF objects.
- If a renderer/overlay error occurs, contain it, log it, and dismiss the overlay safely. Never trap the user behind a broken black window. Consider an optional explicit preview/test mode, with visible dismissal guidance outside the protected UI.

Provide a functional tray menu with status, Activate now, Pause/Resume (optional bounded pause choices), Settings, About/version, and Exit. Exit truly terminates the process after disposing windows, timers, event subscriptions, tray icon and startup-related resources. UI previews must show actual procedural rendering, not mock pictures. Avoid falsely claiming OLED detection or device-specific calibration.

Enforce a single application instance using a user/session-appropriate named mutex or comparable mechanism. A second launch should exit cleanly or bring settings to the existing instance using a small safe mechanism. Never start duplicate overlays.

## 6. The animation collection — all twenty are required

**Design language:** almost entirely black pixels, a small and continually changing illuminated area, restrained luminance, smooth organic movement, no fixed logos, text, bars, bright corners or persistent static shapes. The unlit canvas is part of the artwork.

Target very sparse content (roughly 1% illuminated area when practical; this is an artistic/performance target, not a calibrated burn-in guarantee). Use small, thin, low-opacity primitives, soft fades and modest color accents; avoid sustained white or high-luminance areas. Do not rely solely on animation to protect the panel. Use true full black at extended inactivity.

All animations must be original, procedural, real-time, offline, seedable where practical, and resolution-independent. No videos, GIFs, downloaded images, background wallpapers, web assets, fonts requiring a new license, or repetitive demo placeholders. Each animation must genuinely implement its proposed concept, be recognizable, and differ from the others in its behavior, not just its color palette.

| # | Animation | Required concept / visual behavior |
|---|---|---|
| 1 | **Bioluminescence** | Recognizable drifting translucent jellyfish-like organisms. Pulsating bells, organically undulating articulated tentacles, tiny sparse light particles, smooth body locomotion, cyan/violet accents. This and Prism are flagship effects: prioritize visual quality. |
| 2 | **Fireflies** | Sparse independent particles with gentle steering and asynchronous, smooth pulse envelopes. Never a static twinkling grid. |
| 3 | **Synapse** | Small, evolving branching networks with electrical pulses traveling along segments; connections fade and regenerate so no persistent bright web. |
| 4 | **Helix** | Animated double-helix structure with rotating, perspective-like strands and occasional connecting rungs, gently traveling across the screen. |
| 5 | **Prism** | Rotating wireframe crystalline polyhedra (e.g. octahedron, tetrahedron, icosahedron) with real 3D projection, spectral edge color, depth-based opacity, and slowly drifting position. |
| 6 | **Lissajous** | Parametric harmonic curves using independent oscillator phases/frequencies; graceful evolution of ratios, phase, scale and position with fading short traces. |
| 7 | **Fibonacci** | Golden-angle or Fibonacci-inspired phyllotaxis/spiral arrangements that grow, dissolve and reform; a moving, sparse mathematical motif, not a fixed spiral wallpaper. |
| 8 | **Tesseract** | Genuine 4D hypercube vertices/edges with rotation in 4D planes, projected 4D→3D→2D, depth-modulated lines and safe projection denominators. |
| 9 | **Comet** | Wandering luminous nucleus with a bounded particle trail that fades according to age, organic trajectories that roam the display. |
| 10 | **Starfield** | Sparse perspective depth field with stars moving through space and occasionally replenished; small points and restrained brightness without full-screen flashes. |
| 11 | **Orbital** | A tiny moving celestial system with several bodies or particles following gravitationally inspired trajectories, fading orbital traces, and slowly evolving orientation. Stable bounded motion. |
| 12 | **Supernova** | Gentle formation of a small star followed by an expanding particle burst, with restrained peak brightness, particles fading into black; no abrupt full-screen flashes. |
| 13 | **Aurora** | A few slender, continuously morphing luminous strands/ribbons generated from smooth waves/curves; no large bright full-screen gradient. |
| 14 | **Vortex** | Particles moving in a changing vector flow field, visualized through time-limited streamlines; no persistent center hotspot. |
| 15 | **Chaos** | Numerically integrated double-pendulum motion (or equally faithful double-pendulum dynamics), animated short fading tip trails, moving center; bounded stable timestep. |
| 16 | **Ripples** | Sparse interference-inspired expanding wave rings initiated at drifting/random positions; damped intensity and limited active rings. |
| 17 | **Digital Rain** | Sparse independently moving procedural glyph trails using a bundled/system font or original simple glyphs, fading over time; not a copy of a particular film/interface. |
| 18 | **Retro** | Original bouncing neon line/polygon geometry with moving vertices, reflective boundaries and short fading trails. |
| 19 | **Life** | Actual Conway's Game of Life (B3/S23), sparse seeded colonies with a moving viewport or evolving bounded patches, safe reseeding when a colony stagnates; avoid fixed illuminated cells. |
| 20 | **Strange Attractor** | Numerically integrate a Lorenz or comparable documented strange attractor, project its 3D points and draw a bounded fading trail; rotating/drifting viewpoint. |

### Animation engine contract

Use an extensible registry of animation descriptors/IDs, factories and metadata. Keep simulation separate from WPF drawing where practical so meaningful tests can run without an interactive desktop. An illustrative WPF-side contract might provide `Initialize(context)`, `Update(deltaTime)`, `Render(DrawingContext)`, and `Dispose()`; adapt it rather than blindly coupling the Core to WPF. Each instance owns only its own resources and random stream.

- Use frame-rate-independent motion, bounded integration steps with a catch-up limit for numerical simulations, and finite-number/overflow safeguards. Avoid simulating a huge backlog after sleep or debugger pause.
- Define quality/intensity budgets (particle count, trace history, line thickness, alpha, frame rate); reuse arrays/buffers/brushes as reasonable, bound all histories and resource caches. Scale content by viewport dimensions, not hardcoded 4K values.
- Implement predictable random seeding for tests and varied seed/parameter choices in normal sessions.
- Implement a **shuffle bag**, not independent random selection: every enabled effect appears exactly once per cycle, include a boundary no-immediate-repeat rule when more than one is enabled, and handle single/zero enabled animations intentionally. With zero selected, either explicitly choose blackout-only or require one; document and test the chosen behavior.
- Shuffle should persist across repeated activations during the process lifetime so that short coffee breaks do not restart the bag. Persist cycle state across app restarts only if easy and justified; do not overengineer.
- Change effects smoothly at the configured interval; fade old effect to black, release old resources, create new effect, fade in. Avoid multiple costly simultaneous simulations. No exposure of underlying static desktop.
- Pause/dispose animation rendering immediately when not visible, when blacked out, or on exit. Debug or demo preview must not silently remain active after its window is closed.
- Provide a settings animation list so the user can enable/disable and preview each of the twenty.
- Treat low refresh and actual runtime performance as first-class features; choose WPF drawing primitives or a lightweight custom control rather than 20 entirely separate UI hierarchies. Track measured behavior in diagnostics, not unsupported claims.

## 7. Packaging and consumption — zero Windows build dependencies for the user

The canonical deliverable is **one portable EXE**, not a ZIP with dozens of DLLs and not an installer. Target Windows x64 (Intel/AMD). WPF is Windows-only; the Mac can host source development and possibly cross-target builds but the canonical artifact must be built on Windows.

Use publish configuration equivalent to:

```xml
<PropertyGroup>
  <OutputType>WinExe</OutputType>
  <TargetFramework>net10.0-windows</TargetFramework>
  <UseWPF>true</UseWPF>
  <RuntimeIdentifier>win-x64</RuntimeIdentifier>
  <SelfContained>true</SelfContained>
  <PublishSingleFile>true</PublishSingleFile>
  <IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>
  <PublishTrimmed>false</PublishTrimmed>
  <EnableWindowsTargeting>true</EnableWindowsTargeting>
  <AssemblyName>OLEDSentinel</AssemblyName>
</PropertyGroup>
```

Validate the final publish behavior with the actual SDK. Do not enable trimming or Native AOT just to reduce size (WPF compatibility matters more). Allow the runtime's normal native self-extraction under the user's temp directory; no manual extraction is required. Separate debug symbols are acceptable in CI or for debugging, not required in the user download. Use deterministic/reproducible build settings where practical without claiming binary reproducibility unless verified.

**Professional executable polish:**

- An original custom multi-resolution Windows icon (.ico, including large and small sizes); design a simple luminous OLED/shield/abstract motif against black, recognizable at tray scale. Embed it in EXE and use the same identity for the tray/application windows. Create original local assets; record how to regenerate if useful.
- Embedded product title: OLED Sentinel; description: OLED Display Protection Utility; publisher/author metadata accurately identifies Hussein / project, not a fictitious company or trusted signer.
- Consistent semantic product, assembly and file versions derived from a controlled source/release version, verified on the built executable. Set appropriate copyright.
- Windows application manifest requesting `asInvoker` / standard user privileges and appropriate DPI handling. No visible console window on normal launch.
- Unsigned executable (no commercial certificate, paid signing service, self-signing workaround or certificate import). File metadata is not a digital signature. Document possible SmartScreen/application-control handling through legitimate approval.
- SHA-256 checksum published separately for release integrity (not a signature). Verify against the exact downloadable EXE.

### First-time user flow

1. Open GitHub Releases and download `OLEDSentinel.exe`.
2. Copy it to a permanent user-writable path of the user's choice (e.g. a folder under their user profile).
3. Double-click.
4. Select monitor(s) and preferences in the first-run window, then save. Optional immediate test/preview.
5. Utility disappears to system tray and works.

No Windows .NET runtime, Visual Studio, SDK, Git, NuGet, PowerShell setup steps, or administrator permissions are required **for normal consumption**, assuming the OS and approved application policy allow execution.

### Configuration, startup, update, uninstall

Store user data in `%LOCALAPPDATA%\OLEDSentinel\`, e.g. `settings.json` and `logs\`. Create directories automatically. Version configuration schema, use typed settings, validate and migrate necessary values. Save atomically where possible. Handle missing, corrupt, unsupported or inaccessible configuration with sensible defaults, recovery information and safe behavior (do not silently discard a selected monitor if fallback could unexpectedly obscure work). Optionally preserve a corrupt file with a bounded backup count. Keep logs local, small, rolling/bounded, privacy-conscious; never log key contents, credentials, other apps' windows, screenshots or unnecessary personal data. Include useful startup, state transition, rendering error, config and display diagnostics.

For automatic startup use an explicitly user-controlled entry/shortcut in the current user's Startup folder or a similarly simple supported **per-user** mechanism. No service or scheduled task needed. Prefer a shortcut pointing to the current EXE path; verify registration state and report failure honestly. Update/repair only this app's own entry if the executable is relocated. Never modify unrelated startup entries. Respect policy denial; no elevated workaround.

Update: Exit tray app → replace EXE at the same path → double-click. Configuration survives; startup remains valid. No updater service. Uninstall: disable startup, exit, delete EXE; optionally remove this app's local data through a clearly labeled and confirmed cleanup option or documented manual step. Never delete unrelated files or attempt to remove the running executable via tricks.

## 8. Testing and validation

Tests are not optional and are not an exercise in artificially increasing coverage. Write meaningful, deterministic automated tests plus a realistic Windows acceptance checklist. Use a mainstream stable .NET test framework and test pure logic without relying on real-time sleeping or an actual display. Avoid mocking every line of code; use fake clocks/input/display providers at boundary seams.

### Automated test matrix

At minimum cover these cases:

| Area | Required cases |
|---|---|
| Idle timing | Just below / exactly at / above activation threshold; input resets baseline; repeated cycles; tick wraparound; invalid input API result; timing discontinuity/suspend. |
| State machine | Monitoring→animated→dim→black; dismissal from each visible state; paused/disabled behavior; manual activation; lock/unlock/sleep/resume; no rendering while black or not visible; proper state after errors. |
| Configuration | Initial defaults, valid round trip, invalid threshold ordering and bounds, missing fields, corrupted JSON, schema version behavior, atomic/preservation behavior, inaccessible destination handling. |
| Shuffle | All 20 represented exactly once per cycle; no repeat across boundaries; subset changes, single/zero selection, deterministic seeded execution. |
| Animation registry | Exactly 20 unique stable IDs, correct labels/factories, each can initialize/update/render or emit valid draw data, reset and dispose. No stub effect. |
| Simulation | All effects tested across multiple seeds, synthetic viewports (including 4K, ultrawide, portrait and resize), varied frame deltas and bounded long-running iterations; no NaN/Infinity, runaway particle/trail counts or exceptions. Include domain-specific checks where possible (e.g. 32 tesseract edges, Life blinker evolution, stable projection/integration). |
| Resource lifecycle | Repeated activation/dismissal and animation transitions; timer and renderer stop/dispose; cleanup idempotent; fake/instrumented resource counts remain bounded. |
| Monitor/display logic | Primary/non-primary, disconnected selected target, multiple/negative-offset displays, mixed DPI conversions, safe fallback behavior. Test pure conversion/mapping logic separately from actual Windows APIs. |
| Startup and file handling | Generating/reading the correct app-specific startup entry, enable/disable idempotence without altering unrelated entries; use isolated test paths/providers. |
| Packaging | Windows publish succeeds; canonical executable exists, expected metadata and x64 architecture; clean publish directory/asset checks; checksum matches. |

Use actual assertions and fail CI on failures; do not ignore failing tests or mark tests passing through skips. Include a release build smoke test appropriate to Windows CI. If adding a `--self-test`/diagnostic mode, make it finite, side-effect-free (no startup registration, lock/power actions, or persistent user config), documented, and capable of validating bundled startup/renderer prerequisites. It must report a meaningful exit status. Do not conflate starting a process with proving all UI functionality.

Include representative offscreen render tests or actual rendered animation captures on Windows if reliably feasible (STA/DPI aware). These are useful for catching broken drawing, but CI runner graphics/desktop availability may differ from a local interactive OLED. Do not make flaky UI automation a release gate without a stable execution setup. Never fake screenshots or claim visual review of frames not generated/reviewed.

### Owner's acceptance test (document in docs/TESTING.md)

Provide a concise copy/run/test checklist for the very first Windows run, without requiring developer tools:

- EXE launches without an additional runtime installation or console window, where permitted.
- Right icon and executable version metadata; tray and settings behave correctly.
- Actual monitor selection, 4K and mixed-DPI fullscreen coverage, true black/no seams, no accidental coverage of unselected displays.
- Test all 20 real effects using preview/manual selection; flagship Bioluminescence and Prism are particularly polished. Inspect actual color, density, motion and distinctness.
- Use a temporary one-minute threshold; verify activation, single mouse flick dismissal, keyboard input, activity on another display, fade transition, dim, full black and return to monitoring. A mouse flick should return to work without an extra interaction; a click used to dismiss the overlay need not be replayed. Verify that no keys or clicks are synthesized/replayed and document any focus limitations.
- Verify standard Windows lock, unlock, sleep/resume, and selected-display disconnect/reconnect safely take priority; monitor OLED care continues as designed by its manufacturer.
- Check Task Manager: negligible background CPU when idle/black and reasonable animation overhead with bounded memory on the user's hardware. Repeat cycles; watch for leaks.
- Toggle startup, relaunch, exit, and replace EXE while preserving config. Confirm duplicate instance handling.

Aim for near-zero CPU when passively monitoring/blackout (no frame work), limited overhead at 30fps, responsive dismissal, bounded memory and no visible static bright hotspot. A useful engineering target is dismissal beginning within ~100 ms of observed input while visible; actual results depend on scheduler, display and integration. Do not fabricate measurements. Document exact measured values/conditions if you can benchmark in CI; otherwise label performance as an acceptance target, not a verified benchmark.

## 9. GitHub Actions — native Windows build AND actual release

This is also a GitHub Actions CI exercise. Build professional, minimal workflows using **standard** GitHub-hosted Windows runners (e.g. `windows-latest` or an explicit supported x64 Windows runner label). No larger paid runners, self-hosted VM, proprietary services, or unnecessary infrastructure. Public repos receive free standard-runner compute subject to GitHub's platform limits; minimize artifact/storage overhead and never enable paid products. Check current GitHub and .NET documentation/tools when choosing runner/action versions.

### CI workflow

- Trigger on pushes to `main`, relevant branches, pull requests as appropriate, and manual dispatch.
- Use least-privilege permissions, usually `contents: read`; no secrets for PR builds. Checkout safely (disable credential persistence if unnecessary), setup the selected .NET 10 SDK, restore dependencies, build Release, run automated tests and a real Windows publish/smoke check.
- Use trustworthy official actions at compatible pinned versions (prefer verified immutable commit SHA pins with human-readable version comments). No unreviewed third-party actions or dangerous use of untrusted PR data in shell scripts. Avoid `pull_request_target` execution of untrusted code.
- Use sensible timeouts, cancellation/concurrency for superseded branch runs, readable step names and useful test log/artifact outputs. Keep retention short and use standard runners.
- Provide actionable failures with nonzero exit code. Build output and test result artifacts may be retained for debugging but should not become uncontrolled storage. The test and publish command lines must match local documented scripts/configuration.
- Add a CI status badge in README pointing to the actual repository/workflow only after existence is verified.

### Release workflow

Trigger on explicit semantic version tags (`vX.Y.Z`, optionally a documented prerelease form). For `v1.0.0`:

1. Checkout the tagged commit and derive/validate the version. Never use arbitrary untrusted input to construct shell commands.
2. Run restore, build, all required tests and package the same tested tagged source/version on the standard Windows runner.
3. Publish production Win-x64 self-contained single-file `OLEDSentinel.exe` into a clean staging directory. Confirm package completeness and execute the documented smoke test. Generate SHA-256 checksum with predictable naming (e.g. `OLEDSentinel.exe.sha256`, textual hash plus filename).
4. Upload exactly the intended public assets and useful concise release notes, not unrelated files, test logs, user data, source secrets, temp files or PDBs. GitHub's automatically generated source archives are fine.
5. Use GitHub's built-in short-lived workflow `GITHUB_TOKEN` with explicit `contents: write` only for the release-writing job/steps; keep ordinary build jobs read-only. Use GitHub CLI/API and standard workflow integration; no long-lived PAT in repository secrets just for releases.
6. Publish a release only after every required validation succeeds. If release already exists, do not silently overwrite published assets or retag a different commit. Fail clearly or verify an identical completed release. If a release was not created and the tagged commit is incorrect, fix on main and choose a new version/tag; never rewrite a published tag. Handle prereleases explicitly if used.
7. Verify release assets are available for an unauthenticated public download and checksum matches the staged artifact. Mark a stable v1.0.0 as the initial current release when appropriate.

Local `scripts/build.ps1`: one command from repo root on Windows, checks SDK and platform, restores/builds/tests/publishes into a clear dist directory; helpful errors and usage. The owner is not required to run it. Optionally document macOS-supported Core tests/cross-target development separately; do not make Mac WPF execution a prerequisite.

## 10. Autonomous implementation and CI remediation loop

Work in logical, complete increments. A suggested sequence:

- Bootstrap tooling and auth; inspect repository directory and define concise implementation checklist.
- Set up solution, core state/idle logic, config, test harness, packaging, and baseline CI. Make initial meaningful commit and push; get real Windows CI feedback early.
- Implement desktop/tray/settings/monitor/startup lifecycle; add tests; push and observe CI.
- Implement all 20 animation modules and math/renderer/shuffle tests; integrate previews, settings and polish. Push and observe CI.
- Complete metadata, custom icon, documented validation, release workflow and final review. Generate initial version only after green main CI and confirmation that release file list is clean.

**Operate the feedback loop yourself.** Use `gh run list`, `gh run view`, `gh run watch <run-id> --exit-status`, `gh run view <run-id> --log-failed` and available CLI commands to find, watch and diagnose the run for the exact pushed SHA. Verify results correspond to the correct commit, not an earlier green build. When CI fails, inspect logs, identify root cause, implement a fix, run relevant available checks, commit/push and watch again. Do not outsource trivial compilation fixes or log retrieval to Hussein. Do not bypass failed tests to manufacture a green run.

Set a sensible bound (e.g. up to five consecutive remediation iterations for one persistent blocker, extend only when genuine progress warrants it). Stop and report the actual remaining blocker if authorization, platform limits, or a non-fixable failure prevents successful release. Honor repository scope and do not spam CI. Never report success if validation or release publication failed.

After green final main CI, generate version tag and push using your existing authenticated Git access; monitor release workflow to completion. Verify `gh release view` and assets, download them to a temporary directory if necessary and independently verify SHA-256. Provide owner the exact release URL and direct public asset link verified from output. If CI succeeded but a release failed, continue remediation within the scope rather than leaving a partially fulfilled task.

Git commit and release attribution: preserve Claude's official Co-authored-by trailer on implementation commits, and include clear AI collaboration disclosure in README/release documentation. The user's account owns the repository; Claude authors code. Be transparent and do not claim digital signing merely because attribution exists.

## 11. Documentation and public project quality

### README.md (owner-facing and public-facing)

Create a proper, polished README with:

- What OLED Sentinel actually does; clear non-goals and safe use (no session security/power-policy override).
- Prominent real GitHub release/download link and verified CI status badge.
- Installation (copy, double-click, configure); system requirements; no runtime or admin requirement where execution is approved.
- Actual first-run/tray/settings features and twenty animation catalog, with representative effects.
- Precise default thresholds, shuffle, FPS, monitor selection and tray workflow.
- Configuration/storage, auto-start behavior, exiting/updating/uninstalling, expected unsigned-binary behavior and legitimate application approval route.
- Screenshots or short visual samples **only if generated from the actual app** and honestly labeled as actual UI/offscreen render. If unavailable, document pending screenshots/Windows visual review rather than fabricating them; do not block an otherwise verified release solely on a missing physical hardware image.
- Build/test/release instructions; architecture summary; MIT license; AI collaboration disclosure; limitations and current validation status.

Suggested disclosure: “OLED Sentinel was conceived and directed by Hussein. Implementation, tests, documentation and release automation were developed with Claude Code as an experiment in AI-assisted autonomous software delivery. Windows/OLED hardware validation is documented separately.” Adjust if actual work differs. Do not embed private personal or employment details.

### AGENTS.md and CLAUDE.md

Write repository-root `AGENTS.md` as the durable engineering contract for future coding agents, with concise, useful project purpose, build/test/publish commands, architecture and extension conventions, Windows-vs-Mac boundary, safety/non-goals, animation test rules, coding/testing standards, repository scope, version/release rules, attribution, and prohibition on secrets/paid services. Keep instructions operational, not a copy of every design paragraph.

Write `CLAUDE.md` as a short Claude Code-specific entry point that imports or explicitly references `AGENTS.md` and describes the CI feedback loop. Do not duplicate inconsistent rules or bake credentials/permissive global tool settings into repository files.

Other docs: `ARCHITECTURE.md` (state machine, rendering/monitor lifecycle and extension example), `ANIMATIONS.md` (math/design/intensity/performance contracts and 20 concrete effect descriptions), `TESTING.md` (actual tests + hardware checklist), `RELEASE.md` (CI/tag/version/assets, recovery and verification), `CONTRIBUTING.md`, and `CHANGELOG.md`. Include actual MIT license text. All code, documents, and assets must agree with implemented behavior; no stale template placeholders or fake badge links.

## 12. Final handoff

Do not send a long generic completion essay. Return:

1. Exact GitHub project URL.
2. Exact verified release URL and direct executable asset URL.
3. Release version and SHA-256 of the downloadable EXE.
4. Final commit SHA and CI/release run links and statuses.
5. Concise list of tests actually executed, counts/outcomes and runtime/graphics limitations.
6. Any scoped decisions you made, known issues and remaining physical Windows/OLED acceptance checks.
7. A brain-dead user instruction: download EXE, place in a permanent user-writable folder, double-click, select the OLED, configure once and forget it.

Be honest: a hosted Windows CI runtime does not substitute for an interactive Windows desktop or the target monitor. If unable to create the public repo/release due to credentials, unavailable tools, permissions, CI failure or another blocking condition, give the smallest necessary human action and continue when authorized; do not present a local build or simulated URL as the delivered release.

**Begin now. Build and deliver the actual repository and application. No proposal-only response.**
