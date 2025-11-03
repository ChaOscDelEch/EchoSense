# PowerShell script to start ML service
Write-Host "🚀 Starting EchoSense ML Service..." -ForegroundColor Cyan

# Navigate to script directory
Set-Location $PSScriptRoot

# Activate virtual environment and start service
& .\venv\Scripts\python.exe main_demo.py
