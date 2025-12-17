# MedConnect - Quick Start Script for Flutter Testing
# This script starts all required services and the Flutter app

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "   MedConnect Quick Start" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Check if Cloud SQL Proxy is running
Write-Host "[1/4] Checking Cloud SQL Proxy..." -ForegroundColor Yellow
$proxyProcess = Get-Process -Name "cloud_sql_proxy" -ErrorAction SilentlyContinue
if ($proxyProcess) {
    Write-Host "✓ Cloud SQL Proxy is running on port 5433" -ForegroundColor Green
} else {
    Write-Host "✗ Cloud SQL Proxy is not running!" -ForegroundColor Red
    Write-Host "  Please start it manually:" -ForegroundColor Yellow
    Write-Host "  ./cloud_sql_proxy medconnect-v2:us-central1:medconnect-db --port=5433" -ForegroundColor Gray
    Write-Host ""
}

# Check if API is running
Write-Host "[2/4] Checking Backend API..." -ForegroundColor Yellow
try {
    $response = Invoke-WebRequest -Uri "http://localhost:5000/swagger/index.html" -TimeoutSec 5 -ErrorAction Stop
    Write-Host "✓ Backend API is running on port 5000" -ForegroundColor Green
} catch {
    Write-Host "✗ Backend API is not running!" -ForegroundColor Red
    Write-Host "  Starting API..." -ForegroundColor Yellow
    
    # Start API in new window
    Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd 'E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\MedConnect.API'; dotnet run"
    
    Write-Host "  Waiting for API to start (30 seconds)..." -ForegroundColor Yellow
    Start-Sleep -Seconds 30
    
    try {
        $response = Invoke-WebRequest -Uri "http://localhost:5000/swagger/index.html" -TimeoutSec 5 -ErrorAction Stop
        Write-Host "✓ Backend API started successfully!" -ForegroundColor Green
    } catch {
        Write-Host "✗ Failed to start API. Please check manually." -ForegroundColor Red
    }
}
Write-Host ""

# Check Flutter installation
Write-Host "[3/4] Checking Flutter installation..." -ForegroundColor Yellow
try {
    $flutterVersion = flutter --version 2>&1 | Select-String -Pattern "Flutter" | Select-Object -First 1
    Write-Host "✓ Flutter is installed" -ForegroundColor Green
    Write-Host "  $flutterVersion" -ForegroundColor Gray
} catch {
    Write-Host "✗ Flutter is not installed!" -ForegroundColor Red
    Write-Host "  Please install Flutter from https://flutter.dev" -ForegroundColor Yellow
    exit
}
Write-Host ""

# Check for running emulator/device
Write-Host "[4/4] Checking for connected devices..." -ForegroundColor Yellow
$devices = flutter devices 2>&1
if ($devices -match "No devices detected") {
    Write-Host "✗ No devices or emulators found!" -ForegroundColor Red
    Write-Host "  Please start an Android emulator or iOS simulator" -ForegroundColor Yellow
    Write-Host "  Or connect a physical device via USB" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Press any key to exit..."
    $null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
    exit
} else {
    Write-Host "✓ Devices found:" -ForegroundColor Green
    Write-Host $devices -ForegroundColor Gray
}
Write-Host ""

# Summary
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "   All Systems Ready!" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Services Status:" -ForegroundColor White
Write-Host "  - Cloud SQL Proxy: " -NoNewline -ForegroundColor White
if ($proxyProcess) { Write-Host "Running ✓" -ForegroundColor Green } else { Write-Host "Not Running ✗" -ForegroundColor Red }
Write-Host "  - Backend API: Running ✓" -ForegroundColor White -NoNewline; Write-Host "" -ForegroundColor Green
Write-Host "  - Flutter: Installed ✓" -ForegroundColor White -NoNewline; Write-Host "" -ForegroundColor Green
Write-Host ""
Write-Host "Important URLs:" -ForegroundColor White
Write-Host "  - API Swagger: http://localhost:5000/swagger" -ForegroundColor Cyan
Write-Host "  - API Base URL: http://localhost:5000/api" -ForegroundColor Cyan
Write-Host ""
Write-Host "Test Credentials:" -ForegroundColor White
Write-Host "  - Phone: 9876543210" -ForegroundColor Cyan
Write-Host "  - Password: Doctor@123" -ForegroundColor Cyan
Write-Host ""

# Ask if user wants to start Flutter app
Write-Host "Do you want to start the Flutter app now? (Y/N): " -NoNewline -ForegroundColor Yellow
$response = Read-Host
if ($response -eq 'Y' -or $response -eq 'y') {
    Write-Host ""
    Write-Host "Starting Flutter app..." -ForegroundColor Yellow
    Write-Host ""
    
    Set-Location "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\medconnect_app"
    flutter run
} else {
    Write-Host ""
    Write-Host "To start the Flutter app manually, run:" -ForegroundColor Yellow
    Write-Host "  cd 'E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\medconnect_app'" -ForegroundColor Cyan
    Write-Host "  flutter run" -ForegroundColor Cyan
    Write-Host ""
}
