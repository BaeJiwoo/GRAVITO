# Run the same headless simulator as run.sh using the Mono bundled with Unity.
# PowerShell 5.1 or later; GRAVITO_UNITY_EDITOR can point to a custom Editor directory.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$versionFile = Join-Path $root 'ProjectSettings/ProjectVersion.txt'
$versionLine = Get-Content -LiteralPath $versionFile | Where-Object { $_ -match '^m_EditorVersion: (.+)$' } | Select-Object -First 1
if (-not $versionLine -or $versionLine -notmatch '^m_EditorVersion: (.+)$') {
    throw "Cannot determine Unity version from $versionFile"
}
$version = $Matches[1].Trim()
$editor = $env:GRAVITO_UNITY_EDITOR
if (-not $editor) {
    $editor = Join-Path ${env:ProgramFiles} "Unity/Hub/Editor/$version/Editor"
}
$monoRoot = Join-Path $editor 'Data/MonoBleedingEdge'
$mono = Join-Path $monoRoot 'bin/mono.exe'
$compiler = Join-Path $monoRoot 'lib/mono/4.5/mcs.exe'
if (-not (Test-Path -LiteralPath $mono -PathType Leaf) -or -not (Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw "Unity Mono for $version was not found under '$editor'. Install this Unity editor or set GRAVITO_UNITY_EDITOR to its Editor folder."
}

$outputDir = Join-Path $root 'Tools/simtest/out'
New-Item -ItemType Directory -Force -Path $outputDir | Out-Null
$output = Join-Path $outputDir 'simtest.exe'
$sources = @(
    Get-ChildItem -Path (Join-Path $root 'Tools/simtest/*.cs')
    Get-ChildItem -Path (Join-Path $root 'Assets/GRAVITO/Scripts/Sim/*.cs')
    Get-ChildItem -Path (Join-Path $root 'Assets/GRAVITO/Scripts/Data/*.cs')
    Get-Item -LiteralPath (Join-Path $root 'Assets/GRAVITO/Scripts/Core/CampaignSave.cs')
    Get-Item -LiteralPath (Join-Path $root 'Assets/GRAVITO/Scripts/Core/FlightReplay.cs')
) | ForEach-Object { $_.FullName }

& $mono $compiler '-nologo' '-optimize+' '-langversion:7.2' '-r:System.Runtime.Serialization' "-out:$output" $sources
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& $mono $output @args
exit $LASTEXITCODE
