# Suham.AI - Quick Deployment Reference

## 🚀 Quick Commands

### Play Store Build

```powershell
# Build Android App Bundle (AAB) for Play Store
cd medconnect_app
flutter clean
flutter pub get
flutter build appbundle --release

# Output: build/app/outputs/bundle/release/app-release.aab
```

### APK Build (Testing)

```powershell
# Build APK for manual testing/distribution
flutter build apk --release --split-per-abi

# Outputs (in build/app/outputs/flutter-apk/):
# - app-armeabi-v7a-release.apk (32-bit ARM)
# - app-arm64-v8a-release.apk (64-bit ARM)
# - app-x86_64-release.apk (Intel)
```

### GCP Cloud Run Deployment

```powershell
# Quick deploy backend API
cd MedConnect.API
gcloud run deploy suhamai-api \
  --source . \
  --region us-central1 \
  --allow-unauthenticated \
  --memory 2Gi
```

### Firebase Web Deployment

```powershell
# Build and deploy Flutter web
cd medconnect_app
flutter build web --release
firebase deploy --only hosting
```

---

## 📋 Pre-Deployment Checklist

### ✅ Branding Complete

- [x] App renamed to Suham.AI
- [x] Package name: com.suhamai.healthcare
- [x] Brand colors updated (Medical Blue #0EA5E9, AI Purple #8B5CF6)
- [x] Icons replaced with Suham.AI branding
- [x] Web manifest updated
- [x] Android configuration updated

### 🔑 Required Before Play Store

1. **Create Release Keystore**
   ```powershell
   keytool -genkey -v -keystore android\app\keystore\suhamai-release.keystore \
     -alias suhamai-key-alias -keyalg RSA -keysize 2048 -validity 10000
   ```

2. **Configure key.properties**
   - Create `android/key.properties`
   - Add keystore credentials
   - Update `build.gradle.kts` with signing config

3. **Prepare Store Assets**
   - App icon (512×512): `android-playstore-512.png` ✅
   - Screenshots (2-8): Need to capture
   - Feature graphic (1024×500): Use `logo-horizontal-1440x360.png`
   - Privacy policy URL: Need to create

### ☁️ Required Before GCP

1. **GCP Project Setup**
   ```powershell
   gcloud auth login
   gcloud config set project suhamai-production
   ```

2. **Enable APIs**
   ```powershell
   gcloud services enable run.googleapis.com sqladmin.googleapis.com \
     storage.googleapis.com aiplatform.googleapis.com
   ```

3. **Configure Secrets**
   - Database passwords
   - MongoDB connection string
   - GCP service account key
   - API keys

---

## 🎨 Brand Assets Location

All Suham.AI brand assets are in:
```
IconsWithPerson/Suham.AI-Brand-Assets/suhamai-logos/
├── png/
│   ├── android-playstore-512.png
│   ├── android-xxxhdpi-192.png (already applied)
│   ├── ios-appstore-1024.png
│   ├── pwa-512.png (already applied)
│   └── ... (all densities)
└── svg/ (vector versions)
```

### Brand Colors

| Color | Hex | RGB | Usage |
|-------|-----|-----|-------|
| Medical Blue | `#0EA5E9` | rgb(14, 165, 233) | Primary |
| AI Purple | `#8B5CF6` | rgb(139, 92, 246) | Secondary |
| Health Teal | `#14B8A6` | rgb(20, 184, 166) | Accent/Success |
| Cyan Accent | `#22D3EE` | rgb(34, 211, 238) | Highlights |

---

## 📱 App Information

**App Name**: Suham.AI  
**Package Name**: com.suhamai.healthcare  
**Version**: 1.0.0+1  
**Description**: AI-Powered Healthcare Platform  
**Tagline**: "I'm Cured. I'm OK." (सुहम - Main Theek Hoon)

---

## 🌐 Deployment URLs (After Setup)

- **API**: https://suhamai-api-[hash]-uc.a.run.app (Cloud Run)
- **Web**: https://[project-id].web.app (Firebase)
- **Play Store**: https://play.google.com/store/apps/details?id=com.suhamai.healthcare

---

## 🔧 Build Configurations

### Android Build Variants

```kotlin
// build.gradle.kts
buildTypes {
    release {
        isMinifyEnabled = true
        isShrinkResources = true
        signingConfig = signingConfigs.getByName("release")
    }
    debug {
        applicationIdSuffix = ".debug"
        versionNameSuffix = "-debug"
    }
}
```

### Flutter Build Modes

| Mode | Command | Use Case |
|------|---------|----------|
| Debug | `flutter run` | Development with hot reload |
| Profile | `flutter run --profile` | Performance testing |
| Release | `flutter build apk --release` | Production builds |

---

## 📊 Size Optimization

### Current Build Sizes

- **Web**: ~2.5 MB (gzipped)
- **Android AAB**: ~15-20 MB
- **APK (arm64)**: ~18-25 MB

### Optimization Tips

1. **Enable obfuscation**
   ```powershell
   flutter build apk --release --obfuscate --split-debug-info=build/debug-info
   ```

2. **Analyze bundle size**
   ```powershell
   flutter build appbundle --release --analyze-size
   ```

3. **Remove unused resources**
   - Enable `shrinkResources` in build.gradle
   - Use vector assets (SVG) where possible
   - Compress images

---

## 🧪 Testing Checklist

### Before Deployment

- [ ] All unit tests pass
- [ ] Integration tests pass
- [ ] Manual UI testing complete
- [ ] Cross-device testing (phones, tablets)
- [ ] Network conditions testing (slow 3G, offline)
- [ ] Security audit
- [ ] Performance profiling
- [ ] Memory leak detection

### Test Commands

```powershell
# Run Flutter tests
flutter test

# Run with coverage
flutter test --coverage

# Widget tests
flutter test test/widget_test.dart

# Integration tests
flutter drive --target=test_driver/app.dart
```

---

## 🔒 Security Notes

### Important Files to Keep Secret

- `android/key.properties`
- `android/app/keystore/suhamai-release.keystore`
- `medconnect-sa-key.json`
- `.env.production`

### Add to .gitignore

```gitignore
# Android signing
android/key.properties
android/app/keystore/
*.jks
*.keystore

# GCP credentials
*-sa-key.json
.env.production

# Secrets
secrets/
```

---

## 💡 Quick Tips

### Speed Up Builds

```powershell
# Use cached builds
flutter build apk --release --cached-shader-sksl

# Skip unnecessary steps
flutter build web --release --no-tree-shake-icons
```

### Debug Release Builds

```powershell
# Build debug version with release optimizations
flutter build apk --profile

# Install and run
adb install build/app/outputs/flutter-apk/app-profile.apk
adb logcat
```

### Clean Build Issues

```powershell
# Full clean
flutter clean
cd android && ./gradlew clean && cd ..
rm -rf build/
flutter pub get
flutter build apk --release
```

---

## 📞 Support & Resources

- **Documentation**: See DEPLOYMENT_GUIDE.md for detailed instructions
- **Brand Guide**: IconsWithPerson/Suham.AI-Brand-Assets/suhamai-logos/BRAND-GUIDE.md
- **Flutter Docs**: https://docs.flutter.dev/deployment
- **Play Console**: https://play.google.com/console
- **GCP Console**: https://console.cloud.google.com

---

**Ready to Deploy?** Follow the complete guide in [DEPLOYMENT_GUIDE.md](DEPLOYMENT_GUIDE.md)
