#Requires -Version 7
<#
.SYNOPSIS
    Verifies a published OLEDSentinel.exe: contents, architecture, metadata and its built-in self-test.
#>
param(
    [Parameter(Mandatory)] [string] $Directory,
    [Parameter(Mandatory)] [string] $Version
)

$ErrorActionPreference = 'Stop'
$exe = Join-Path $Directory 'OLEDSentinel.exe'

function Assert([bool] $Condition, [string] $Message) {
    if (-not $Condition) { throw "Smoke test failed: $Message" }
    Write-Host "  ok  $Message"
}

$files = @(Get-ChildItem $Directory -Recurse -File)
Assert ($files.Count -eq 1 -and $files[0].Name -eq 'OLEDSentinel.exe') 'the package is exactly one file'

$bytes = [IO.File]::ReadAllBytes($exe)
$pe = [BitConverter]::ToInt32($bytes, 0x3C)
Assert ([BitConverter]::ToUInt16($bytes, $pe + 4) -eq 0x8664) 'architecture is x64'
Assert ([BitConverter]::ToUInt16($bytes, $pe + 24 + 68) -eq 2) 'subsystem is Windows GUI, so no console opens'
$text = [Text.Encoding]::Latin1.GetString($bytes)
Assert ($text.Contains('level="asInvoker"')) 'manifest requests standard user rights'
Assert ($text.Contains('PerMonitorV2')) 'manifest declares per-monitor DPI awareness'

$info = (Get-Item $exe).VersionInfo
Assert ($info.ProductName -eq 'OLED Sentinel') 'product name'
Assert ($info.FileDescription -eq 'OLED Display Protection Utility') 'file description'
Assert ($info.FileVersion -eq "$Version.0") "file version $Version"
Assert ($info.ProductVersion.Split('+')[0] -eq $Version) "product version $Version"

# Run a copy outside the repository without any .NET installation visible to it.
$sandbox = Join-Path ([IO.Path]::GetTempPath()) "oled-sentinel-smoke-$([guid]::NewGuid().ToString('N'))"
New-Item $sandbox -ItemType Directory | Out-Null
try {
    Copy-Item $exe $sandbox
    $report = Join-Path $sandbox 'report.txt'
    $start = [Diagnostics.ProcessStartInfo]::new((Join-Path $sandbox 'OLEDSentinel.exe'))
    foreach ($argument in '--self-test', '--report', $report) { $start.ArgumentList.Add($argument) }
    foreach ($name in @($start.Environment.Keys | Where-Object { $_ -like 'DOTNET*' })) { $start.Environment.Remove($name) | Out-Null }
    $process = [Diagnostics.Process]::Start($start)
    if (-not $process.WaitForExit(120000)) {
        $process.Kill()
        throw 'Smoke test failed: the self-test did not finish within two minutes.'
    }
    if (Test-Path $report) { Get-Content $report | ForEach-Object { Write-Host "      $_" } }
    Assert ($process.ExitCode -eq 0) 'self-test exit code is 0'
    Assert ((Get-Content $report)[-1] -eq 'RESULT PASS') 'self-test reports success'
}
finally {
    Remove-Item $sandbox -Recurse -Force -ErrorAction SilentlyContinue
}
