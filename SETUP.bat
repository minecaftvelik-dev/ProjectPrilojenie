@echo off
title VerifyShot - First Time Setup
color 0A

echo.
echo  ============================================
echo       VerifyShot - First Time Setup
echo  ============================================
echo.

set ROOT=%~dp0
cd /d "%ROOT%"

:: Check Python
echo [1/5] Checking Python...
python --version >nul 2>&1
if %errorlevel% neq 0 (
    echo   ERROR: Python not found!
    echo   Download from: https://www.python.org/downloads/
    echo   IMPORTANT: Check "Add Python to PATH" during install
    pause
    exit /b
)
echo   OK

:: Check .NET
echo [2/5] Checking .NET 8 SDK...
dotnet --version >nul 2>&1
if %errorlevel% neq 0 (
    echo   ERROR: .NET 8 SDK not found!
    echo   Download from: https://dotnet.microsoft.com/download/dotnet/8.0
    pause
    exit /b
)
echo   OK

:: Check PostgreSQL and create database
echo [3/5] Setting up PostgreSQL database...
set DB_CREATED=0

if not exist "%ROOT%.env" (
    echo   Creating .env file...
    set /p PGPASS="  Enter your PostgreSQL password: "
    echo DATABASE_URL=Host=localhost;Port=5432;Database=verifyshot;Username=postgres;Password=%PGPASS%> "%ROOT%.env"
    echo PORT=5000>> "%ROOT%.env"
) else (
    echo   .env file already exists
)

:: Try to create database
for %%P in (17 16 15 14) do (
    if exist "C:\Program Files\PostgreSQL\%%P\bin\psql.exe" (
        echo   Found PostgreSQL %%P
        for /f "tokens=2 delims==" %%A in ('findstr "DATABASE_URL" "%ROOT%.env"') do set CONNSTR=%%A
        for /f "tokens=2 delims==" %%A in ('findstr "Password" "%ROOT%.env"') do set PGPASSWORD=%%A
        "C:\Program Files\PostgreSQL\%%P\bin\psql" -U postgres -tc "SELECT 1 FROM pg_database WHERE datname='verifyshot'" | findstr "1" >nul 2>&1
        if %errorlevel% neq 0 (
            "C:\Program Files\PostgreSQL\%%P\bin\psql" -U postgres -c "CREATE DATABASE verifyshot;" >nul 2>&1
            echo   Database 'verifyshot' created
        ) else (
            echo   Database 'verifyshot' already exists
        )
        set DB_CREATED=1
        goto :db_done
    )
)
:db_done
if %DB_CREATED%==0 (
    echo   WARNING: Could not find PostgreSQL installation
    echo   Create database manually: CREATE DATABASE verifyshot;
)

:: Install Python packages
echo [4/5] Installing Python packages...
cd /d "%ROOT%crypto-python"
pip install -r requirements.txt -q
echo   OK

:: Restore .NET packages
echo [5/5] Restoring .NET packages...
cd /d "%ROOT%api-dotnet"
dotnet restore -q
echo   OK

echo.
echo  ============================================
echo   Setup complete! Run START.bat to launch.
echo  ============================================
echo.
pause
