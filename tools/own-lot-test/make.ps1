param([Parameter(Mandatory)][string]$Out, [Parameter(Mandatory)][string]$Work, [int]$Minutes = 45, [switch]$CopyOnly, [string]$PidFile = "", [switch]$Drawn)
$ErrorActionPreference = "Stop"
$here = $PSScriptRoot
$game = (Resolve-Path "$here\..\..").Path
foreach ($folder in $Out, $Work) {
    if ((Test-Path $folder) -and (Get-ChildItem $folder -Force | Select-Object -First 1)) { throw "Not empty: $folder" }
    New-Item -ItemType Directory -Force $folder | Out-Null
}
function Copy-Asset([string]$path) {
    foreach ($file in $path, "$path.meta") {
        if (-not (Test-Path "$game\$file")) { if ($file -like "*.meta") { continue } throw "Missing $file" }
        $to = "$Work\$file"
        New-Item -ItemType Directory -Force (Split-Path $to) | Out-Null
        Copy-Item "$game\$file" $to
    }
}
$scene = if ($Drawn) { "Assets/Tests/Scenes/OwnLotDrawn.unity" } else { "Assets/Tests/Scenes/OwnLotGrey.unity" }
$title = if ($Drawn) { "Own Lot Test 2" } else { "Own Lot Test" }
$files = @($scene, "Assets/_Project/Code/Core/HiddenHarbours.Core.asmdef", "Assets/_Project/Code/Core/Services/IAudioMix.cs",
    "Assets/_Project/Code/Economy/HiddenHarbours.Economy.asmdef",
    "Assets/_Project/Code/Core/Iso/IsoGround.cs", "Assets/Tests/Support/LotRoutine.cs", "Assets/Tests/Support/LotRoutine.Drawn.cs",
    "Assets/_Project/Art/Sprites/Camper/Iso/camper_clipper_enter.png")
$files += "ActivityDef", "BodyMath", "BodySettings", "FitnessMath", "PlayerBodyDto", "StrengthMath", "StrengthSettings" |
    ForEach-Object { "Assets/_Project/Code/Core/Body/$_.cs" }
$files += "NeedKind", "NeedsMath", "NeedsSettings", "PlayerNeedsDto" | ForEach-Object { "Assets/_Project/Code/Core/Needs/$_.cs" }
$files += "TraitDef", "TraitMath", "TraitModifier" | ForEach-Object { "Assets/_Project/Code/Core/Traits/$_.cs" }
$files += Get-ChildItem "$game\Assets\_Project\Code\Economy\Factory", "$game\Assets\_Project\Code\Economy\OwnLot", "$game\Assets\_Project\Data\Factory", "$game\Assets\_Project\Data\OwnLot" -Recurse -File |
    Where-Object Extension -ne ".meta" | ForEach-Object { $_.FullName.Substring($game.Length + 1) }
$files += Get-ChildItem "$game\Assets\_Project\Code\Core\Placing" -Filter *.cs | ForEach-Object { "Assets/_Project/Code/Core/Placing/$($_.Name)" }
$files | Sort-Object -Unique | ForEach-Object { Copy-Asset $_ }

# The lot's data names its pictures by id; find the files that carry those ids.
if ($Drawn) {
    $named = @{}
    foreach ($asset in Get-ChildItem "$game\Assets\_Project\Data\OwnLot" -Filter *.asset) {
        [regex]::Matches([IO.File]::ReadAllText($asset.FullName), "guid: ([0-9a-f]{32})") | ForEach-Object { $named[$_.Groups[1].Value] = $true }
    }
    $pictures = 0
    foreach ($meta in [IO.Directory]::EnumerateFiles("$game\Assets\_Project\Art", "*.png.meta", "AllDirectories")) {
        $id = [regex]::Match([IO.File]::ReadAllText($meta), "guid: ([0-9a-f]{32})").Groups[1].Value
        if (-not $named[$id]) { continue }
        $picture = $meta.Substring($game.Length + 1) -replace "\.meta$", ""
        if ([IO.File]::ReadAllBytes("$game\$picture")[1] -ne 80) { throw "Not a real picture: $picture" }
        Copy-Asset $picture
        $pictures++
    }
    "$pictures pictures"
}

# The scene names its sounds by id; find the files that carry those ids.
$wanted = @([regex]::Matches([IO.File]::ReadAllText("$game\$scene"), "fileID: 8300000, guid: ([0-9a-f]{32})") |
    ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique)
$found = 0
foreach ($meta in [IO.Directory]::EnumerateFiles("$game\Assets\_Project\Audio", "*.meta", "AllDirectories")) {
    $id = [regex]::Match([IO.File]::ReadAllText($meta), "guid: ([0-9a-f]{32})").Groups[1].Value
    if ($wanted -notcontains $id) { continue }
    $sound = $meta.Substring($game.Length + 1) -replace "\.meta$", ""
    if ((Get-Item "$game\$sound").Length -lt 1000) { throw "Not a real sound file: $sound" }
    Copy-Asset $sound
    $found++
}
if ($found -ne $wanted.Count) { throw "Found $found of $($wanted.Count) sounds." }

New-Item -ItemType Directory -Force "$Work\Assets\Program", "$Work\Assets\Editor", "$Work\Packages", "$Work\ProjectSettings" | Out-Null
Copy-Item "$here\Program\SelfPlay.cs" "$Work\Assets\Program\"
Copy-Item "$here\Program\OnlyWhatTheLotAsks.cs" "$Work\Assets\_Project\Code\Core\"
Copy-Item "$here\Editor\BuildProgram.cs" "$Work\Assets\Editor\"
Copy-Item "$game\ProjectSettings\ProjectVersion.txt" "$Work\ProjectSettings\"
$settings = [IO.File]::ReadAllText("$game\ProjectSettings\ProjectSettings.asset")
$settings = $settings -replace "(?m)^  companyName: .*$", "  companyName: One More Minute Games" `
    -replace "(?m)^  productName: .*$", "  productName: $title" `
    -replace "(?m)^  cloudProjectId: .*$", "  cloudProjectId: " -replace "(?m)^  organizationId: .*$", "  organizationId: "
[IO.File]::WriteAllText("$Work\ProjectSettings\ProjectSettings.asset", $settings)
$input_ = [regex]::Match([IO.File]::ReadAllText("$game\Packages\manifest.json"), '"com.unity.inputsystem": "[^"]+"').Value
$modules = "audio", "imgui", "jsonserialize", "physics", "physics2d", "screencapture", "ui", "uielements", "imageconversion" |
    ForEach-Object { "`"com.unity.modules.$_`": `"1.0.0`"" }
[IO.File]::WriteAllText("$Work\Packages\manifest.json", "{ `"dependencies`": { " + ((@($input_) + $modules) -join ", ") + " } }")
"copied, $found sounds"
if ($CopyOnly) { return }

$version = [regex]::Match([IO.File]::ReadAllText("$game\ProjectSettings\ProjectVersion.txt"), "m_EditorVersion: (\S+)").Groups[1].Value
$editor = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe"
$run = Start-Process $editor -PassThru -ArgumentList ("-batchmode -quit -buildTarget StandaloneWindows64 -projectPath `"$Work`" " +
    "-executeMethod BuildProgram.Build -programOutput `"$Out`" -programScene $scene -logFile `"$Work\build.log`"")
$null = $run.Handle
if ($PidFile) { "own-lot job, editor PID $($run.Id) (box $Work), $(Get-Date)" | Out-File $PidFile -Encoding ascii }
if (-not $run.WaitForExit($Minutes * 60000)) { taskkill /PID $run.Id /T /F | Out-Null; throw "The build took too long." }
"editor $($run.Id) closed with $($run.ExitCode)"
if ($run.ExitCode -ne 0) { throw "See $Work\build.log" }
