Write-Host "===================================================" -ForegroundColor Cyan
Write-Host "      ICE Computer - Starting API & Client         " -ForegroundColor Cyan
Write-Host "===================================================" -ForegroundColor Cyan

$root = $PSScriptRoot

# 1. Start Backend API
Write-Host "`n[1/2] Starting Backend API (.NET)..." -ForegroundColor Yellow
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$root\ICEComputer.API'; Write-Host 'Starting API...'; dotnet run"

Start-Sleep -Seconds 3

# 2. Start Frontend Client
Write-Host "[2/2] Starting Frontend Client (React + Vite)..." -ForegroundColor Green
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$root\ICEComputer.client'; Write-Host 'Starting Client...'; npm run dev"

Write-Host "`nBoth projects have been started in separate windows!" -ForegroundColor Green
Write-Host "Backend API:  http://localhost:5056"
Write-Host "Frontend App: http://localhost:5173"
