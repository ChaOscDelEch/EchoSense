# Complete startup script for all EchoSense services
# Run this in PowerShell to start everything in the correct order

Write-Host "======================================" -ForegroundColor Cyan
Write-Host "  EchoSense Service Startup Script" -ForegroundColor Cyan
Write-Host "======================================" -ForegroundColor Cyan
Write-Host ""

# Get script directory
$scriptPath = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $scriptPath

Write-Host "1️⃣  Starting ML Service (port 8000)..." -ForegroundColor Yellow
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$scriptPath\src\EchoSense.ML'; .\venv\Scripts\python.exe main_demo.py"
Start-Sleep -Seconds 3

Write-Host "2️⃣  Starting API Service (port 5000/5001)..." -ForegroundColor Yellow
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$scriptPath\src\EchoSense.Api'; dotnet run"
Start-Sleep -Seconds 5

Write-Host "3️⃣  Starting Blazor App (port 5002)..." -ForegroundColor Yellow
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$scriptPath\src\EchoSense.BlazorApp'; dotnet run"
Start-Sleep -Seconds 3

Write-Host ""
Write-Host "✅ All services starting!" -ForegroundColor Green
Write-Host ""
Write-Host "📋 Service URLs:" -ForegroundColor Cyan
Write-Host "   • ML Service:    http://localhost:8000" -ForegroundColor White
Write-Host "   • API:           http://localhost:5000/swagger" -ForegroundColor White
Write-Host "   • Blazor App:    http://localhost:5002" -ForegroundColor White
Write-Host "   • Upload Audio:  http://localhost:5002/upload-audio" -ForegroundColor White
Write-Host ""
Write-Host "⏳ Wait ~10 seconds for all services to fully start..." -ForegroundColor Yellow
Write-Host ""
Write-Host "Press any key to open the app in your browser..."
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")

Start-Process "http://localhost:5002/upload-audio"
