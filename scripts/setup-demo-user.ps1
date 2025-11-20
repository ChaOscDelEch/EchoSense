#!/usr/bin/env pwsh
# Setup Demo User in Database
# This creates a demo user (ID: 00000000-0000-0000-0000-000000000001) for unauthenticated testing

Write-Host "🔧 Setting up demo user for EchoSense..." -ForegroundColor Cyan

$dbPath = "src/EchoSense.Api/echosense.db"
$sqlFile = "scripts/create-demo-user.sql"

if (-not (Test-Path $dbPath)) {
    Write-Host "❌ Database not found at: $dbPath" -ForegroundColor Red
    Write-Host "   Please run the API once to create the database" -ForegroundColor Yellow
    exit 1
}

if (-not (Test-Path $sqlFile)) {
    Write-Host "❌ SQL file not found at: $sqlFile" -ForegroundColor Red
    exit 1
}

# Read SQL file
$sql = Get-Content $sqlFile -Raw

# Use dotnet ef to execute the SQL
Write-Host "📝 Executing SQL script..." -ForegroundColor Yellow

try {
    # Add EF Core CLI tools path
    $env:PATH = "$env:PATH;$env:USERPROFILE\.dotnet\tools"
    
    # Navigate to API directory and execute SQL via migration
    Push-Location "src/EchoSense.Api"
    
    # Create a temporary migration to insert the demo user
    $migrationSql = @"
-- Demo User Setup
$sql
"@
    
    # Execute raw SQL using dotnet-ef
    $tempFile = [System.IO.Path]::GetTempFileName() + ".sql"
    $migrationSql | Out-File -FilePath $tempFile -Encoding UTF8
    
    # Execute the SQL file using SQLite
    if (Get-Command "sqlite3.exe" -ErrorAction SilentlyContinue) {
        sqlite3.exe "echosense.db" ".read $tempFile"
    }
    else {
        Write-Host "⚠️  sqlite3.exe not found. Using alternative method..." -ForegroundColor Yellow
        
        # Alternative: Use .NET to execute SQL
        Add-Type -Path "bin/Debug/net9.0/Microsoft.Data.Sqlite.dll"
        $connectionString = "Data Source=echosense.db"
        $connection = New-Object Microsoft.Data.Sqlite.SqliteConnection($connectionString)
        $connection.Open()
        
        $command = $connection.CreateCommand()
        $command.CommandText = $sql
        $command.ExecuteNonQuery()
        
        $connection.Close()
    }
    
    Remove-Item $tempFile -ErrorAction SilentlyContinue
    Pop-Location
    
    Write-Host "✅ Demo user created successfully!" -ForegroundColor Green
    Write-Host "   User ID: 00000000-0000-0000-0000-000000000001" -ForegroundColor Gray
    Write-Host "   Name: Demo User" -ForegroundColor Gray
    Write-Host "   Email: demo@echosense.app" -ForegroundColor Gray
}
catch {
    Write-Host "❌ Error creating demo user: $_" -ForegroundColor Red
    Pop-Location
    exit 1
}
