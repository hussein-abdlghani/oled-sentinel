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
   - in a separate job with write permission, attests the build and creates a draft with exactly `OLEDSentinel.exe` and `OLEDSentinel.exe.sha256`, then publishes it,
   - downloads both files without credentials, compares them with what was built, and checks the attestation and that the release is immutable.

Only stable `vX.Y.Z` tags are supported; there is no prerelease channel.

## Verify a download

```powershell
(Get-FileHash OLEDSentinel.exe -Algorithm SHA256).Hash   # compare with OLEDSentinel.exe.sha256
```

The checksum detects a damaged file. It does not prove origin, because whoever could replace the EXE could replace the checksum too. For that, from 1.0.1 on, use the [GitHub CLI](https://cli.github.com):

```sh
gh attestation verify OLEDSentinel.exe --repo hussein-abdlghani/oled-sentinel \
  --signer-workflow hussein-abdlghani/oled-sentinel/.github/workflows/release.yml
gh release verify-asset v1.0.1 OLEDSentinel.exe --repo hussein-abdlghani/oled-sentinel
```

The first command proves that this repository's release workflow built the file; the second, that it is the file published in that release. Neither says the code is free of mistakes, and neither is a Windows publisher signature, so SmartScreen may still warn.

## If something fails

- **Before a release exists** (build or tests failed): fix `main`, raise the version, and use a new tag.
- **A leftover draft** from an interrupted upload: delete the draft, then re-run the failed job.
- **After publication:** releases are immutable from 1.0.1 on, and a deleted release's tag name cannot be used again. Publish a new patch version and mention the problem in the older release's notes.

## Updating dependencies

- **SDK:** pinned exactly in `global.json`, because it decides which .NET runtime is bundled. After changing it run `dotnet restore OLEDSentinel.slnx --force-evaluate` and commit the changed `packages.lock.json` files. The runtime is bundled, so .NET security fixes reach users only through a new release.
- **Packages:** CI restores in locked mode and fails if a package differs from `packages.lock.json`. The bundled .NET runtime itself is chosen by the pinned SDK and is not listed there.
- **Actions:** pin the full commit SHA and keep the version comment.
