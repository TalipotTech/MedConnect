# Android Deployment Guide - Suham.AI

This guide covers both **Play Store deployment** and **local device testing** for the Suham.AI mobile app.

## Table of Contents
1. [Testing on Physical Device](#testing-on-physical-device)
2. [Building Release APK](#building-release-apk)
3. [Building App Bundle (AAB) for Play Store](#building-app-bundle-for-play-store)
4. [Play Store Submission](#play-store-submission)
5. [Troubleshooting](#troubleshooting)

---

## Testing on Physical Device

### Prerequisites
- Android device with **Developer Mode** enabled
- USB cable
- ADB (Android Debug Bridge) installed (comes with Android SDK)

### Step 1: Enable Developer Mode on Your Android Device

1. Open **Settings** on your Android device
2. Scroll to **About Phone** (or **About Device**)
3. Find **Build Number** and tap it **7 times**
4. You'll see a message: "You are now a developer!"

### Step 2: Enable USB Debugging

1. Go back to **Settings**
2. Find **Developer Options** (usually under System > Advanced)
3. Enable **USB Debugging**
4. Enable **Install via USB** (if available)

### Step 3: Connect Device to Computer

1. Connect your Android device via USB cable
2. On your device, you'll see a prompt to **Allow USB Debugging** - tap **OK**
3. Select **File Transfer** or **MTP** mode when prompted

### Step 4: Verify Device Connection

Open PowerShell in the project root and run:

```powershell
cd "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\medconnect_app"

# Check if device is connected
flutter devices
```

You should see your device listed with a model name/number.

### Step 5: Run App on Device

```powershell
# Run in debug mode (fast, with hot reload)
flutter run

# Or specify the device if you have multiple
flutter run -d <device-id>

# Run in profile mode (better performance testing)
flutter run --profile

# Run in release mode on device (production-like)
flutter run --release
```

### Step 6: Install APK Directly

If you want to install a debug APK:

```powershell
# Build debug APK
flutter build apk --debug

# Install to connected device
flutter install
```

The APK will be at: `build\app\outputs\flutter-apk\app-debug.apk`

---

## Building Release APK

### What is an APK?
APK is the standard Android app package. Good for:
- Direct distribution
- Testing
- Publishing on third-party stores
- Side-loading

### Build Release APK

```powershell
cd "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\medconnect_app"

# Build release APK (optimized, signed)
flutter build apk --release

# Build split APKs per ABI (smaller file sizes)
flutter build apk --split-per-abi
```

**Output locations:**
- Single APK: `build\app\outputs\flutter-apk\app-release.apk`
- Split APKs:
  - `app-armeabi-v7a-release.apk` (32-bit ARM)
  - `app-arm64-v8a-release.apk` (64-bit ARM - most modern devices)
  - `app-x86_64-release.apk` (64-bit x86 - emulators/tablets)

### Install Release APK on Device

```powershell
# Install the release APK
adb install build\app\outputs\flutter-apk\app-release.apk

# Or if split APKs
adb install build\app\outputs\flutter-apk\app-arm64-v8a-release.apk
```

---

## Building App Bundle (AAB) for Play Store

### What is an AAB?
Android App Bundle is the **recommended format** for Play Store. It allows Google Play to:
- Generate optimized APKs for each device
- Reduce download sizes
- Support on-demand features

### Build App Bundle

```powershell
cd "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\medconnect_app"

# Build release App Bundle (signed)
flutter build appbundle --release
```

**Output:** `build\app\outputs\bundle\release\app-release.aab`

### Verify the Bundle

```powershell
# Check the bundle size
Get-ChildItem "build\app\outputs\bundle\release\app-release.aab" | Format-Table Name, @{Name="Size(MB)";Expression={[math]::Round($_.Length/1MB, 2)}}
```

---

## Play Store Submission

### Prerequisites

1. **Google Play Console Account**
   - Sign up at: https://play.google.com/console
   - Pay one-time registration fee ($25 USD)

2. **App Assets Ready**
   - High-res icon (512x512 PNG)
   - Feature graphic (1024x500 PNG)
   - Screenshots (at least 2, recommended 8)
   - App description
   - Privacy policy URL

### Step-by-Step Submission

#### 1. Create New App in Play Console

1. Go to [Google Play Console](https://play.google.com/console)
2. Click **Create app**
3. Fill in:
   - **App name:** Suham.AI
   - **Default language:** English (United States)
   - **App or game:** App
   - **Free or paid:** Free (or Paid)
4. Accept declarations and click **Create app**

#### 2. Set Up Store Listing

Navigate to **Store presence > Main store listing**:

**Required Fields:**
- **App name:** Suham.AI
- **Short description:** (80 characters max)
  ```
  AI-powered healthcare platform for virtual consultations and medical records
  ```
- **Full description:** (4000 characters max)
  ```
  Suham.AI - AI-Powered Healthcare Platform

  Transform your healthcare experience with Suham.AI, an innovative AI-powered 
  platform that brings quality healthcare to your fingertips.

  KEY FEATURES:
  • Virtual Consultations: Connect with healthcare providers through video calls
  • AI Medical Assistant: Get instant health insights powered by advanced AI
  • Document Management: Securely store and manage medical records
  • Prescription OCR: Scan and digitize prescriptions automatically
  • Health Tracking: Monitor your health metrics and vital signs
  • Secure & Private: HIPAA-compliant security for your health data

  WHY SUHAM.AI?
  - 24/7 Access to healthcare services
  - AI-powered health recommendations
  - Seamless consultation booking
  - Digital medical records at your fingertips
  - Prescription management made easy

  Download Suham.AI today and take control of your health journey!
  ```

- **App icon:** 512x512 PNG (upload from your `IconsWithPerson` folder)
- **Feature graphic:** 1024x500 PNG
- **Screenshots:** At least 2 phone screenshots
  - Recommendation: 8 screenshots showing key features
  - Dimensions: 16:9 or 9:16 aspect ratio

**Additional Information:**
- **App category:** Medical
- **Tags:** Health & Fitness, Medical, Telemedicine
- **Email:** support@suhamai.com (or your support email)
- **Privacy policy URL:** (Required - host on your website)

#### 3. Configure App Content

Navigate to **Policy > App content**:

1. **Privacy Policy:** Provide URL to your privacy policy
2. **App access:** Explain if special access is needed for testing
3. **Ads:** Declare if your app contains ads (No)
4. **Content ratings:** Complete the questionnaire
   - Select IARC questionnaire
   - Answer questions about content
5. **Target audience:** Select age groups
6. **News apps:** Not a news app
7. **COVID-19 contact tracing:** Not applicable
8. **Data safety:** Complete data safety form
   - Declare what data you collect
   - How it's used and shared
   - Security practices

#### 4. Set Up Production Track

Navigate to **Release > Production**:

1. Click **Create new release**
2. **Upload app bundle:** Upload `app-release.aab`
3. **Release name:** 1.0.0-preview (1)
4. **Release notes:**
   ```
   Initial release of Suham.AI

   Features:
   • Virtual healthcare consultations
   • AI-powered medical assistant
   • Secure document management
   • Prescription scanning with OCR
   • Health tracking and monitoring
   • User-friendly interface
   ```

5. Review and **Save**

#### 5. Choose Countries/Regions

1. Navigate to **Production > Countries/regions**
2. Select countries where you want to distribute
3. **Save**

#### 6. Pricing & Distribution

1. Navigate to **Monetize > Pricing**
2. Select **Free** (or set price)
3. Confirm distribution agreements
4. **Save**

#### 7. Review and Publish

1. Complete all required sections (marked with checkmarks)
2. Navigate to **Publishing overview**
3. Review all sections - they should have green checkmarks
4. Click **Send for review**

### Review Process

- **Initial review:** 1-7 days (sometimes up to 2 weeks)
- **Status updates:** You'll receive emails
- **Common reasons for rejection:**
  - Missing privacy policy
  - Incomplete data safety section
  - App crashes on testing devices
  - Misleading screenshots or description

### After Approval

Once approved:
- App goes live on Play Store
- Users can search and download
- Track metrics in Play Console
- Respond to user reviews

---

## Quick Reference Commands

### Device Testing
```powershell
# Check devices
flutter devices

# Run on device (debug)
flutter run

# Run on device (release mode)
flutter run --release

# Install debug APK
flutter install
```

### Build Commands
```powershell
# Debug APK
flutter build apk --debug

# Release APK
flutter build apk --release

# Release APK (split by ABI)
flutter build apk --split-per-abi

# Release App Bundle (Play Store)
flutter build appbundle --release
```

### Device Installation
```powershell
# Install APK to device
adb install path\to\app-release.apk

# Uninstall from device
adb uninstall com.suhamai.healthcare

# Check installed version
adb shell dumpsys package com.suhamai.healthcare | Select-String "versionName"
```

---

## Troubleshooting

### Device Not Detected

**Problem:** `flutter devices` doesn't show your device

**Solutions:**
1. Check USB cable (try a different cable)
2. Enable USB Debugging in Developer Options
3. Try different USB port on computer
4. Restart ADB:
   ```powershell
   adb kill-server
   adb start-server
   flutter devices
   ```
5. Install/update device drivers (Windows)
6. On device: Revoke USB debugging authorizations, then reconnect

### App Won't Install on Device

**Problem:** Installation failed or permission denied

**Solutions:**
1. Uninstall existing version:
   ```powershell
   adb uninstall com.suhamai.healthcare
   ```
2. Enable "Install via USB" in Developer Options
3. Check available storage on device
4. Ensure device API level meets `minSdk` (check build.gradle.kts)

### Build Fails

**Problem:** Build errors during `flutter build`

**Solutions:**
1. Clean build:
   ```powershell
   flutter clean
   flutter pub get
   flutter build apk --release
   ```
2. Check keystore configuration in `key.properties`
3. Verify `build.gradle.kts` signing config
4. Update Flutter:
   ```powershell
   flutter upgrade
   ```

### Keystore Issues

**Problem:** Keystore not found or wrong password

**Solutions:**
1. Verify `key.properties` file exists in `android/` folder
2. Check paths in `key.properties` are correct
3. Verify passwords match keystore
4. If keystore is lost, you'll need to create a new one (can't update existing app)

### Play Store Rejection

**Problem:** App rejected during review

**Common fixes:**
1. Add privacy policy URL
2. Complete data safety section thoroughly
3. Ensure app doesn't crash on startup
4. Provide test credentials if login required
5. Accurate screenshots matching app functionality
6. Clear description without misleading claims

### App Size Too Large

**Problem:** APK/AAB over 100MB

**Solutions:**
1. Use App Bundle instead of APK
2. Enable code shrinking (already enabled in config)
3. Compress images and assets
4. Remove unused dependencies
5. Use split APKs:
   ```powershell
   flutter build apk --split-per-abi
   ```

### Camera/Permissions Not Working

**Problem:** Camera or other permissions fail on device

**Solutions:**
1. Add permissions to AndroidManifest.xml:
   ```xml
   <uses-permission android:name="android.permission.CAMERA" />
   <uses-permission android:name="android.permission.INTERNET" />
   <uses-permission android:name="android.permission.ACCESS_FINE_LOCATION" />
   ```
2. Request runtime permissions in app
3. Check device settings - manually grant permissions
4. For Android 13+, ensure photo picker permissions

---

## Current Configuration

Your app is already configured with:

✅ **Release signing** configured
✅ **Keystore** present: `suhamai-release.keystore`
✅ **App ID:** com.suhamai.healthcare
✅ **Version:** 1.0.0-preview+1
✅ **App Name:** Suham.AI
✅ **Code shrinking & optimization** enabled

**Ready to build for Play Store!**

---

## Next Steps

1. **For immediate device testing:**
   ```powershell
   cd "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\medconnect_app"
   flutter run
   ```

2. **For Play Store preparation:**
   ```powershell
   # Build App Bundle
   flutter build appbundle --release
   
   # Output: build\app\outputs\bundle\release\app-release.aab
   ```

3. **Create Play Console account** (if not done)
4. **Prepare marketing assets** (icon, screenshots, descriptions)
5. **Host privacy policy** on your website
6. **Submit to Play Store** following steps above

---

## Support

For issues or questions:
- Flutter Documentation: https://docs.flutter.dev/deployment/android
- Play Console Help: https://support.google.com/googleplay/android-developer
- Suham.AI Team: [Your support contact]

**Last Updated:** December 20, 2025
