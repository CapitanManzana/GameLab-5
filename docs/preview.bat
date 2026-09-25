@echo off
cd /d "%~dp0"
echo Updating UML architecture diagram...
powershell -NoProfile -ExecutionPolicy Bypass -File .\generate-uml.ps1
echo Starting local documentation server at http://localhost:8080...
dotnet tool run docfx docfx.json --serve
if %ERRORLEVEL% NEQ 0 (
    echo Restoring dotnet tools...
    dotnet tool restore
    dotnet tool run docfx docfx.json --serve
)
pause
