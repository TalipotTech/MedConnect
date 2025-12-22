# Android Deployment - Quick Start Checklist

## 🎯 Testing on Your Phone (Right Now!)

### Step 1: Enable Developer Mode on Android
1. Open **Settings** → **About Phone**
2. Tap **Build Number** 7 times
3. Go to **Developer Options**
4. Enable **USB Debugging**
5. Enable **Install via USB**

### Step 2: Connect & Run
```powershell
# In PowerShell, navigate to project root
cd "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect"

# Check if device is connected
.\Android-Deploy.ps1 -Action check-device

# Run app on your phone (with hot reload)
.\Android-Deploy.ps1 -Action run-debug

# Or use Flutter directly
cd medconnect_app
flutter run
```

**That's it!** The app will launch on your phone.

---

## 📦 Building for Distribution

### Build Release APK (for testing/direct install)
```powershell
.\Android-Deploy.ps1 -Action build-apk
```
Output: `medconnect_app\build\app\outputs\flutter-apk\app-arm64-v8a-release.apk`

### Build App Bundle (for Play Store)
```powershell
.\Android-Deploy.ps1 -Action build-aab
```
Output: `medconnect_app\build\app\outputs\bundle\release\app-release.aab`

---

## 🚀 Play Store Submission Checklist

### Before You Start
- [ ] Create Google Play Console account ($25 one-time fee)
- [ ] Build App Bundle: `.\Android-Deploy.ps1 -Action build-aab`

### Required Assets
- [ ] **App Icon**: 512x512 PNG (from IconsWithPerson folder)
- [ ] **Feature Graphic**: 1024x500 PNG
- [ ] **Screenshots**: At least 2 (recommended 8)
- [ ] **Short Description**: 80 characters
- [ ] **Full Description**: Written and reviewed
- [ ] **Privacy Policy**: Hosted on website with URL

### Play Console Setup
1. [ ] Create app at https://play.google.com/console
2. [ ] Complete Store Listing
   - [ ] Title: Suham.AI
   - [ ] Short & full descriptions
   - [ ] Upload icon, feature graphic, screenshots
   - [ ] Category: Medical
   - [ ] Email: Your support email
3. [ ] Complete App Content
   - [ ] Privacy policy URL
   - [ ] Content ratings (IARC questionnaire)
   - [ ] Target audience
   - [ ] Data safety form
4. [ ] Upload App Bundle
   - [ ] Create production release
   - [ ] Upload `app-release.aab`
   - [ ] Add release notes
5. [ ] Set Countries & Pricing
   - [ ] Select distribution countries
   - [ ] Set pricing (Free/Paid)
6. [ ] Review & Submit
   - [ ] Complete all required sections
   - [ ] Submit for review

### Expected Timeline
- Review time: 1-7 days (can be up to 2 weeks)
- You'll receive email updates on status

---

## 🔧 Common Commands

```powershell
# Check connected devices
.\Android-Deploy.ps1 -Action check-device

# Run on device (debug - with hot reload)
.\Android-Deploy.ps1 -Action run-debug

# Run on device (release - production speed)
.\Android-Deploy.ps1 -Action run-release

# Build APK for testing
.\Android-Deploy.ps1 -Action build-apk

# Build AAB for Play Store
.\Android-Deploy.ps1 -Action build-aab

# Install APK on device
.\Android-Deploy.ps1 -Action install

# Uninstall from device
.\Android-Deploy.ps1 -Action uninstall

# Clean build files
.\Android-Deploy.ps1 -Action clean
```

---

## 🆘 Quick Troubleshooting

### Device not detected?
```powershell
adb kill-server
adb start-server
.\Android-Deploy.ps1 -Action check-device
```

### App won't install?
```powershell
.\Android-Deploy.ps1 -Action uninstall
.\Android-Deploy.ps1 -Action install
```

### Build fails?
```powershell
cd medconnect_app
flutter clean
flutter pub get
flutter build apk --release
```

---

## 📱 Your App Details

- **Package Name**: com.suhamai.healthcare
- **App Name**: Suham.AI
- **Version**: 1.0.0-preview (Build 1)
- **Signing**: ✅ Configured with release keystore

---

## 📚 Full Documentation

For detailed information, see: [ANDROID_DEPLOYMENT_GUIDE.md](ANDROID_DEPLOYMENT_GUIDE.md)

---

**Ready to test on your device?**

```powershell
.\Android-Deploy.ps1 -Action run-debug
```

**Ready for Play Store?**

```powershell
.\Android-Deploy.ps1 -Action build-aab
```

Then upload the `.aab` file to Play Console! 🎉
