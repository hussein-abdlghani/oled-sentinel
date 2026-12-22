# Releasing

1. Set `Version` in `Directory.Build.props` and add a `## [X.Y.Z] - date` section to `CHANGELOG.md`. That section becomes the release notes.
2. Push to `main` and wait until CI is green **for that commit**.
3. Tag the same commit:

   ```sh
   git tag -a vX.Y.Z -m "OLED Sentinel X.Y.Z" && git push origin vX.Y.Z
   ```

4. The [Release workflow](../.github/workflows/release.yml) then
   - checks that the tag matches the declared version,
   - builds, tests, publishes and smoke-tests the tagged source on Windows with read-only permissions,
   - in a separate job with write permission, creates a draft with exactly `OLEDSentinel.exe` and `OLEDSentinel.exe.sha256`, then publishes it,
   - downloads both files without credentials and compares them with what was built.

Only stable `vX.Y.Z` tags are supported; there is no prerelease channel.

## Verify a download

```powershell
(Get-FileHash OLEDSentinel.exe -Algorithm SHA256).Hash   # compare with OLEDSentinel.exe.sha256
```

The checksum detects a damaged or altered file. It is not a digital signature, and the EXE is not signed.

## If something fails

- **Before a release exists** (build or tests failed): fix `main`, raise the version, and use a new tag.
- **A leftover draft** from an interrupted upload: delete the draft, then re-run the failed job.
- **After publication:** never move the tag or replace files. Publish a new patch version and mention the problem in the older release's notes.

## Updating dependencies

- **SDK:** change `sdk.version` in `global.json`. `rollForward: latestFeature` already accepts newer 10.0 SDKs. The runtime is bundled, so .NET security fixes reach users only through a new release.
- **Actions:** pin the full commit SHA and keep the version comment.
