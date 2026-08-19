# Build script for Net Analyzer
# Builds the React frontend and .NET backend in one step

param(
    [switch]$Release,
    [switch]$Publish,
    [switch]$SkipFrontend
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

Write-Host ""
Write-Host "  Net Analyzer Build Script" -ForegroundColor Cyan
Write-Host "  ========================" -ForegroundColor Cyan
Write-Host ""

# Build frontend
if (-not $SkipFrontend) {
    Write-Host "[1/3] Building React frontend..." -ForegroundColor Yellow
    Push-Location "$root\src\web-ui"
    npm.cmd install --silent
    npm.cmd run build
    Pop-Location
    Write-Host "  Frontend built -> src\NetAnalyzer.Agent\wwwroot\" -ForegroundColor Green
} else {
    Write-Host "[1/3] Skipping frontend build" -ForegroundColor DarkGray
}

# Build backend
$config = if ($Release) { "Release" } else { "Debug" }
Write-Host "[2/3] Building .NET agent ($config)..." -ForegroundColor Yellow
dotnet build "$root\src\NetAnalyzer.Agent" --configuration $config
Write-Host "  Backend built" -ForegroundColor Green

# Publish (optional)
if ($Publish) {
    Write-Host "[3/3] Publishing self-contained executable..." -ForegroundColor Yellow
    dotnet publish "$root\src\NetAnalyzer.Agent" `
        --configuration Release `
        --runtime win-x64 `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        --output "$root\publish"
    Write-Host "  Published -> publish\NetAnalyzer.Agent.exe" -ForegroundColor Green
} else {
    Write-Host "[3/3] Skipping publish (use -Publish flag to create single-file exe)" -ForegroundColor DarkGray
}

Write-Host ""
Write-Host "  Build complete! Run with:" -ForegroundColor Cyan
Write-Host "    dotnet run --project src\NetAnalyzer.Agent" -ForegroundColor White
Write-Host ""
