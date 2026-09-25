<#
.SYNOPSIS
    Builds and serves the documentation locally at http://localhost:8080 with auto-reload.
#>

$ErrorActionPreference = "Stop"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $ScriptDir

Write-Host "Updating UML architecture diagram..." -ForegroundColor Cyan
& "$ScriptDir\generate-uml.ps1"

Write-Host "Starting DocFX documentation preview server..." -ForegroundColor Cyan

try {
    dotnet tool run docfx docfx.json --serve
} catch {
    Write-Host "Restoring dotnet tools..." -ForegroundColor Yellow
    dotnet tool restore
    dotnet tool run docfx docfx.json --serve
}
