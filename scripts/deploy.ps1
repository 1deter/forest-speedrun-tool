<#
    Builds the plugin and copies both files into BepInEx/plugins: the run
    file ForestOverlay.dll and the practice file ForestOverlay.Practice.dll
    (T-0474; one build makes both, at the same version).

    Usage:
        ./scripts/deploy.ps1              # the Dev build: the test bridge, probes, profilers (T-0472)
        ./scripts/deploy.ps1 -Release     # the Release build, as runners get it (no bridge)
        ./scripts/deploy.ps1 -NoPractice  # the run file alone; a practice file there is removed
        ./scripts/deploy.ps1 -GameRoot "G:\SteamLibrary\steamapps\common\The Forest"

    Set FOREST_ROOT as an environment variable to avoid passing -GameRoot.
    A checkout aimed at a test copy (.forest-root, scripts/game-copy.py)
    deploys into that copy.
    Bridge tests, e2e and the forest MCP tools need the Dev build.
#>
param(
    [string]$GameRoot,
    [ValidateSet("Dev", "Release", "Debug")]
    [string]$Configuration = "Dev",
    [switch]$Release,
    [switch]$NoPractice
)

if ($Release) { $Configuration = "Release" }

$ErrorActionPreference = "Stop"

if (-not $GameRoot) {
    $rootFile = Join-Path (Split-Path $PSScriptRoot -Parent) ".forest-root"
    if (Test-Path $rootFile) { $GameRoot = (Get-Content $rootFile -Encoding UTF8 -TotalCount 1).Trim() }
    else { $GameRoot = $env:FOREST_ROOT }
}
if (-not $GameRoot) {
    throw "No game root. Pass -GameRoot or set the FOREST_ROOT environment variable."
}

$managed = Join-Path $GameRoot "TheForest_Data\Managed"
if (-not (Test-Path $managed)) {
    throw "Managed folder not found at: $managed"
}

$pluginDir = Join-Path $GameRoot "BepInEx\plugins"
if (-not (Test-Path $pluginDir)) {
    throw "BepInEx plugins folder not found at: $pluginDir. Is BepInEx installed?"
}

$root = Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    Write-Host "Building $Configuration against $managed" -ForegroundColor Cyan
    dotnet build -c $Configuration -p:ForestManagedPath="$managed"
    if ($LASTEXITCODE -ne 0) { throw "Build failed." }

    $dll = Join-Path $root "bin\$Configuration\net35\ForestOverlay.dll"
    if (-not (Test-Path $dll)) { throw "Built DLL not found at $dll" }
    $practiceDll = Join-Path $root "bin\$Configuration\net35\ForestOverlay.Practice.dll"
    if (-not $NoPractice -and -not (Test-Path $practiceDll)) { throw "Built practice DLL not found at $practiceDll" }

    Copy-Item $dll $pluginDir -Force
    $installedPractice = Join-Path $pluginDir "ForestOverlay.Practice.dll"
    if ($NoPractice) {
        # The run file alone (the race file's check): a practice file left
        # from an earlier deploy would load beside it.
        if (Test-Path $installedPractice) { Remove-Item $installedPractice -Force }
        Write-Host "Deployed the $Configuration run file alone -> $pluginDir" -ForegroundColor Green
    }
    else {
        Copy-Item $practiceDll $pluginDir -Force
        Write-Host "Deployed the $Configuration build (run file + practice file) -> $pluginDir" -ForegroundColor Green
    }

    # Shipped data (collectibles/) is embedded in the DLL and
    # written out by the plugin on startup - see src/Data/ShippedData.cs.
    # Nothing to sync here; a drop-in install behaves exactly like this one.
}
finally {
    Pop-Location
}
