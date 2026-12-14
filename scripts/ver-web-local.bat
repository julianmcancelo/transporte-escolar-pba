@echo off
REM Levanta la plataforma web en modo local (datos de prueba en memoria)
cd /d "%~dp0.."
set "DOTNET_ROOT=%USERPROFILE%\.dotnet"
set "PATH=%USERPROFILE%\.dotnet;%LOCALAPPDATA%\Microsoft\dotnet;%PATH%"
set ASPNETCORE_ENVIRONMENT=Development
echo Abriendo la web en http://localhost:5080 ...
dotnet run --project src\TransporteEscolar.Web\TransporteEscolar.Web.csproj --urls http://localhost:5080
pause
