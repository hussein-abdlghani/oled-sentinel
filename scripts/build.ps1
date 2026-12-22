#Requires -Version 7
<#
.SYNOPSIS
    Restores, builds, tests and publishes OLED Sentinel on Windows. CI runs exactly this script.
.DESCRIPTION
    Produces dist\OLEDSentinel.exe and dist\OLEDSentinel.exe.sha256.
.PARAMETER ExpectedVersion
    Fails unless Directory.Build.props declares this version. Used by the release workflow.
.PARAMETER SkipTests
    Builds and publishes only.
.EXAMPLE
    pwsh scripts/build.ps1
#>
param(
    [string] $ExpectedVersion,
    [switch] $SkipTests
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Set-Location (Join-Path $PSScriptRoot '..')

if (-not $IsWindows) {
    throw 'This script needs Windows because WPF cannot run elsewhere. On macOS or Linux see docs/TESTING.md.'
}
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'The .NET 10 SDK was not found. Install it from https://dotnet.microsoft.com/download/dotnet/10.0'
}

function Step([string] $Name, [scriptblock] $Body) {
    Write-Host "`n==> $Name" -ForegroundColor Cyan
    $watch = [Diagnostics.Stopwatch]::StartNew()
    & $Body
    Write-Host ("    {0:F1} s" -f $watch.Elapsed.TotalSeconds) -ForegroundColor DarkGray
}

$version = ([xml](Get-Content Directory.Build.props)).Project.PropertyGroup.Version
if ($ExpectedVersion -and $ExpectedVersion -ne $version) {
    throw "Expected version $ExpectedVersion but Directory.Build.props declares $version."
}
Write-Host "OLED Sentinel $version with .NET SDK $(dotnet --version)"

$dist = Join-Path $PWD 'dist'
$results = Join-Path $PWD 'artifacts/test-results'
if (Test-Path $dist) { Remove-Item $dist -Recurse -Force }

Step 'Build (Release, warnings are errors)' { dotnet build OLEDSentinel.slnx -c Release --nologo }

if (-not $SkipTests) {
    New-Item $results -ItemType Directory -Force | Out-Null
    # One after the other: the Windows suite checks timing and must not compete with the simulations.
    Step 'Core tests' {
        & tests/OLEDSentinel.Core.Tests/bin/Release/net10.0/OLEDSentinel.Core.Tests.exe -noColor -trx "$results/core.trx"
    }
    Step 'Windows tests' {
        & tests/OLEDSentinel.Windows.Tests/bin/Release/net10.0-windows/win-x64/OLEDSentinel.Windows.Tests.exe -noColor -trx "$results/windows.trx"
    }
}

Step 'Publish single-file executable' {
    dotnet publish src/OLEDSentinel.App -c Release --nologo -o $dist -p:DebugType=none -p:DebugSymbols=false
}

Step 'Check package' { 
    # The launch check writes to the user profile, so it runs only on disposable CI machines.
    & "$PSScriptRoot/smoke-test.ps1" -Directory $dist -Version $version -Launch:($env:GITHUB_ACTIONS -eq 'true')
}

$exe = Join-Path $dist 'OLEDSentinel.exe'
$hash = (Get-FileHash $exe -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText("$exe.sha256", "$hash  OLEDSentinel.exe`n")
Write-Host "`n$exe`n$('{0:N1} MB' -f ((Get-Item $exe).Length / 1MB))  SHA-256 $hash" -ForegroundColor Green
