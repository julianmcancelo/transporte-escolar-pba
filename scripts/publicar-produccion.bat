@echo off
REM Sube los commits a GitHub y publica la web en AWS Lambda (produccion)
cd /d "%~dp0.."
set "DOTNET_ROOT=%USERPROFILE%\.dotnet"
set "PATH=%USERPROFILE%\.dotnet;%LOCALAPPDATA%\Microsoft\dotnet;%PATH%"
echo.
echo === 1/2 Subiendo commits a GitHub ===
git push origin main
if errorlevel 1 goto error
echo.
echo === 2/2 Publicando en produccion (AWS Lambda) ===
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0deploy-aws-lambda.ps1"
if errorlevel 1 goto error
echo.
echo === LISTO: GitHub y produccion actualizados ===
pause
exit /b 0
:error
echo.
echo === ERROR: revisar los mensajes de arriba ===
pause
exit /b 1
