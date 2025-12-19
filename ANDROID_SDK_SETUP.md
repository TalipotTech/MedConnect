# Android SDK Setup Guide for Suham.AI

## Quick Setup for Android APK Building

### Option 1: Install Android Studio (Recommended)

1. **Download Android Studio**
   ```
   https://developer.android.com/studio
   ```

2. **Install Android Studio**
   - Run the installer
   - Choose "Standard" installation
   - Let it download Android SDK automatically

3. **Configure Flutter**
   ```powershell
   flutter doctor --android-licenses
   # Accept all licenses by typing 'y'
   ```

4. **Verify Setup**
   ```powershell
   flutter doctor -v
   # Should show Android toolchain with checkmark
   ```

### Option 2: Command Line Tools Only (Faster)

1. **Download Android Command Line Tools**
   ```
   https://developer.android.com/studio#command-tools
   ```

2. **Extract to Directory**
   ```powershell
   # Extract to: C:\Android\cmdline-tools
   ```

3. **Set Environment Variables**
   ```powershell
   # Set ANDROID_HOME
   [System.Environment]::SetEnvironmentVariable('ANDROID_HOME', 'C:\Android', 'User')
   
   # Add to PATH
   $currentPath = [System.Environment]::GetEnvironmentVariable('Path', 'User')
   $newPath = "$currentPath;C:\Android\cmdline-tools\latest\bin;C:\Android\platform-tools"
   [System.Environment]::SetEnvironmentVariable('Path', $newPath, 'User')
   
   # Reload environment
   $env:ANDROID_HOME = 'C:\Android'
   ```

4. **Install Required SDK Components**
   ```powershell
   # Open new terminal after setting env variables
   sdkmanager "platform-tools" "platforms;android-33" "build-tools;33.0.0"
   ```

5. **Accept Licenses**
   ```powershell
   flutter doctor --android-licenses
   ```

### After Setup: Build Android APK

```powershell
# Navigate to Flutter app directory
cd "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\medconnect_app"

# Build release APK (split per ABI for smaller files)
flutter build apk --release --split-per-abi

# Output files will be in:
# build\app\outputs\flutter-apk\app-arm64-v8a-release.apk (Primary - 64-bit)
# build\app\outputs\flutter-apk\app-armeabi-v7a-release.apk (32-bit)
# build\app\outputs\flutter-apk\app-x86_64-release.apk (Emulators)
```

### Build Android App Bundle (AAB) for Play Store

```powershell
# Build AAB (required for Play Store upload)
flutter build appbundle --release

# Output file will be in:
# build\app\outputs\bundle\release\app-release.aab
```

---

## Current Status

✅ **Signing Key**: Generated and configured  
✅ **Build Configuration**: Updated with release signing  
❌ **Android SDK**: Not yet configured  
✅ **Keystore**: Secured in `android/app/keystore/`

---

## Alternative: Use GitHub Actions for Building

If you don't want to install Android SDK locally, you can set up GitHub Actions:

### .github/workflows/build-android.yml

```yaml
name: Build Android Release

on:
  push:
    branches: [main]
  workflow_dispatch:

jobs:
  build:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      
      - name: Setup Java
        uses: actions/setup-java@v3
        with:
          distribution: 'zulu'
          java-version: '17'
      
      - name: Setup Flutter
        uses: subosito/flutter-action@v2
        with:
          flutter-version: '3.38.5'
          channel: 'stable'
      
      - name: Get dependencies
        run: |
          cd medconnect_app
          flutter pub get
      
      - name: Decode keystore
        run: |
          echo "${{ secrets.KEYSTORE_BASE64 }}" | base64 --decode > medconnect_app/android/app/keystore/suhamai-release.keystore
      
      - name: Create key.properties
        run: |
          cat > medconnect_app/android/key.properties << EOF
          storePassword=${{ secrets.KEYSTORE_PASSWORD }}
          keyPassword=${{ secrets.KEY_PASSWORD }}
          keyAlias=${{ secrets.KEY_ALIAS }}
          storeFile=keystore/suhamai-release.keystore
          EOF
      
      - name: Build APK
        run: |
          cd medconnect_app
          flutter build apk --release --split-per-abi
      
      - name: Build AAB
        run: |
          cd medconnect_app
          flutter build appbundle --release
      
      - name: Upload artifacts
        uses: actions/upload-artifact@v3
        with:
          name: release-builds
          path: |
            medconnect_app/build/app/outputs/flutter-apk/*.apk
            medconnect_app/build/app/outputs/bundle/release/*.aab
```

### Required GitHub Secrets

```powershell
# Encode keystore to base64
$keystorePath = "android\app\keystore\suhamai-release.keystore"
$bytes = [System.IO.File]::ReadAllBytes($keystorePath)
$base64 = [System.Convert]::ToBase64String($bytes)
Write-Output $base64
# Add this as KEYSTORE_BASE64 secret in GitHub

# Add other secrets:
# KEYSTORE_PASSWORD: SuhAm@i2024Release!
# KEY_PASSWORD: SuhAm@i2024Release!
# KEY_ALIAS: suhamai-key-alias
```

---

## Troubleshooting

### Issue: "Android SDK not found"

**Solution**:
```powershell
# Check ANDROID_HOME
echo $env:ANDROID_HOME

# If not set, configure it:
[System.Environment]::SetEnvironmentVariable('ANDROID_HOME', 'C:\Users\YourName\AppData\Local\Android\Sdk', 'User')

# Restart terminal
```

### Issue: "sdkmanager not found"

**Solution**:
```powershell
# Check if cmdline-tools are in correct location
# Should be: %ANDROID_HOME%\cmdline-tools\latest\bin\sdkmanager.bat

# If in 'tools' folder, move to 'latest':
Move-Item "C:\Android\cmdline-tools\tools" "C:\Android\cmdline-tools\latest"
```

### Issue: "License not accepted"

**Solution**:
```powershell
flutter doctor --android-licenses
# Type 'y' to accept all licenses
```

---

## Quick Testing After Build

```powershell
# Install APK on connected device/emulator
adb install build\app\outputs\flutter-apk\app-arm64-v8a-release.apk

# Or drag and drop APK onto emulator
```

---

**Document Created**: December 18, 2025  
**For Project**: Suham.AI - AI-Powered Healthcare Platform
