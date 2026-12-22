# Changelog

Versions follow [Semantic Versioning](https://semver.org).

## [1.2.0] - 2026-12-22

The ten cats are gone again. They looked good in still pictures but not in motion.

- Back to the twenty original animations. The *Cats* link is removed as well.
- Your other choices are kept. If only cats were selected, all twenty animations are switched on.
- The fix from 1.1.0 for an overlay that sometimes did not turn black is still included.

**Update:** choose *Exit* in the tray menu, replace `OLEDSentinel.exe`, start it again.

**New here:** download `OLEDSentinel.exe`, put it in a folder you intend to keep, and double-click it. It is not signed with a Windows publisher certificate, so SmartScreen may warn. On a managed computer, ask your IT department for approval.

**Not verified yet:** behaviour on a physical OLED, mixed-DPI multi-monitor desks, and real lock and sleep cycles.

## [1.1.0] - 2026-12-22

Ten cats. There are now thirty animations.

- **Caramel Wanderer** strolls, stops and looks around.
- **Dreaming Kitten** sleeps, breathes and twitches.
- **Biscuit Maker** kneads ripples into the dark.
- **Starlight Pounce** stalks, wiggles and leaps at a star.
- **Feline Ballet** stretches in spectral wire.
- **Whiskers in the Dark** appears, blinks slowly and is gone.
- **Pawprint Nebula** leaves prints that turn into stars.
- **Kitty & Yarn** plays with a rolling ball.
- **Moonlit Companions** meet, circle and rest side by side.
- **Feline Constellation** gathers from stars and scatters again.

All are drawn live and follow the same limits as the others: mostly black, always moving, no flashes. A new *Cats* link above the animation list selects only them.

**Fixed:** with all animations turned off, the overlay occasionally opened without turning black, so the desktop stayed visible. The overlay now repaints itself right after it appears and every two seconds. Earlier versions are affected.

**Update:** choose *Exit* in the tray menu, replace `OLEDSentinel.exe`, start it again. Settings are kept. The cats are switched on, unless you had turned off more than half of the animations; then your selection stays as it is and you can add them in the settings.

**New here:** download `OLEDSentinel.exe`, put it in a folder you intend to keep, and double-click it. It is not signed with a Windows publisher certificate, so SmartScreen may warn. On a managed computer, ask your IT department for approval.

**Not verified yet:** how the cats look on a physical OLED, behaviour on mixed-DPI multi-monitor desks, and real lock and sleep cycles.

## [1.0.1] - 2026-12-22

Supply-chain hardening. The app behaves exactly like 1.0.0.

- First immutable release: its files and tag cannot be changed after publication.
- The executable carries a signed attestation that ties it to this repository, commit and build workflow. [How to check it](https://github.com/hussein-abdlghani/oled-sentinel/blob/main/docs/RELEASE.md#verify-a-download)
- The .NET SDK version is pinned exactly and NuGet packages are locked by content hash.

**Update:** choose *Exit* in the tray menu, replace `OLEDSentinel.exe`, start it again. Settings are kept.

**New here:** download `OLEDSentinel.exe`, put it in a folder you intend to keep, and double-click it. It is not signed with a Windows publisher certificate, so SmartScreen may warn. On a managed computer, ask your IT department for approval.

**Not verified yet:** behaviour on a physical OLED, mixed-DPI multi-monitor desks, and real lock and sleep cycles.

## [1.0.0] - 2026-12-22

First release.

- Covers the displays you choose with true black after a period without input, and gets out of the way on any movement or key.
- Twenty original procedural animations, shuffled so that each plays once per cycle. Dims after 10 minutes and turns fully black after 20 by default.
- First-run setup with a live preview, notification-area menu, pause options and optional start at sign-in.
- Handles several displays, mixed scaling, disconnected displays, lock, sleep and resume.
- One portable x64 file. No installer, .NET runtime, administrator rights, network access or telemetry.

**Install:** download `OLEDSentinel.exe`, put it in a folder you intend to keep, and double-click it.

**Not signed:** Windows SmartScreen may warn about an unknown publisher. Compare the checksum below before choosing to run it. On a managed computer, ask your IT department for approval.

**Validation:** automated tests and a packaged self-test pass on a hosted Windows Server 2025 runner. Behaviour on a physical OLED, on mixed-DPI multi-monitor desks and across real lock and sleep cycles has not been verified yet; see [docs/TESTING.md](https://github.com/hussein-abdlghani/oled-sentinel/blob/main/docs/TESTING.md).

Implemented with Claude Code under the direction of Hussein Abdlghani.
