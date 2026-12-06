<#
.SYNOPSIS
Runs the batch checks in parallel: PlayMode runs in shards, each in its own mirrored copy of the project (a runner),
while EditMode and the screenshots run here, one after the other.

.DESCRIPTION
Unity opens a project in one process only, so the checks cannot run side by side in one folder. This script mirrors
Assets, Packages and ProjectSettings into one runner folder per PlayMode shard (siblings named <project>-runner,
<project>-runner2 and <project>-runner3) and starts PlayMode in each. The first run in a runner also copies Library
(about 8 GB), so the runner does not import every asset again. The runners are only copies: the script never writes
from a runner back into the project.

Each shard runs its own fixtures, so the full PlayMode check takes as long as the slowest shard:
  3 shards: FireLevelPlayTests | every other fixture | TyphoonLevelPlayTests
  2 shards: FireLevelPlayTests and TyphoonLevelPlayTests | every other fixture
  1 shard:  every fixture
The "every other fixture" shard leaves out the fixtures of the other shards, so new fixtures run there.

The summary adds up the shard totals. The run fails when a test ran more than once, or when a test of the last full
check did not run although it is still in the PlayMode tests. A full check that passes writes playmode-total.txt and
becomes the reference for the next one. Each Unity uses about 1.2 to 2.5 GB of RAM.

Close the Unity Editor first. The batch runs change Boot.unity, MainMenu.unity and ProjectSettings.asset here, so
the script puts those files back when it ends. Logs and results go to Logs/checks/<time> (ignored by git), with one
playmode-<shard>.xml and playmode-<shard>.log for each shard.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File tools/run-checks.ps1 -Build
The full checks: build, then PlayMode in 3 runners while EditMode and every screenshot run here.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File tools/run-checks.ps1 -TestFilter TyphoonLevelPlayTests -PlaySpeed 4 -ShotsOnly typhoon-n2,typhoon-n4
A quick check while fixing. A -TestFilter run uses one runner only.
#>
param(
    # Run ProjectBuilder.BuildAllBatch first (needed when ProjectBuilder*.cs or the art changed).
    [switch]$Build,
    # Passed to PlayMode as -testFilter. The run then uses one runner only.
    [string]$TestFilter = "",
    # Number of PlayMode runners for the full check (1 to 3). More runners finish sooner and use more RAM.
    [ValidateRange(1, 3)]
    [int]$Shards = 3,
    # Passed to PlayMode as -playSpeed (1 to 10). The full check before a change is done uses 1.
    [int]$PlaySpeed = 1,
    # Passed to the screenshot batch as -shotsOnly (comma-separated name prefixes). Empty writes every shot.
    [string]$ShotsOnly = "",
    [switch]$SkipEditMode,
    [switch]$SkipShots,
    [string]$Unity = "C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe"
)

$ErrorActionPreference = "Stop"
$started = Get-Date
$project = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$out = Join-Path $project ("Logs\checks\" + (Get-Date -Format "yyyyMMdd-HHmmss"))
New-Item -ItemType Directory -Force $out | Out-Null

# One -testFilter per shard. Unity splits a filter at ";" and matches each part as a regex on the full test name.
# A part that starts with "!" leaves its matches out, so the "every other fixture" shard is the rest of the tests.
$fireFilter = '\.FireLevelPlayTests\b'
$typhoonFilter = '\.TyphoonLevelPlayTests\b'
if ($TestFilter) { $filters = @($TestFilter) }
elseif ($Shards -eq 3) { $filters = @($fireFilter, "!$fireFilter;!$typhoonFilter", $typhoonFilter) }
elseif ($Shards -eq 2) { $filters = @("$fireFilter;$typhoonFilter", "!$fireFilter;!$typhoonFilter") }
else { $filters = @("") }

function Get-RunnerPath([int]$shard)
{
    $suffix = if ($shard -eq 1) { "-runner" } else { "-runner$shard" }
    return Join-Path (Split-Path $project -Parent) ((Split-Path $project -Leaf) + $suffix)
}

function Invoke-Unity([string]$label, [string]$path, [string[]]$arguments, [switch]$NoWait)
{
    $all = @("-batchmode", "-projectPath", $path) + $arguments + @("-logFile", (Join-Path $out "$label.log"))
    $quoted = $all | ForEach-Object { if ($_ -match '\s') { '"' + $_ + '"' } else { $_ } }
    $process = Start-Process -FilePath $Unity -ArgumentList $quoted -PassThru -WindowStyle Hidden
    # Reading the handle now keeps ExitCode readable after the process ends.
    $null = $process.Handle
    $process | Add-Member -NotePropertyName Label -NotePropertyValue $label
    $process | Add-Member -NotePropertyName Started -NotePropertyValue (Get-Date)
    if (-not $NoWait) { $process.WaitForExit() }
    return $process
}

# The test-run element of a result file, or $null when the run wrote none.
function Read-TestRun([string]$xml)
{
    if (-not (Test-Path $xml)) { return $null }
    return ([xml](Get-Content $xml -Raw)).'test-run'
}

# The test-run elements of every PlayMode shard in a check folder.
function Read-PlayModeRuns([string]$folder)
{
    Get-ChildItem $folder -Filter "playmode-*.xml" | Sort-Object Name | ForEach-Object { Read-TestRun $_.FullName }
}

# The full name of every PlayMode test that ran in a check folder.
function Get-TestNames([string]$folder)
{
    Read-PlayModeRuns $folder | ForEach-Object { $_.SelectNodes(".//test-case") } | ForEach-Object { $_.fullname }
}

function Write-Result($process)
{
    $seconds = [int]($process.ExitTime - $process.Started).TotalSeconds
    $line = "{0,-10} exit {1}  {2} s" -f $process.Label, $process.ExitCode, $seconds
    $run = Read-TestRun (Join-Path $out ($process.Label + ".xml"))
    if ($run) { $line += "  total $($run.total)  passed $($run.passed)  failed $($run.failed)" }
    Write-Output $line
}

function Sync-Runner([string]$runner)
{
    $first = -not (Test-Path (Join-Path $runner "Library"))
    $folders = @("Assets", "Packages", "ProjectSettings")
    if ($first) { $folders += "Library" }
    foreach ($folder in $folders)
    {
        # Mirror from the project into the runner only. Robocopy exit codes below 8 mean success.
        # The Android build cache is not needed for PlayMode, so the first Library copy leaves it out.
        $skip = @("/XD", (Join-Path $project "Library\Bee\Android"))
        robocopy (Join-Path $project $folder) (Join-Path $runner $folder) /MIR /NFL /NDL /NJH /NJS /NP /R:1 /W:1 @skip | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "robocopy $folder failed with exit $LASTEXITCODE" }
    }
    if ($first) { Write-Output "Runner made at $runner (Library copied once)." }
}

# The newest earlier full check that passed (it holds playmode-total.txt), or $null when there is none.
function Find-LastFullCheck
{
    Get-ChildItem (Split-Path $out -Parent) -Directory |
        Where-Object { $_.FullName -ne $out -and (Test-Path (Join-Path $_.FullName "playmode-total.txt")) } |
        Sort-Object Name -Descending | Select-Object -First 1
}

# True when the test's method is still declared in the PlayMode tests.
function Test-InPlayModeCode([string]$fullName)
{
    # A full name is Namespace.Fixture.Method, with "(arguments)" after it for a test case.
    $method = ($fullName -replace '\(.*$', '').Split('.')[-1]
    $files = Get-ChildItem (Join-Path $project "Assets\Tests\PlayMode") -Filter *.cs -Recurse
    return @($files | Select-String -Pattern ("\b" + [regex]::Escape($method) + "\s*\(") -List).Count -gt 0
}

# One line for each test that ran more than once, and for each test of the last full check that did not run
# although it is still in the PlayMode tests. Nothing when every test ran exactly once.
function Find-CoverageProblems([string[]]$names, [string[]]$lastNames)
{
    $names | Group-Object -CaseSensitive | Where-Object { $_.Count -gt 1 } | ForEach-Object { "Ran more than once: $($_.Name)" }
    if ($null -eq $lastNames) { return }
    $ran = [System.Collections.Generic.HashSet[string]]::new([string[]]@($names), [System.StringComparer]::Ordinal)
    foreach ($name in $lastNames)
    {
        if (-not $ran.Contains($name) -and (Test-InPlayModeCode $name)) { "Did not run, but is still in the code: $name" }
    }
}

$keep = @("Assets\Scenes\Boot.unity", "Assets\Scenes\MainMenu.unity", "ProjectSettings\ProjectSettings.asset")
$backup = Join-Path $out "backup"
New-Item -ItemType Directory -Force $backup | Out-Null
$results = @()
$shardRuns = @()
try
{
    if ($Build)
    {
        $results += Invoke-Unity "build" $project @("-quit", "-executeMethod", "DisasterSafety.EditorTools.ProjectBuilder.BuildAllBatch")
        if ($results[-1].ExitCode -ne 0) { throw "The build failed; see $out\build.log" }
    }
    # Copy the files the runs change only now, so a build's new scenes are what goes back.
    foreach ($file in $keep) { Copy-Item (Join-Path $project $file) (Join-Path $backup (Split-Path $file -Leaf)) }

    # Mirror every runner before any run here starts, so no copy reads a Library that Unity is writing.
    for ($shard = 1; $shard -le $filters.Count; $shard++) { Sync-Runner (Get-RunnerPath $shard) }
    for ($shard = 1; $shard -le $filters.Count; $shard++)
    {
        $label = "playmode-$shard"
        $play = @("-runTests", "-testPlatform", "PlayMode", "-testResults", (Join-Path $out "$label.xml"), "-playSpeed", "$PlaySpeed")
        if ($filters[$shard - 1]) { $play += @("-testFilter", $filters[$shard - 1]) }
        $shardRuns += Invoke-Unity $label (Get-RunnerPath $shard) $play -NoWait
    }

    if (-not $SkipEditMode)
    {
        $results += Invoke-Unity "editmode" $project @("-runTests", "-testPlatform", "EditMode", "-testResults", (Join-Path $out "editmode.xml"))
    }
    if (-not $SkipShots)
    {
        $shots = @("-executeMethod", "DisasterSafety.EditorTools.MenuScreenshots.CaptureBatch", "-shotsDir", (Join-Path $project "Screenshots"))
        if ($ShotsOnly) { $shots += @("-shotsOnly", $ShotsOnly) }
        $results += Invoke-Unity "shots" $project $shots
    }
    foreach ($process in $shardRuns) { $process.WaitForExit() }
    $results += $shardRuns
}
finally
{
    foreach ($file in $keep)
    {
        $saved = Join-Path $backup (Split-Path $file -Leaf)
        if (Test-Path $saved) { Copy-Item $saved (Join-Path $project $file) -Force }
    }
    # When the script stops early, stop the shards too, so no Unity keeps a runner open for the next run.
    foreach ($process in $shardRuns)
    {
        # A shard can end between the check and Kill; that is the outcome Kill wants anyway.
        try { if (-not $process.HasExited) { $process.Kill() } } catch [System.InvalidOperationException] { }
    }
}

Write-Output "Results in $out"
$results | ForEach-Object { Write-Result $_ }

$runs = @(Read-PlayModeRuns $out)
$names = @(Get-TestNames $out)
$total = 0; $passed = 0; $failed = 0
foreach ($run in $runs) { $total += [int]$run.total; $passed += [int]$run.passed; $failed += [int]$run.failed }
Write-Output ("{0,-10} {1} shard(s)  total {2}  passed {3}  failed {4}" -f "playmode", $shardRuns.Count, $total, $passed, $failed)

# Only a full check is compared with the last full check.
$last = if ($TestFilter) { $null } else { Find-LastFullCheck }
$lastNames = if ($last) { @(Get-TestNames $last.FullName) } else { $null }
if ($last) { Write-Output "The full check in $($last.Name) ran $($lastNames.Count) tests; this one ran $($names.Count)." }
elseif (-not $TestFilter) { Write-Output "No earlier full PlayMode check to compare with." }
$problems = @(Find-CoverageProblems $names $lastNames)
$problems | ForEach-Object { Write-Output $_ }

$shardsPassed = -not ($shardRuns | Where-Object { $_.ExitCode -ne 0 })
if (-not $TestFilter -and $shardsPassed -and $problems.Count -eq 0)
{
    # This full check becomes the reference for the next one.
    Set-Content -Path (Join-Path $out "playmode-total.txt") -Value $names.Count
}
Write-Output ("All checks took {0} s." -f [int]((Get-Date) - $started).TotalSeconds)
if ($problems.Count -gt 0 -or ($results | Where-Object { $_.ExitCode -ne 0 })) { exit 1 }
