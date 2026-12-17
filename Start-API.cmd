@echo off
setlocal
cd /d "%~dp0"
echo Swagger: http://localhost:5284/swagger/index.html
echo Press Ctrl+C to stop the server.
dotnet run --project ".\HydrogenAPI\HydrogenAPI.csproj" --launch-profile http
if errorlevel 1 pause
