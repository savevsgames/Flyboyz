<#
.SYNOPSIS
Runs Flyboyz editor tests or the Windows build with the pinned Unity version.

.EXAMPLE
powershell -File Unity/BuildTools/unity.ps1 EditMode
powershell -File Unity/BuildTools/unity.ps1 PlayMode
powershell -File Unity/BuildTools/unity.ps1 Build

Close the Flyboyz project in the editor first. Unity locks an open project.
Set UNITY_EDITOR to the full path of Unity.exe if it is not in the Hub's default folder.
#>
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [ValidateSet('EditMode', 'PlayMode', 'Build')]
    [string]$Task
)
$ErrorActionPreference = 'Stop'

$project = Split-Path -Parent $PSScriptRoot
$versionFile = Join-Path $project 'ProjectSettings/ProjectVersion.txt'
$match = Select-String -Path $versionFile -Pattern '^m_EditorVersion:\s*(\S+)' | Select-Object -First 1
if (-not $match) { throw "No editor version in $versionFile" }
$version = $match.Matches[0].Groups[1].Value

$editor = $env:UNITY_EDITOR
if (-not $editor) { $editor = "$env:ProgramFiles\Unity\Hub\Editor\$version\Editor\Unity.exe" }
if (-not (Test-Path $editor)) { throw "Unity $version not found at $editor. Set UNITY_EDITOR." }

$artifacts = Join-Path $project 'Artifacts'
New-Item -ItemType Directory -Force $artifacts | Out-Null
$log = Join-Path $artifacts "$Task.log"
$results = Join-Path $artifacts "$Task-results.xml"
if (Test-Path $results) { Remove-Item $results }

$unityArgs = @('-batchmode', '-projectPath', "`"$project`"", '-logFile', "`"$log`"")
if ($Task -eq 'Build') {
    $unityArgs += @('-quit', '-buildTarget', 'Win64', '-executeMethod', 'Flyboyz.Editor.Build.WindowsBuild.Build')
}
else {
    # Unity does not support -quit while tests are running.
    $unityArgs += @('-runTests', '-testPlatform', $Task, '-testResults', "`"$results`"")
}

Write-Host "Unity $version, $Task"
$process = Start-Process -FilePath $editor -ArgumentList $unityArgs -Wait -PassThru
$code = $process.ExitCode

if ($Task -ne 'Build') {
    if (-not (Test-Path $results)) { Write-Host "No test results. See $log"; exit 1 }
    $run = ([xml](Get-Content -Raw $results)).'test-run'
    Write-Host "Total $($run.total), passed $($run.passed), failed $($run.failed), skipped $($run.skipped)"
    # An empty run must not count as a pass.
    if ([int]$run.total -eq 0) { Write-Host 'No tests ran.'; exit 1 }
}
Write-Host "Exit code $code. Log: $log"
exit $code
