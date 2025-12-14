# MedConnect Mobile App

Flutter mobile application for MedConnect - AI-Powered Medical Practice Management System.

## Features

- 📱 **Cross-Platform**: Single codebase for iOS and Android
- 🔐 **Authentication**: Secure login/register with JWT tokens
- 👨‍⚕️ **Doctor Module**: Patient management, consultations, prescriptions
- 📸 **Camera Integration**: Capture handwritten notes and prescriptions
- 🤖 **AI Processing**: Gemini AI-powered OCR for medical documents
- 💊 **Pharmacy Module**: View shared prescriptions, update status
- 🚚 **Delivery Module**: Track medicine deliveries in real-time
- 🌍 **Location Services**: Find nearby pharmacies and labs
- 🔔 **Real-time Notifications**: WebSocket-based live updates

## Tech Stack

- **Framework**: Flutter 3.0+
- **State Management**: Riverpod
- **Routing**: Go Router
- **Network**: Dio + Retrofit
- **Storage**: Shared Preferences + Secure Storage
- **Camera**: Camera plugin
- **Maps**: Google Maps Flutter

## Project Structure

```
lib/
├── config/                  # App configuration
│   ├── router.dart         # Navigation routes
│   └── theme.dart          # App theme
│
├── core/                    # Core utilities
│   ├── constants/          # API constants, app constants
│   └── network/            # API client, interceptors
│
├── data/                    # Data layer
│   ├── models/             # Data models
│   └── repositories/       # API repositories
│
└── presentation/            # UI layer
    ├── screens/            # App screens
    └── widgets/            # Reusable widgets
```

## Prerequisites

1. **Flutter SDK**: Install from https://flutter.dev/docs/get-started/install
2. **Android Studio** or **VS Code** with Flutter extensions
3. **Xcode** (for iOS development, macOS only)
4. **MedConnect Backend**: .NET Core API running on `http://localhost:5000`

## Installation

### 1. Clone the repository (if not already)

```bash
cd "e:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\medconnect_app"
```

### 2. Install dependencies

```bash
flutter pub get
```

### 3. Generate code (for JSON serialization)

```bash
flutter pub run build_runner build --delete-conflicting-outputs
```

### 4. Update API base URL

Open `lib/core/constants/api_constants.dart` and update:

```dart
static const String baseUrl = 'http://YOUR_BACKEND_IP:5000/api';
```

**Note**: 
- For Android Emulator: Use `http://10.0.2.2:5000/api`
- For iOS Simulator: Use `http://localhost:5000/api`
- For Physical Device: Use your computer's IP (e.g., `http://192.168.1.100:5000/api`)
- The .NET Core API uses `/api` prefix instead of `/api/v1`

### 5. Run the app

```bash
# Check connected devices
flutter devices

# Run on specific device
flutter run -d <device_id>

# Or simply
flutter run
```

## Configuration

### Android Setup

1. Open `android/app/build.gradle`
2. Update `minSdkVersion` to 21 or higher
3. Add permissions in `android/app/src/main/AndroidManifest.xml`:

```xml
<uses-permission android:name="android.permission.INTERNET" />
<uses-permission android:name="android.permission.CAMERA" />
<uses-permission android:name="android.permission.READ_EXTERNAL_STORAGE" />
<uses-permission android:name="android.permission.WRITE_EXTERNAL_STORAGE" />
<uses-permission android:name="android.permission.ACCESS_FINE_LOCATION" />
<uses-permission android:name="android.permission.ACCESS_COARSE_LOCATION" />
```

### iOS Setup

1. Open `ios/Podfile` and update platform to iOS 12.0+:

```ruby
platform :ios, '12.0'
```

2. Add permissions in `ios/Runner/Info.plist`:

```xml
<key>NSCameraUsageDescription</key>
<string>Camera is required for capturing consultation notes</string>
<key>NSPhotoLibraryUsageDescription</key>
<string>Photo library access for selecting images</string>
<key>NSLocationWhenInUseUsageDescription</key>
<string>Location is required for finding nearby pharmacies</string>
```

3. Run:

```bash
cd ios
pod install
cd ..
```

## Running on Different Platforms

### Android Emulator

```bash
# Start emulator first
flutter emulators --launch <emulator_id>

# Run app
flutter run
```

### iOS Simulator

```bash
# Open simulator
open -a Simulator

# Run app
flutter run
```

### Physical Device

1. **Android**: Enable USB debugging in Developer Options
2. **iOS**: Trust the computer and install provisioning profile

```bash
flutter run
```

## Building Release APK/IPA

### Android APK

```bash
flutter build apk --release

# Output: build/app/outputs/flutter-apk/app-release.apk
```

### Android App Bundle (for Play Store)

```bash
flutter build appbundle --release

# Output: build/app/outputs/bundle/release/app-release.aab
```

### iOS IPA

```bash
flutter build ios --release

# Then archive in Xcode
```

## Testing

```bash
# Run tests
flutter test

# Run with coverage
flutter test --coverage

# View coverage
genhtml coverage/lcov.info -o coverage/html
```

## Troubleshooting

### Issue: "Gradle build failed"

**Solution**:
```bash
cd android
./gradlew clean
cd ..
flutter clean
flutter pub get
```

### Issue: "Cannot connect to backend"

**Solution**:
- Check backend is running: `curl http://localhost:5000/api/health` or check Swagger at `http://localhost:5000/swagger`
- For Android Emulator, use `10.0.2.2` instead of `localhost`
- For physical device, use computer's local IP address
- Ensure firewall allows connections on port 5000

### Issue: "Camera not working"

**Solution**:
- Check permissions are granted
- Restart app after granting permissions
- On iOS, check Info.plist has camera usage description

### Issue: "Build runner fails"

**Solution**:
```bash
flutter pub run build_runner clean
flutter pub run build_runner build --delete-conflicting-outputs
```

## Development Workflow

1. **Start Backend**: Ensure MedConnect backend is running
2. **Start Flutter App**: Run `flutter run`
3. **Hot Reload**: Press `r` in terminal or use IDE hot reload
4. **Debug**: Use Flutter DevTools

## API Integration

The app connects to the MedConnect backend API. Key endpoints:

- **Auth**: `/api/v1/auth/login`, `/api/v1/auth/register`
- **Patients**: `/api/v1/patients/*`
- **Consultations**: `/api/v1/consultations/*`
- **Prescriptions**: `/api/v1/prescriptions/*`
- **Pharmacies**: `/api/v1/pharmacies/*`

## State Management

Using **Riverpod** for state management:

```dart
// Example provider
final patientProvider = FutureProvider.family<PatientModel, int>((ref, id) async {
  final repository = ref.read(patientRepositoryProvider);
  return await repository.getPatientById(id);
});
```

## Next Steps

1. ✅ Basic project structure
2. ✅ Authentication flow
3. ✅ Dashboard UI
4. 🔲 Patient search and management (implement next)
5. 🔲 Camera integration for consultations
6. 🔲 Display AI-extracted data
7. 🔲 Prescription module
8. 🔲 Pharmacy module
9. 🔲 Delivery tracking
10. 🔲 WebSocket notifications

## Contributing

1. Create feature branch: `git checkout -b feature/new-feature`
2. Make changes and test
3. Commit: `git commit -m "Add new feature"`
4. Push: `git push origin feature/new-feature`
5. Create Pull Request

## License

Proprietary - MedConnect © 2024

## Support

For issues or questions, contact: learning@ensate.in
