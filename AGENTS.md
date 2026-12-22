# Working on OLED Sentinel

Windows tray utility: after a period without input it covers chosen displays with black and sparse procedural animation. C#, .NET 10, WPF. Public MIT project.

## Commands

| Task | Command | Where |
|---|---|---|
| Everything CI does | `pwsh scripts/build.ps1` | Windows |
| Compile all projects | `dotnet build OLEDSentinel.slnx -c Release` | any OS |
| Core tests | `dotnet tests/OLEDSentinel.Core.Tests/bin/Release/net10.0/OLEDSentinel.Core.Tests.dll` | any OS |
| One test class | add `-class '*Robustness*'` | |
| Look at effects | `dotnet run -c Release --project tools/OLEDSentinel.Dev -- frames <folder> [effect-id ...]` | any OS |
| Rebuild the icon | `dotnet run -c Release --project tools/OLEDSentinel.Dev -- icon src/OLEDSentinel.App/Resources/app.ico` | any OS |

macOS and Linux can compile the WPF app but not run it. Windows behaviour counts as verified only by the CI run for the exact commit.

## Layout

- `src/OLEDSentinel.Core`: plain `net10.0`. State machine, idle arithmetic, settings, shuffle, all effects. No Windows or WPF types.
- `src/OLEDSentinel.App`: WPF windows, rendering, Win32 interop, tray, startup. `Program.cs` is the composition root; there is no DI container.
- `tools/OLEDSentinel.Dev`: software rasteriser, effect sheets, icon generator. Not shipped.
- Details: `docs/ARCHITECTURE.md`, `docs/ANIMATIONS.md`.

## Rules

- **Never** synthesise input, hook keyboards, block locking or sleep, request elevation, add networking or telemetry, or cover a display the user did not choose.
- The overlay must always be escapable. Any failure hides it (`ProtectionController.FailSafe`).
- Keep decisions in Core behind explicit time and input parameters, so tests need no sleeping or real display.
- Effects: seeded randomness from `Rng`, sizes in `U`, bounded state, no allocation of unbounded lists, no WPF. Effect IDs are stored in user settings and never change.
- If `EffectAppearanceTests` fails, change the effect, not the limit. The limits (sparse, moving, no flashes) are the product.
- Warnings are errors. Prefer framework APIs to packages. Do not add layers or options without a present need.
- Every behaviour change needs a test that would fail without it. Do not skip or loosen tests to get a green run.
- Do not claim hardware, visual or performance results that were not measured. Unverified items stay listed in `docs/TESTING.md`.
- No secrets, personal data or paid services. Only `actions/*`, pinned to full commit SHAs. The SDK is pinned exactly; after changing it or a package, run `dotnet restore OLEDSentinel.slnx --force-evaluate` and commit the lock files.

## Versions and releases

`Version` in `Directory.Build.props` is the only source. Release steps are in `docs/RELEASE.md`. Never move or reuse a published tag and never replace published assets; ship a new version.

Commits: imperative subject, one logical change. AI-assisted commits keep their `Co-Authored-By` trailer.
