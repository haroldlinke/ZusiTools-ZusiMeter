@echo off
rem Release_erstellen.bat - Version: 8.1.1 (2026-12-09) - startet Release_erstellen.ps1 (nach dem Vorbild von ZusiStart)
rem Parameter werden durchgereicht, z.B. -OhneBuild, -Probelauf oder -OhneZa7
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Release_erstellen.ps1" %*
pause
