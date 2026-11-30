@echo off
cd /d "%~dp0"

docker compose -f compose.yaml up -d --build
set "exitCode=%ERRORLEVEL%"

if not "%exitCode%"=="0" goto finish

docker compose -f compose.yaml ps
set "exitCode=%ERRORLEVEL%"

:finish
echo.
if "%exitCode%"=="0" (
    echo Deployment completed successfully.
) else (
    echo Deployment failed with exit code %exitCode%.
)

echo.
pause
exit /b %exitCode%