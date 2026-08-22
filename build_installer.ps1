<#
    Construit l'installeur BIMATIKA (BimatikaInstaller.exe) :
      1) compile MonPlugin pour net48 (Revit 2019-2024) et net8.0-windows (Revit 2025+)
      2) copie chaque build dans Installer\Payload\<annee>\
      3) publie l'installeur en exe unique auto-suffisant (dist\BimatikaInstaller.exe)

    Usage : .\build_installer.ps1
#>
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

$NetFxYears = 2019, 2020, 2021, 2022, 2023, 2024
$Net8Years  = 2025, 2026, 2027

Write-Host "== Compilation MonPlugin (net48) ==" -ForegroundColor Cyan
dotnet build "$root\MonPlugin.csproj" -c Release -f net48
if ($LASTEXITCODE -ne 0) { throw "Echec compilation net48" }

Write-Host "== Compilation MonPlugin (net8.0-windows) ==" -ForegroundColor Cyan
dotnet build "$root\MonPlugin.csproj" -c Release -f net8.0-windows
if ($LASTEXITCODE -ne 0) {
    Write-Warning "Echec compilation net8.0-windows (Revit 2025+ non installe sur ce poste ?) - ce build sera absent de l'installeur."
}

$netFxOut = Join-Path $root "bin\Release\net48"
$net8Out  = Join-Path $root "bin\Release\net8.0-windows"

function Copy-Payload($sourceDir, $years) {
    if (-not (Test-Path (Join-Path $sourceDir "MonPlugin.dll"))) {
        Write-Warning "Build introuvable dans $sourceDir - annees $($years -join ',') ignorees."
        return
    }
    foreach ($y in $years) {
        $dest = Join-Path $root "Installer\Payload\$y"
        New-Item -ItemType Directory -Force -Path $dest | Out-Null
        Copy-Item (Join-Path $sourceDir "MonPlugin.dll") $dest -Force
        Copy-Item (Join-Path $root "MonPlugin.addin") $dest -Force
        Copy-Item (Join-Path $root "bimatika16.png") $dest -Force
        Copy-Item (Join-Path $root "bimatika32.png") $dest -Force
        Write-Host "  Payload $y <- $sourceDir"
    }
}

Write-Host "== Copie des payloads ==" -ForegroundColor Cyan
Copy-Payload $netFxOut $NetFxYears
Copy-Payload $net8Out  $Net8Years

Write-Host "== Publication de l'installeur (exe unique) ==" -ForegroundColor Cyan
dotnet publish "$root\Installer\BimatikaInstaller.csproj" -c Release -r win-x64 --self-contained true
if ($LASTEXITCODE -ne 0) { throw "Echec publication installeur" }

$publishDir = Join-Path $root "Installer\bin\Release\net8.0-windows7.0\win-x64\publish"
$distDir = Join-Path $root "dist"
if (Test-Path $distDir) { Remove-Item $distDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $distDir | Out-Null

Copy-Item (Join-Path $publishDir "BimatikaInstaller.exe") (Join-Path $distDir "BimatikaInstaller.exe") -Force

# PublishSingleFile exclut silencieusement les .dll des fichiers "content" copies :
# Payload\ est donc copie manuellement a cote de l'exe (l'installeur lit
# AppContext.BaseDirectory\Payload\<annee>\ au demarrage).
Copy-Item (Join-Path $root "Installer\Payload") (Join-Path $distDir "Payload") -Recurse -Force

Write-Host ""
Write-Host "OK : dist\BimatikaInstaller.exe (+ dist\Payload\) prets a etre distribues." -ForegroundColor Green
Write-Host "     Distribuer le dossier dist\ complet (exe + Payload), pas l'exe seul." -ForegroundColor Yellow
