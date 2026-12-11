<#
.SYNOPSIS
    Builds the mod, launches Slay the Spire 2 with the in-game test runner armed,
    waits for it to finish, and prints the results. The mod is compiled once against beta and
    the same build outputs are run on BOTH game branches (beta, then public) by default.
    Exit code 0 = all passed on every branch run.

.EXAMPLE
    ./build/test.ps1                     # run every [CardTest] on beta and public
    ./build/test.ps1 -Filter Hermit      # only tests whose "Type.Method" contains "Hermit"
    ./build/test.ps1 -NoBuild -Filter CheatDeadOn
    ./build/test.ps1 -Branch beta        # only one branch

.NOTES
    Requires Steam running (the game exe is launched directly; steam_appid.txt is
    shipped with the game). Game folders come from local.props (Sts2BetaPath / Sts2PublicPath).
#>
param(
    [string]$Filter = "",
    [switch]$NoBuild,
    [ValidateSet("both", "beta", "public")][string]$Branch = "both",
    [int]$TimeoutMinutes = 5
)
$ErrorActionPreference = "Stop"
$ProjectRoot = Join-Path (Split-Path $PSScriptRoot -Parent) "mod"   # the Godot project (project.godot, csprojs, local.props) lives in mod/
Set-Location $ProjectRoot

# The game exe is launched directly but still needs the Steam client for its API; without it the game
# fails to start and no result file is written, so bail out before spending time on builds.
if (-not (Get-Process -Name steam -ErrorAction SilentlyContinue)) {
    Write-Host "Steam is not running - start Steam and re-run the tests." -ForegroundColor Red
    exit 1
}

. (Join-Path $PSScriptRoot "common.ps1")
$props = Get-LocalProps

# Every project that ships in the test setup, in build order.
$projects = "Downfall", "SlimeBoss", "Automaton", "Hermit", "Awakened", "Champ", "Guardian", "Snecko", "Hexaghost"

# The branch the mod is compiled against. Other branches get a copy of these build outputs.
$BuildBranch = "beta"

if (-not $NoBuild) {
    foreach ($proj in $projects) {
        Write-Host "=== Building $proj (against $BuildBranch) ===" -ForegroundColor Cyan
        # --no-incremental: the projects share obj dirs (incl. the Publicizer cache), so never reuse a build
        # made against a different sts2.dll.
        dotnet build "$proj.csproj" --nologo -v q -c ExportDebug --no-incremental "-p:Sts2Branch=$BuildBranch" | Out-Host
        if ($LASTEXITCODE -ne 0) { throw "$proj build failed" }
    }
}

# Runs the tests on one branch's game install and prints results.
# Returns $true when every test passed (all other output goes to the host, so the return value stays a single bool).
function Invoke-BranchTests([string]$BranchName) {
    $gameDir = Get-Sts2Path $props $BranchName
    $exe = Get-Sts2ExePath $gameDir
    if (-not (Test-Path $exe)) { throw "Game executable not found: $exe" }

    if ($BranchName -ne $BuildBranch) {
        # The mod is compiled once, against $BuildBranch, and must run unchanged on every branch.
        $src = Get-Sts2ModsDir (Get-Sts2Path $props $BuildBranch)
        Write-Host "=== [$BranchName] Syncing $BuildBranch-compiled mods from $src ===" -ForegroundColor Cyan
        Sync-Directory $src (Get-Sts2ModsDir $gameDir)
    }

    $outFile = Join-Path (Get-TempDir) "downfall_tests_$BranchName.json"
    Remove-Item $outFile -ErrorAction SilentlyContinue

    $env:DOWNFALL_RUN_TESTS   = "1"
    $env:DOWNFALL_TEST_FILTER = $Filter
    try {
        Write-Host "=== [$BranchName] Launching game headlessly (filter: '$Filter') ===" -ForegroundColor Cyan
        $proc = Start-Process -FilePath $exe -ArgumentList "--headless", "--audio-driver", "Dummy" -WorkingDirectory (Split-Path $exe) -PassThru
        if (-not $proc.WaitForExit($TimeoutMinutes * 60 * 1000)) {
            $proc.Kill()
            throw "Timed out after $TimeoutMinutes minutes; killed the game ($BranchName)."
        }
    }
    finally {
        Remove-Item Env:DOWNFALL_RUN_TESTS, Env:DOWNFALL_TEST_FILTER -ErrorAction SilentlyContinue
    }

    # The game reports the result as one marker line in its log (mods don't write files of their own).
    $log = Get-Sts2LogPath
    $marker = "DOWNFALL_TEST_RESULT:"
    $line = if (Test-Path $log) { Select-String -Path $log -SimpleMatch $marker | Select-Object -Last 1 }
    if ($line) { Set-Content -Path $outFile -Value $line.Line.Substring($line.Line.IndexOf($marker) + $marker.Length) -Encoding utf8 }

    if (-not (Test-Path $outFile)) {
        throw "No result file was written for $BranchName (game exit code $($proc.ExitCode)). Check $log"
    }

    $result = Get-Content $outFile -Raw | ConvertFrom-Json
    Write-Host ""
    Write-Host ("[{0}] Seed {1}  |  {2:n1}s  |  {3} passed, {4} failed" -f `
        $BranchName, $result.Seed, ([TimeSpan]$result.Duration).TotalSeconds, $result.Passed.Count, $result.Failed.Count) `
        -ForegroundColor $(if ($result.Failed.Count -eq 0) { "Green" } else { "Red" })
    foreach ($p in $result.Passed) { Write-Host "  PASS  $p" -ForegroundColor DarkGreen }
    foreach ($f in $result.Failed) {
        Write-Host "  FAIL  $($f.Name)" -ForegroundColor Red
        Write-Host "        $($f.Message)"
    }
    Write-Host ""
    Write-Host "Full JSON: $outFile"
    return ($result.Failed.Count -eq 0)
}

$branches = if ($Branch -eq "both") { @("beta", "public") } else { @($Branch) }
$summary = [ordered]@{}
foreach ($b in $branches) {
    try { $summary[$b] = if (Invoke-BranchTests $b) { "PASSED" } else { "FAILED" } }
    catch {
        Write-Host "[$b] ERROR: $($_.Exception.Message)" -ForegroundColor Red
        $summary[$b] = "ERROR"
    }
}

Write-Host ""
Write-Host "=== Summary ===" -ForegroundColor Cyan
foreach ($b in $summary.Keys) {
    Write-Host ("  {0,-7} {1}" -f $b, $summary[$b]) -ForegroundColor $(if ($summary[$b] -eq "PASSED") { "Green" } else { "Red" })
}
exit $(if (@($summary.Values | Where-Object { $_ -ne "PASSED" }).Count -eq 0) { 0 } else { 1 })
