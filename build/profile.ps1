<#
.SYNOPSIS
    Sampling-profiles the windowed game while it plays every card of one character in a real combat room
    (DownfallCode/Tests/ProfileRun.cs is only the workload; dotnet-trace does all the measuring).
    Output: %TEMP%\downfall_profile\<char>.nettrace and <char>.speedscope.json. Needs `dotnet tool install -g dotnet-trace`.
.EXAMPLE
    ./build/profile.ps1 -Character Hermit -DurationSeconds 150
#>
param(
    [Parameter(Mandatory)][string]$Character,
    [string]$Filter = "",
    [int]$DurationSeconds = 150,
    [ValidateSet("beta", "public")][string]$Branch = "beta"
)
$ErrorActionPreference = "Stop"
Set-Location (Join-Path (Split-Path $PSScriptRoot -Parent) "mod")
. (Join-Path $PSScriptRoot "common.ps1")
$exe = Get-Sts2ExePath (Get-Sts2Path (Get-LocalProps) $Branch)
$out = Join-Path (Get-TempDir) "downfall_profile"
New-Item -ItemType Directory -Force $out | Out-Null
$trace = Join-Path $out "$Character.nettrace"
Remove-Item "$out\$Character.*" -ErrorAction SilentlyContinue

$env:DOWNFALL_PROFILE = "1"; $env:DOWNFALL_PROFILE_CHAR = $Character; $env:DOWNFALL_PROFILE_FILTER = $Filter
# The process must still be alive when the collection ends, or the trace has no method names: hold it for the whole window.
$env:DOWNFALL_PROFILE_HOLD_SECONDS = "$DurationSeconds"
try {
    $ts = [TimeSpan]::FromSeconds($DurationSeconds).ToString("hh\:mm\:ss")
    dotnet-trace collect --output $trace --duration $ts --profile "dotnet-sampled-thread-time,gc-collect" --format nettrace -- $exe --windowed --resolution 1280x720 --audio-driver Dummy
}
finally { Remove-Item Env:DOWNFALL_PROFILE, Env:DOWNFALL_PROFILE_CHAR, Env:DOWNFALL_PROFILE_FILTER, Env:DOWNFALL_PROFILE_HOLD_SECONDS -ErrorAction SilentlyContinue }
Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue | Where-Object { $_.StartTime -gt (Get-Date).AddSeconds(-$DurationSeconds - 120) } | Stop-Process -Force
dotnet-trace convert $trace --format Speedscope -o (Join-Path $out "$Character.speedscope.json")
