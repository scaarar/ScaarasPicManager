@echo off
cd /d "%~dp0"
call "%~dp0Bauen.bat"
if errorlevel 1 (
    echo.
    echo Beim Erstellen ist ein Fehler aufgetreten.
    pause
    exit /b 1
)
start "" "%~dp0..\ScaarasPicManager.exe"
