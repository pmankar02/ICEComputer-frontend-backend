@echo off
title ICE Computer - Full Stack Launcher
color 0A

echo ===================================================
echo       ICE Computer - Starting API & Client
echo ===================================================
echo.

:: 1. Launch Backend API (.NET)
echo [1/2] Starting Backend API on http://localhost:5056...
start "ICE Computer - Backend API" cmd /k "cd /d "%~dp0ICEComputer.API" && dotnet run"

:: Wait 3 seconds to let backend initialize
timeout /t 3 /nobreak >nul

:: 2. Launch Frontend Client (Vite + React)
echo [2/2] Starting Frontend Client on http://localhost:5173...
start "ICE Computer - Frontend Client" cmd /k "cd /d "%~dp0ICEComputer.client" && npm run dev"

echo.
echo ===================================================
echo  Both projects are running!
echo  Backend:  http://localhost:5056
echo  Frontend: http://localhost:5173
echo ===================================================
pause
