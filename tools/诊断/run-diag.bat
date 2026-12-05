@echo off
chcp 65001 >nul
title BoDeck WiFi Diagnostic
echo.
echo Collecting WiFi information, please wait (about 10 seconds)...
echo This script only READS information and does not change any settings.
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0diag-wifi.ps1"
echo.
pause