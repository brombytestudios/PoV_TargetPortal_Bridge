<#
.SYNOPSIS
Baut das Plugin "PoV TargetPortal Bridge" nach Tools\PoVTargetPortal\dist\Senfdeckel-PoVTargetPortal\ und prueft es auf
Wunsch offline.

.DESCRIPTION
- Kompiliert mit dem in Windows enthaltenen csc.exe (.NET Framework 4, C# 5), wie die anderen Senfdeckel-Plugins.
- Referenzen: BepInEx.dll und 0Harmony.dll aus dem BepInExPack in downloads\ (Version laut Tools\mods.json),
  assembly_valheim.dll und UnityEngine-Dateien aus server\valheim_server_Data\Managed (Valheim 1.0.32, wie server-pov7).
  Path of Valheiman und TargetPortal werden nicht referenziert, das Plugin spricht beide zur Laufzeit per Reflection an.
- -Test: baut test\BridgeTest.cs nach test\bin\PoVTargetPortalTest.exe und prueft Texte, Erz-Liste und die
  Bindungstabelle (Mono.Cecil) gegen PoV 6.0.16 (server\), PoV 7.0.2 (server-pov7\) und TargetPortal in beiden.
  Volle Ausgabe in test\bin\test-last.txt.
- Ergebnis: dist\Senfdeckel-PoVTargetPortal\PoVTargetPortal.dll und dist\Senfdeckel-PoVTargetPortal.sha256.txt.
  Gehoert beim Spieler nach BepInEx\plugins\Senfdeckel-PoVTargetPortal\ (Client-Plugin; auf dem Server nicht noetig).

.EXAMPLE
.\Tools\PoVTargetPortal\Build-PoVTargetPortal.ps1 -Test
#>
[CmdletBinding()]
param([switch]$Test)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$root = Split-Path -Parent (Split-Path -Parent $here)
$src = Join-Path $here 'src'
$out = Join-Path $here 'dist\Senfdeckel-PoVTargetPortal'

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'csc.exe (.NET Framework 4) nicht gefunden.' }

$mods = Get-Content (Join-Path $root 'Tools\mods.json') -Raw | ConvertFrom-Json
$bep = $mods.packages | Where-Object { $_.kind -eq 'bepinex' } | Select-Object -First 1
$core = Join-Path $root ("downloads\{0}-{1}-{2}\extracted\BepInExPack_Valheim\BepInEx\core" -f $bep.namespace, $bep.name, $bep.version)
foreach ($n in 'BepInEx.dll', '0Harmony.dll', 'Mono.Cecil.dll') { if (-not (Test-Path (Join-Path $core $n))) { throw "$n fehlt in $core. Erst Tools\Install-Mods.ps1 -DownloadOnly." } }
$managed = Join-Path $root 'server\valheim_server_Data\Managed'
$gameNames = 'assembly_valheim.dll', 'assembly_utils.dll', 'assembly_guiutils.dll', 'UnityEngine.dll', 'UnityEngine.CoreModule.dll', 'UnityEngine.PhysicsModule.dll', 'netstandard.dll'
$gameRefs = $gameNames | ForEach-Object { Join-Path $managed $_ } | Where-Object { Test-Path $_ }
foreach ($n in 'assembly_valheim.dll', 'assembly_guiutils.dll', 'UnityEngine.CoreModule.dll', 'UnityEngine.PhysicsModule.dll') {
    if (-not ($gameRefs | Where-Object { $_ -like "*\$n" })) { throw "$n fehlt in $managed." } }

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Force $out | Out-Null

$dll = Join-Path $out 'PoVTargetPortal.dll'
$refArgs = @(("/r:" + (Join-Path $core 'BepInEx.dll')), ("/r:" + (Join-Path $core '0Harmony.dll')), '/r:System.dll', '/r:System.Core.dll') +
           ($gameRefs | ForEach-Object { "/r:$_" })
$srcFiles = @(Get-ChildItem $src -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName)
& $csc /nologo /target:library /platform:anycpu /optimize+ /codepage:65001 /warnaserror+ ("/out:" + $dll) @refArgs @srcFiles
if ($LASTEXITCODE -ne 0) { throw 'Kompilieren fehlgeschlagen.' }

$lines = foreach ($f in Get-ChildItem $out -File) { '{0}  {1}  {2} Byte' -f (Get-FileHash $f.FullName -Algorithm SHA256).Hash, $f.Name, $f.Length }
$lines | Set-Content (Join-Path $here 'dist\Senfdeckel-PoVTargetPortal.sha256.txt') -Encoding ASCII
$lines | ForEach-Object { Write-Host $_ }
Write-Host "Gebaut: $out (gegen BepInEx $($bep.version), Valheim aus server\)"

if ($Test) {
    $bin = Join-Path $here 'test\bin'
    New-Item -ItemType Directory -Force $bin | Out-Null
    $exe = Join-Path $bin 'PoVTargetPortalTest.exe'
    $testFiles = @(Get-ChildItem (Join-Path $here 'test') -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName)
    & $csc /nologo /target:exe /platform:x64 /codepage:65001 ("/out:" + $exe) @refArgs ("/r:" + (Join-Path $core 'Mono.Cecil.dll')) ("/r:" + $dll) @testFiles
    if ($LASTEXITCODE -ne 0) { throw 'Test kompilieren fehlgeschlagen.' }
    '<?xml version="1.0"?><configuration><runtime><loadFromRemoteSources enabled="true"/></runtime></configuration>' |
        Set-Content ($exe + '.config') -Encoding ASCII
    $pov6 = Join-Path $root 'server\BepInEx\plugins\treextr-PathOfValheiman\PathOfValheiman\PathOfValheiman.dll'
    $pov7 = Join-Path $root 'server-pov7\BepInEx\plugins\treextr-PathOfValheiman\PathOfValheiman\PathOfValheiman.dll'
    $tp6 = Join-Path $root 'server\BepInEx\plugins\Smoothbrain-TargetPortal\TargetPortal.dll'
    $tp7 = Join-Path $root 'server-pov7\BepInEx\plugins\Smoothbrain-TargetPortal\TargetPortal.dll'
    foreach ($f in $pov6, $pov7, $tp6, $tp7) { if (-not (Test-Path $f)) { throw "$f fehlt." } }
    $log = Join-Path $bin 'test-last.txt'
    & $exe $dll $pov6 $pov7 $tp6 $tp7 $core $managed (Split-Path $pov6) *> $log
    $code = $LASTEXITCODE
    Get-Content $log | Where-Object { $_ -match 'FALSCH|Faelle|Ausnahme' } | ForEach-Object { Write-Host $_ }
    if ($code -ne 0) { throw "Offline-Test: Fehler (Exit $code), Ausgabe in $log" }
    Write-Host "Offline-Test bestanden ($log)"
}
