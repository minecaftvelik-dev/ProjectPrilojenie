@echo off
title VerifyShot - Stopping
color 0C

echo.
echo  Stopping all VerifyShot services...
echo.

taskkill /fi "WINDOWTITLE eq VerifyShot*" /f >nul 2>&1
taskkill /im ngrok.exe /f >nul 2>&1

echo  Done! All servers stopped.
echo.
pause
