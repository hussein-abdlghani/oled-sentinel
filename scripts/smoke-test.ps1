#Requires -Version 7
<#
.SYNOPSIS
    Verifies a published OLEDSentinel.exe: contents, architecture, metadata and its built-in self-test.
.PARAMETER Launch
    Also starts the app normally, as a first-time user would. This creates its data folder, so it is
    refused when one already exists. CI uses it on a fresh machine.
#>
param(
    [Parameter(Mandatory)] [string] $Directory,
    [Parameter(Mandatory)] [string] $Version,
    [switch] $Launch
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

    if ($Launch) {
        $data = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'OLEDSentinel'
        $shortcut = Join-Path ([Environment]::GetFolderPath('Startup')) 'OLED Sentinel.lnk'
        Assert (-not (Test-Path $data)) 'no earlier OLED Sentinel data on this machine'
        $copy = Join-Path $sandbox 'OLEDSentinel.exe'
        $app = Start-Process $copy -PassThru
        try {
            $deadline = (Get-Date).AddSeconds(45)
            do { Start-Sleep -Milliseconds 250; $app.Refresh() }
            until ($app.HasExited -or $app.MainWindowTitle -eq 'Welcome to OLED Sentinel' -or (Get-Date) -gt $deadline)
            Assert (-not $app.HasExited -and $app.MainWindowTitle -eq 'Welcome to OLED Sentinel') 'first launch opens the setup window'

            $second = Start-Process $copy -PassThru
            Assert ($second.WaitForExit(30000) -and $second.ExitCode -eq 0) 'a second launch hands over and exits'

            $app.CloseMainWindow() | Out-Null
            Start-Sleep -Seconds 3
            $app.Refresh()
            Assert (-not $app.HasExited) 'closing the window leaves the app in the notification area'
            Assert (-not (Test-Path $shortcut)) 'nothing is registered at sign-in before setup is saved'
            Assert (-not (Test-Path (Join-Path $data 'settings.json'))) 'no settings are stored before setup is saved'
            $log = Get-Content (Join-Path $data 'logs/oled-sentinel.log')
            $log | ForEach-Object { Write-Host "      $_" }
            Assert (-not ($log -match ' ERROR ')) 'the log contains no errors'
        }
        finally {
            if (-not $app.HasExited) { $app.Kill(); $app.WaitForExit() }
            if (Test-Path $data) { Remove-Item $data -Recurse -Force }
        }
    }
}
finally {
    Remove-Item $sandbox -Recurse -Force -ErrorAction SilentlyContinue
}
