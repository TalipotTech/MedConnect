# Test App on Your Android Phone - Simple Guide

## 🚀 Fastest Way to Test

### Step 1: Enable Developer Mode (One-Time Setup)

On your Android phone:
1. Go to **Settings** → **About Phone**
2. Find **Build Number** (might be under Software Information)
3. Tap **Build Number** 7 times rapidly
4. You'll see "You are now a developer!"

### Step 2: Enable USB Debugging

1. Go back to **Settings**
2. Find **Developer Options** (usually under System or Advanced)
3. Turn on **USB Debugging**
4. Turn on **Install via USB** (if available)

### Step 3: Connect Phone to Computer

1. Connect your phone with a USB cable
2. On your phone, you'll see a popup: **"Allow USB debugging?"**
3. Tap **Allow** (or **Always allow from this computer**)
4. Choose **File Transfer** mode when prompted

### Step 4: Run the App

Open PowerShell and run:

```powershell
cd "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\medconnect_app"

flutter run
```

**That's it!** The app will install and launch on your phone! 🎉

---

## Using the Deployment Script

I've created a helper script for you:

```powershell
cd "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect"

# Check if your phone is connected
.\Android-Deploy.ps1 -Action check-device

# Run app on your phone
.\Android-Deploy.ps1 -Action run-debug
```

---

## 📱 Testing Modes

### Debug Mode (Development)
- **Hot reload** - see changes instantly
- Debugging tools enabled
- Slower performance

```powershell
flutter run
# or
.\Android-Deploy.ps1 -Action run-debug
```

### Release Mode (Production Testing)
- No hot reload
- Production performance
- Optimized and fast

```powershell
flutter run --release
# or
.\Android-Deploy.ps1 -Action run-release
```

---

## 📦 Build APK for Manual Install

If you want to share the APK with others:

```powershell
cd "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect"

.\Android-Deploy.ps1 -Action build-apk
```

The APK will be at:
```
medconnect_app\build\app\outputs\flutter-apk\app-arm64-v8a-release.apk
```

You can:
- Transfer it to any Android phone
- Share via email/cloud
- Install by opening the APK file on the phone

---

## ❓ Troubleshooting

### Phone Not Detected?

```powershell
# Check if Flutter sees your device
flutter devices
```

**If no device shown:**
1. Check USB cable (try a different cable)
2. Make sure USB Debugging is enabled
3. Check the USB mode on phone (should be File Transfer)
4. Try a different USB port on computer
5. On phone: Revoke USB debugging authorizations and reconnect

**Still not working?**
```powershell
# If you have ADB installed
adb kill-server
adb start-server
flutter devices
```

### App Won't Install?

```powershell
# Uninstall old version first
flutter install --uninstall-only
# Then run again
flutter run
```

### Build Errors?

```powershell
cd medconnect_app
flutter clean
flutter pub get
flutter run
```

---

## 🎮 Using the App on Your Phone

Once running:
- App behaves like a normal Android app
- Can press Home button (app runs in background)
- Can use back button to navigate
- All phone features work (camera, location, etc.)
- Hot reload works - press `r` in PowerShell to reload

### Hot Reload Commands (Debug Mode)

While app is running in PowerShell:
- **`r`** - Hot reload (reload code changes)
- **`R`** - Hot restart (full restart)
- **`h`** - Show help
- **`q`** - Quit and close app

---

## 📊 Checking App Performance

### Monitor Performance
```powershell
flutter run --profile
```

This shows:
- Frame rates (FPS)
- Memory usage
- Performance metrics

### Take Screenshots
```powershell
# While app is running, in another PowerShell window
flutter screenshot
```

---

## 🔄 Quick Testing Workflow

### 1. Start Development
```powershell
cd medconnect_app
flutter run
```

### 2. Make Code Changes
- Edit files in VS Code
- Press `r` in PowerShell to hot reload
- See changes instantly on phone

### 3. Test Release Version
```powershell
flutter run --release
```

### 4. Build for Sharing
```powershell
flutter build apk --release
```

---

## 📋 Pre-Testing Checklist

Before testing on phone:
- [ ] Phone charged (at least 50%)
- [ ] USB Debugging enabled
- [ ] USB cable connected
- [ ] Allow USB debugging popup accepted
- [ ] Flutter devices shows your phone

Ready to go! Run: `flutter run`

---

## 🎯 Common Use Cases

### Quick Test Changes
```powershell
flutter run
# Edit code
# Press 'r' to reload
```

### Test Production Performance
```powershell
flutter run --release
```

### Build for Someone Else
```powershell
.\Android-Deploy.ps1 -Action build-apk
# Share the APK file
```

### Prepare for Play Store
```powershell
.\Android-Deploy.ps1 -Action build-aab
# Upload to Play Console
```

---

## 🆘 Need Help?

### Check Flutter Setup
```powershell
flutter doctor -v
```

### Check Device Connection
```powershell
flutter devices
```

### Clean Everything and Restart
```powershell
flutter clean
flutter pub get
flutter run
```

---

## ✅ Success Indicators

You'll know it's working when:
1. PowerShell shows: "🔥  To hot restart (and rebuild state), press "R""
2. Your phone shows: Suham.AI app opens automatically
3. You can interact with the app
4. Pressing `r` in PowerShell updates the app on your phone

---

**Ready to test?**

```powershell
cd "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\medconnect_app"
flutter run
```

Enjoy testing Suham.AI on your phone! 📱✨
