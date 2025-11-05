# Download FFmpeg for Windows
Write-Host "Downloading FFmpeg..." -ForegroundColor Cyan

$ffmpegUrl = "https://github.com/BtbN/FFmpeg-Builds/releases/download/latest/ffmpeg-master-latest-win64-gpl.zip"
$tempZip = "$env:TEMP\ffmpeg.zip"
$extractPath = "$PSScriptRoot\src\EchoSense.Api\ffmpeg"

try {
    # Download
    Invoke-WebRequest -Uri $ffmpegUrl -OutFile $tempZip -UseBasicParsing
    Write-Host "✓ Downloaded FFmpeg" -ForegroundColor Green
    
    # Extract
    Expand-Archive -Path $tempZip -DestinationPath $env:TEMP\ffmpeg-extract -Force
    
    # Copy binaries
    New-Item -ItemType Directory -Path $extractPath -Force | Out-Null
    $binPath = Get-ChildItem -Path "$env:TEMP\ffmpeg-extract" -Recurse -Directory | Where-Object { $_.Name -eq "bin" } | Select-Object -First 1
    Copy-Item "$($binPath.FullName)\*" -Destination $extractPath -Force
    
    Write-Host "✓ FFmpeg installed to: $extractPath" -ForegroundColor Green
    Write-Host ""
    Write-Host "Files installed:" -ForegroundColor Yellow
    Get-ChildItem $extractPath | ForEach-Object { Write-Host "  - $($_.Name)" }
    
    # Cleanup
    Remove-Item $tempZip -Force
    Remove-Item "$env:TEMP\ffmpeg-extract" -Recurse -Force
    
    Write-Host ""
    Write-Host "✓ FFmpeg ready for audio conversion!" -ForegroundColor Green
}
catch {
    Write-Host "✗ Error: $_" -ForegroundColor Red
}
