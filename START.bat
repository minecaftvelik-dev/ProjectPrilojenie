@echo off
title VerifyShot - Starting
color 0A

set ROOT=%~dp0
cd /d "%ROOT%"

echo.
echo  ============================================
echo       VerifyShot - Starting All Services
echo  ============================================
echo.

:: Copy frontend
if not exist "%ROOT%api-dotnet\wwwroot" mkdir "%ROOT%api-dotnet\wwwroot"
copy /y "%ROOT%frontend\index.html" "%ROOT%api-dotnet\wwwroot\" >nul
copy /y "%ROOT%frontend\manifest.json" "%ROOT%api-dotnet\wwwroot\" >nul
echo  Frontend copied OK

:: Start Python
start "VerifyShot Crypto" cmd /k "cd /d "%ROOT%crypto-python" && title VerifyShot Crypto && color 0B && echo === Python Crypto Service === && python main.py"
timeout /t 2 /nobreak >nul
echo  Python started OK

:: Start API
start "VerifyShot API" cmd /k "cd /d "%ROOT%api-dotnet" && title VerifyShot API && color 0E && echo === ASP.NET API === && dotnet run"
timeout /t 5 /nobreak >nul
echo  API started OK

:: Start ngrok
start "VerifyShot ngrok" cmd /k "title VerifyShot ngrok && color 0D && echo === ngrok === && ngrok http 5000"
echo  ngrok started OK

echo.
echo  ============================================
echo   All services started!
echo.
echo   API:    http://localhost:5000
echo   Crypto: http://localhost:8001
echo   ngrok:  check the ngrok window
echo  ============================================
echo.
pause
