<#
    Builds the plugin and copies it into BepInEx/plugins.

    Usage:
        ./scripts/deploy.ps1            # the Dev build: the test bridge, probes, profilers (T-0472)
        ./scripts/deploy.ps1 -Release   # the Release build, as runners get it (no bridge)
        ./scripts/deploy.ps1 -GameRoot "G:\SteamLibrary\steamapps\common\The Forest"

    Set FOREST_ROOT as an environment variable to avoid passing -GameRoot.
    Bridge tests, e2e and the forest MCP tools need the Dev build.
#>
param(
    [string]$GameRoot = $env:FOREST_ROOT,
    [ValidateSet("Dev", "Release", "Debug")]
    [string]$Configuration = "Dev",
    [switch]$Release
)

if ($Release) { $Configuration = "Release" }

$ErrorActionPreference = "Stop"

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

    Copy-Item $dll $pluginDir -Force
    Write-Host "Deployed the $Configuration build -> $pluginDir" -ForegroundColor Green

    # Shipped data (collectibles/, locations/) is embedded in the DLL and
    # written out by the plugin on startup - see src/Data/ShippedData.cs.
    # Nothing to sync here; a drop-in install behaves exactly like this one.
}
finally {
    Pop-Location
}
