<#
.SYNOPSIS
Runs the batch checks with PlayMode in parallel: PlayMode runs in a mirrored copy of the project (the runner) while
EditMode and the screenshots run here, one after the other.

.DESCRIPTION
Unity opens a project in one process only, so the checks cannot run side by side in one folder. This script mirrors
Assets, Packages and ProjectSettings into the runner folder (a sibling named <project>-runner) and starts PlayMode
there. The first run also copies Library, so the runner does not import every asset again. The runner is only a copy:
the script never writes from the runner back into the project.

Close the Unity Editor first. The batch runs change Boot.unity, MainMenu.unity and ProjectSettings.asset here, so
the script puts those files back when it ends. Logs and results go to Logs/checks/<time> (ignored by git).

.EXAMPLE
powershell -ExecutionPolicy Bypass -File tools/run-checks.ps1 -Build
The full checks: build, then PlayMode in the runner while EditMode and every screenshot run here.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File tools/run-checks.ps1 -TestFilter TyphoonLevelPlayTests -PlaySpeed 4 -ShotsOnly typhoon-n2,typhoon-n4
A quick check while fixing.
#>
param(
    # Run ProjectBuilder.BuildAllBatch first (needed when ProjectBuilder*.cs or the art changed).
    [switch]$Build,
    # Passed to PlayMode as -testFilter.
    [string]$TestFilter = "",
    # Passed to PlayMode as -playSpeed (1 to 10). The full check before a change is done uses 1.
    [int]$PlaySpeed = 1,
    # Passed to the screenshot batch as -shotsOnly (comma-separated name prefixes). Empty writes every shot.
    [string]$ShotsOnly = "",
    [switch]$SkipEditMode,
    [switch]$SkipShots,
    [string]$Unity = "C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe"
)

$ErrorActionPreference = "Stop"
$project = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$runner = Join-Path (Split-Path $project -Parent) ((Split-Path $project -Leaf) + "-runner")
$out = Join-Path $project ("Logs\checks\" + (Get-Date -Format "yyyyMMdd-HHmmss"))
New-Item -ItemType Directory -Force $out | Out-Null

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

function Write-Result($process)
{
    $seconds = [int]($process.ExitTime - $process.Started).TotalSeconds
    $line = "{0,-10} exit {1}  {2} s" -f $process.Label, $process.ExitCode, $seconds
    $xml = Join-Path $out ($process.Label + ".xml")
    if (Test-Path $xml)
    {
        $run = ([xml](Get-Content $xml -Raw)).'test-run'
        $line += "  total $($run.total)  passed $($run.passed)  failed $($run.failed)"
    }
    Write-Output $line
}

function Sync-Runner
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

$keep = @("Assets\Scenes\Boot.unity", "Assets\Scenes\MainMenu.unity", "ProjectSettings\ProjectSettings.asset")
$backup = Join-Path $out "backup"
New-Item -ItemType Directory -Force $backup | Out-Null
$results = @()
try
{
    if ($Build)
    {
        $results += Invoke-Unity "build" $project @("-quit", "-executeMethod", "DisasterSafety.EditorTools.ProjectBuilder.BuildAllBatch")
        if ($results[-1].ExitCode -ne 0) { throw "The build failed; see $out\build.log" }
    }
    # Copy the files the runs change only now, so a build's new scenes are what goes back.
    foreach ($file in $keep) { Copy-Item (Join-Path $project $file) (Join-Path $backup (Split-Path $file -Leaf)) }

    Sync-Runner
    $play = @("-runTests", "-testPlatform", "PlayMode", "-testResults", (Join-Path $out "playmode.xml"), "-playSpeed", "$PlaySpeed")
    if ($TestFilter) { $play += @("-testFilter", $TestFilter) }
    $playmode = Invoke-Unity "playmode" $runner $play -NoWait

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
    $playmode.WaitForExit()
    $results += $playmode
}
finally
{
    foreach ($file in $keep)
    {
        $saved = Join-Path $backup (Split-Path $file -Leaf)
        if (Test-Path $saved) { Copy-Item $saved (Join-Path $project $file) -Force }
    }
}

Write-Output "Results in $out"
$results | ForEach-Object { Write-Result $_ }
if ($results | Where-Object { $_.ExitCode -ne 0 }) { exit 1 }
