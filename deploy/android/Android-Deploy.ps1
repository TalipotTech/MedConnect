# Android Build & Deploy Script for Suham.AI
# This script helps with building and deploying the Android app

param(
    [Parameter(Mandatory=$false)]
    [ValidateSet('check-device', 'run-debug', 'run-release', 'build-apk', 'build-aab', 'install', 'uninstall', 'clean')]
    [string]$Action = 'check-device'
)

$AppPath = "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\medconnect_app"
$PackageName = "com.suhamai.healthcare"

# Change to app directory
Set-Location $AppPath

Write-Host "Suham.AI - Android Deployment Tool" -ForegroundColor Cyan
Write-Host "===================================" -ForegroundColor Cyan
Write-Host ""

switch ($Action) {
    'check-device' {
        Write-Host "Checking connected devices..." -ForegroundColor Yellow
        flutter devices
        Write-Host ""
        Write-Host "ADB devices:" -ForegroundColor Yellow
        adb devices
        Write-Host ""
        Write-Host "Tip: If no devices shown, enable USB Debugging on your Android device" -ForegroundColor Green
    }
    
    'run-debug' {
        Write-Host "Running app in DEBUG mode on device..." -ForegroundColor Yellow
        Write-Host "This includes hot reload and debug tools" -ForegroundColor Gray
        flutter run
    }
    
    'run-release' {
        Write-Host "Running app in RELEASE mode on device..." -ForegroundColor Yellow
        Write-Host "This is production-like performance testing" -ForegroundColor Gray
        flutter run --release
    }
    
    'build-apk' {
        Write-Host "Building Release APK..." -ForegroundColor Yellow
        Write-Host ""
        
        # Clean previous builds
        Write-Host "Cleaning previous builds..." -ForegroundColor Gray
        flutter clean
        flutter pub get
        
        Write-Host ""
        Write-Host "Building signed APK (split by ABI for smaller sizes)..." -ForegroundColor Yellow
        flutter build apk --release --split-per-abi
        
        Write-Host ""
        Write-Host "✓ Build Complete!" -ForegroundColor Green
        Write-Host ""
        Write-Host "APK files location:" -ForegroundColor Cyan
        Get-ChildItem "build\app\outputs\flutter-apk\*-release.apk" | ForEach-Object {
            $sizeMB = [math]::Round($_.Length/1MB, 2)
            Write-Host "  $($_.Name) - $sizeMB MB" -ForegroundColor White
        }
        
        Write-Host ""
        Write-Host "To install on device, run: .\Android-Deploy.ps1 -Action install" -ForegroundColor Yellow
    }
    
    'build-aab' {
        Write-Host "Building App Bundle for Play Store..." -ForegroundColor Yellow
        Write-Host ""
        
        # Clean previous builds
        Write-Host "Cleaning previous builds..." -ForegroundColor Gray
        flutter clean
        flutter pub get
        
        Write-Host ""
        Write-Host "Building signed App Bundle..." -ForegroundColor Yellow
        flutter build appbundle --release
        
        Write-Host ""
        Write-Host "✓ Build Complete!" -ForegroundColor Green
        Write-Host ""
        Write-Host "App Bundle location:" -ForegroundColor Cyan
        $aabFile = Get-ChildItem "build\app\outputs\bundle\release\app-release.aab"
        if ($aabFile) {
            $sizeMB = [math]::Round($aabFile.Length/1MB, 2)
            Write-Host "  $($aabFile.FullName)" -ForegroundColor White
            Write-Host "  Size: $sizeMB MB" -ForegroundColor White
        }
        
        Write-Host ""
        Write-Host "This AAB file is ready for Play Store upload!" -ForegroundColor Green
        Write-Host "Upload at: https://play.google.com/console" -ForegroundColor Yellow
    }
    
    'install' {
        Write-Host "Installing app on connected device..." -ForegroundColor Yellow
        Write-Host ""
        
        # Check if APK exists
        $apkFile = Get-ChildItem "build\app\outputs\flutter-apk\app-arm64-v8a-release.apk" -ErrorAction SilentlyContinue
        if (-not $apkFile) {
            $apkFile = Get-ChildItem "build\app\outputs\flutter-apk\app-release.apk" -ErrorAction SilentlyContinue
        }
        
        if ($apkFile) {
            Write-Host "Installing: $($apkFile.Name)" -ForegroundColor Gray
            adb install -r $apkFile.FullName
            
            if ($LASTEXITCODE -eq 0) {
                Write-Host ""
                Write-Host "✓ App installed successfully!" -ForegroundColor Green
                Write-Host "Open Suham.AI on your device to test" -ForegroundColor Yellow
            } else {
                Write-Host ""
                Write-Host "✗ Installation failed" -ForegroundColor Red
                Write-Host "Try: .\Android-Deploy.ps1 -Action uninstall" -ForegroundColor Yellow
                Write-Host "Then: .\Android-Deploy.ps1 -Action install" -ForegroundColor Yellow
            }
        } else {
            Write-Host "✗ No APK found. Build first with:" -ForegroundColor Red
            Write-Host "  .\Android-Deploy.ps1 -Action build-apk" -ForegroundColor Yellow
        }
    }
    
    'uninstall' {
        Write-Host "Uninstalling app from device..." -ForegroundColor Yellow
        adb uninstall $PackageName
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host "✓ App uninstalled successfully" -ForegroundColor Green
        } else {
            Write-Host "✗ App not found or couldn't uninstall" -ForegroundColor Red
        }
    }
    
    'clean' {
        Write-Host "Cleaning build artifacts..." -ForegroundColor Yellow
        flutter clean
        
        Write-Host ""
        Write-Host "✓ Clean complete!" -ForegroundColor Green
        Write-Host "Run 'flutter pub get' to restore dependencies" -ForegroundColor Gray
    }
}

Write-Host ""
Write-Host "Available commands:" -ForegroundColor Cyan
Write-Host "  check-device  - Check connected Android devices" -ForegroundColor White
Write-Host "  run-debug     - Run app on device (debug mode with hot reload)" -ForegroundColor White
Write-Host "  run-release   - Run app on device (release mode, production-like)" -ForegroundColor White
Write-Host "  build-apk     - Build signed APK for distribution" -ForegroundColor White
Write-Host "  build-aab     - Build App Bundle for Play Store" -ForegroundColor White
Write-Host "  install       - Install APK on connected device" -ForegroundColor White
Write-Host "  uninstall     - Uninstall app from device" -ForegroundColor White
Write-Host "  clean         - Clean build artifacts" -ForegroundColor White
Write-Host ""
