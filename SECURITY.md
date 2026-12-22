# Security

## Reporting

Please use [private vulnerability reporting](https://github.com/hussein-abdlghani/oled-sentinel/security/advisories/new), not a public issue. This is a one-person project, so answers are best effort. Only the latest release receives fixes.

## What the app can do

It runs with normal user rights, opens no network connection, and reads only *when* the last input happened, never what was typed. It writes to `%LOCALAPPDATA%\OLEDSentinel` and to one shortcut in your Startup folder.

## How releases are protected

- Releases from 1.0.1 on are immutable and carry a build attestation. [Verify a download](docs/RELEASE.md#verify-a-download)
- Only GitHub's own actions run, pinned to full commit hashes. The job that builds and tests has read-only access; no secrets are stored in the repository.
- Packages are locked by content hash and the SDK version is exact.

## What this does not cover

The code was written by an AI agent and has not had an independent security review. The executable has no Windows publisher signature. Whoever controls the maintainer's GitHub account could publish a new malicious version, which is true of any project like this.
