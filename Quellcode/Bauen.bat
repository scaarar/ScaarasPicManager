@echo off
rem Baut ScaarasPicManager.exe ohne Rueckfragen (fuer Claude Code und schnelle Tests).
rem Beendet vorher ein laufendes Programm, damit die Datei ueberschrieben werden kann.
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo Der .NET-Compiler wurde nicht gefunden.
    exit /b 1
)
for %%I in ("%CSC%") do set "CSCDIR=%%~dpI"
taskkill /im ScaarasPicManager.exe /f >nul 2>&1
"%CSC%" /nologo /target:winexe /out:..\ScaarasPicManager.exe /win32icon:ScaarasPicManager.ico /resource:sticker.png,sticker.png /lib:"%CSCDIR%WPF" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:PresentationCore.dll /reference:WindowsBase.dll /reference:System.Xaml.dll /reference:Microsoft.VisualBasic.dll /reference:System.Web.Extensions.dll ScaarasPicManager.cs
exit /b %errorlevel%
