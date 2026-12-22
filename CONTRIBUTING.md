# Contributing

Bug reports and focused pull requests are welcome. For a new feature, open an issue first; the scope is deliberately small (see "What it does not do" in the README).

1. Install the .NET 10 SDK. No other tools are needed.
2. Read [AGENTS.md](AGENTS.md) for commands and rules and [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for the structure. Both apply to people and coding agents alike.
3. Add a test for the behaviour you change, then run `pwsh scripts/build.ps1` on Windows. On other systems run the core tests and let CI check the rest.
4. For a new or changed effect, attach the image produced by the `frames` command.

In a bug report, include the version, Windows version, display arrangement and scaling, and the relevant lines of `%LOCALAPPDATA%\OLEDSentinel\logs\oled-sentinel.log`. The log contains monitor names but no keystrokes, window titles or screenshots.

By contributing you agree that your work is released under the MIT License. Say so if a contribution was AI-assisted.
