<#
.SYNOPSIS
    Build Roguelands-Plus plugins (RoguelandsZH + RoguelandsQoL), optionally deploy to game directory and package a Release ZIP.
.EXAMPLE
    pwsh ./scripts/build.ps1
    pwsh ./scripts/build.ps1 -GameDir "F:\SteamLibrary\steamapps\common\Roguelands" -Deploy -Package
#>
param(
    [string]$GameDir = "F:\SteamLibrary\steamapps\common\Roguelands",
    [string]$Version = "1.4.0",
    [switch]$Deploy,
    [switch]$Package
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$csc = "C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe"
$managed = Join-Path $GameDir "Roguelands_Data\Managed"
$bepCore = Join-Path $GameDir "BepInEx\core"

if (-not (Test-Path $csc)) { throw "csc.exe (.NET 3.5) not found at $csc" }
if (-not (Test-Path "$managed\Assembly-CSharp.dll")) { throw "Roguelands Managed DLLs not found at $managed" }
if (-not (Test-Path "$bepCore\BepInEx.dll")) { throw "BepInEx 5 (x86) core DLLs not found at $bepCore" }

$buildDir = Join-Path $repoRoot "build"
New-Item -ItemType Directory -Force -Path $buildDir | Out-Null

Write-Host "[1/2] Compiling RoguelandsZH.dll..." -ForegroundColor Cyan
& $csc /nologo /noconfig /nostdlib /target:library /optimize+ `
    /out:"$buildDir\RoguelandsZH.dll" `
    /r:"$managed\mscorlib.dll" `
    /r:"$managed\System.dll" `
    /r:"$managed\System.Core.dll" `
    /r:"$managed\UnityEngine.dll" `
    /r:"$managed\Assembly-CSharp.dll" `
    /r:"$bepCore\BepInEx.dll" `
    /r:"$bepCore\0Harmony.dll" `
    "$repoRoot\src\RoguelandsZH\RoguelandsZH.cs"
if ($LASTEXITCODE -ne 0) { throw "RoguelandsZH.dll compilation failed!" }

Write-Host "[2/2] Compiling RoguelandsQoL.dll..." -ForegroundColor Cyan
& $csc /nologo /noconfig /nostdlib /target:library /optimize+ `
    /out:"$buildDir\RoguelandsQoL.dll" `
    /r:"$managed\mscorlib.dll" `
    /r:"$managed\System.dll" `
    /r:"$managed\System.Core.dll" `
    /r:"$managed\UnityEngine.dll" `
    /r:"$managed\Assembly-CSharp.dll" `
    /r:"$bepCore\BepInEx.dll" `
    "$repoRoot\src\RoguelandsQoL\RoguelandsQoL.cs"
if ($LASTEXITCODE -ne 0) { throw "RoguelandsQoL.dll compilation failed!" }

if ($Deploy) {
    Write-Host "Deploying to $GameDir\BepInEx\plugins..." -ForegroundColor Green
    $zhDest = Join-Path $GameDir "BepInEx\plugins\RoguelandsZH"
    $qolDest = Join-Path $GameDir "BepInEx\plugins\RoguelandsQoL"
    New-Item -ItemType Directory -Force -Path $zhDest, $qolDest | Out-Null

    Copy-Item "$buildDir\RoguelandsZH.dll" "$zhDest\RoguelandsZH.dll" -Force
    Copy-Item "$repoRoot\translations\translations.txt" "$zhDest\translations.txt" -Force
    Copy-Item "$buildDir\RoguelandsQoL.dll" "$qolDest\RoguelandsQoL.dll" -Force
    Write-Host "Deployed successfully!" -ForegroundColor Green
}

if ($Package) {
    $distDir = Join-Path $repoRoot "dist"
    $stage = Join-Path $distDir "stage"
    if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
    New-Item -ItemType Directory -Force -Path "$stage\BepInEx\plugins\RoguelandsZH", "$stage\BepInEx\plugins\RoguelandsQoL" | Out-Null

    Copy-Item "$buildDir\RoguelandsZH.dll" "$stage\BepInEx\plugins\RoguelandsZH\" -Force
    Copy-Item "$repoRoot\translations\translations.txt" "$stage\BepInEx\plugins\RoguelandsZH\" -Force
    Copy-Item "$buildDir\RoguelandsQoL.dll" "$stage\BepInEx\plugins\RoguelandsQoL\" -Force
    Copy-Item "$repoRoot\README.md" "$stage\" -Force
    Copy-Item "$repoRoot\LICENSE" "$stage\" -Force

    $zipOut = Join-Path $distDir "Roguelands-Plus-v$Version.zip"
    if (Test-Path $zipOut) { Remove-Item $zipOut -Force }
    Compress-Archive -Path "$stage\*" -DestinationPath $zipOut -Force
    Remove-Item -Recurse -Force $stage
    Write-Host "Packaged release ZIP -> $zipOut" -ForegroundColor Yellow
}
