# Changelog

Versions follow [Semantic Versioning](https://semver.org).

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
