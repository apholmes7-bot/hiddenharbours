# Builds "Dirt Loop Test.exe" into an empty folder. The program's own code is copied into the project for the build only.
param([Parameter(Mandatory)][string]$Out, [Parameter(Mandatory)][string]$Log, [int]$Minutes = 60, [string]$PidFile = "")
$ErrorActionPreference = "Stop"
$here = $PSScriptRoot
$game = (Resolve-Path "$here\..\..").Path
$guest = "$game\Assets\DirtLoopTestProgram"
# What the editor rewrites while it builds; put back as they were.
$kept = @{}
foreach ($file in "ProjectSettings\ProjectSettings.asset", "ProjectSettings\UnityConnectSettings.asset", "Assets\DefaultVolumeProfile.asset",
    "Assets\Settings\UniversalRP.asset", "Assets\UniversalRenderPipelineGlobalSettings.asset") { $kept["$game\$file"] = [IO.File]::ReadAllBytes("$game\$file") }
if (Test-Path $guest) { throw "Left over from another build: $guest" }
if ((Test-Path $Out) -and (Get-ChildItem $Out -Force | Select-Object -First 1)) { throw "Not empty: $Out" }
New-Item -ItemType Directory -Force $Out, "$guest\Program", "$guest\Editor" | Out-Null
try {
    Copy-Item "$here\Program\*" "$guest\Program\"
    Copy-Item "$here\Editor\*" "$guest\Editor\"
    $version = [regex]::Match([IO.File]::ReadAllText("$game\ProjectSettings\ProjectVersion.txt"), "m_EditorVersion: (\S+)").Groups[1].Value
    $run = Start-Process "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe" -PassThru -ArgumentList (
        "-batchmode -quit -buildTarget StandaloneWindows64 -projectPath `"$game`" -executeMethod BuildDirtLoopTest.Build " +
        "-programOutput `"$Out`" -logFile `"$Log`"")
    $null = $run.Handle
    if ($PidFile) { "dirt loop program, editor PID $($run.Id) (box $game), $(Get-Date)" | Out-File $PidFile -Encoding ascii }
    if (-not $run.WaitForExit($Minutes * 60000)) { taskkill /PID $run.Id /T /F | Out-Null; throw "The build took too long." }
    "editor $($run.Id) closed with $($run.ExitCode)"
    if ($run.ExitCode -ne 0) { throw "See $Log" }
    Copy-Item "$here\README.txt" $Out
    Get-ChildItem $Out -Directory -Filter "*_DoNotShip" | Remove-Item -Recurse -Force
}
finally {
    foreach ($file in $kept.Keys) { [IO.File]::WriteAllBytes($file, $kept[$file]) }
    Remove-Item -Recurse -Force $guest
    if (Test-Path "$guest.meta") { Remove-Item -Force "$guest.meta" }
}
