# MedConnect Flutter - Quick Reference

## Implemented Features (v1.0)

### ✅ Completed
1. **Authentication**
   - Login screen with phone/password
   - JWT token management
   - Secure storage integration

2. **Patient Management**
   - Create new patient
   - List all patients
   - Select patient for consultation
   - Patient demographics (name, DOB, gender, blood group)

3. **Consultation Workflow**
   - Camera capture screen
   - Gallery picker fallback
   - Image upload to backend
   - Gemini OCR processing
   - Display extracted medical data

4. **Data Display**
   - Dashboard with quick actions
   - Patient cards with info
   - Consultation details screen
   - Extracted data visualization (symptoms, vitals, diagnosis, medications)

## Quick Commands

### Setup
```bash
flutter pub get
flutter pub run build_runner build --delete-conflicting-outputs
```

### Run
```bash
# Start backend first
cd MedConnect.API
dotnet run

# Then start Flutter
cd medconnect_app
flutter run
```

### Test Credentials
- Phone: `9876543210`
- Password: `Doctor@123`

## File Locations

### New Files Created
```
medconnect_app/lib/
├── presentation/screens/
│   ├── login_screen.dart              (85 lines)
│   ├── dashboard_screen.dart          (170 lines)
│   ├── create_patient_screen.dart     (244 lines)
│   ├── select_patient_screen.dart     (142 lines)
│   ├── patient_list_screen.dart       (212 lines)
│   ├── consultation_capture_screen.dart (287 lines)
│   └── consultation_detail_screen.dart (345 lines)
├── data/models/
│   ├── auth_models.dart               (47 lines)
│   ├── patient_models.dart            (68 lines)
│   └── consultation_models.dart       (183 lines)
├── data/repositories/
│   ├── api_service.dart               (86 lines)
│   ├── auth_repository.dart           (54 lines)
│   ├── patient_repository.dart        (72 lines)
│   └── consultation_repository.dart   (73 lines)
├── core/providers/
│   ├── auth_provider.dart             (94 lines)
│   └── patient_provider.dart          (71 lines)
└── config/
    ├── api_config.dart                (11 lines)
    └── router.dart                    (updated)
```

### Documentation Created
```
MedConnect/
├── FLUTTER_IMPLEMENTATION_SUMMARY.md
├── FLUTTER_TESTING_GUIDE.md
└── Start-Flutter-App.ps1
```

## API Endpoints

### Authentication
```http
POST /api/auth/login
Content-Type: application/json
{
  "phone": "9876543210",
  "password": "Doctor@123"
}
```

### Create Patient
```http
POST /api/patients
Authorization: Bearer {token}
Content-Type: application/json
{
  "phone": "9999888877",
  "fullName": "Test Patient",
  "dateOfBirth": "1990-01-01T00:00:00Z",
  "gender": "Male",
  "bloodGroup": "O+"
}
```

### Upload Consultation
```http
POST /api/consultations/upload
Authorization: Bearer {token}
Content-Type: multipart/form-data
{
  "patientId": 5,
  "image": [file]
}
```

### Get Consultation Details
```http
GET /api/consultations/{id}/details
Authorization: Bearer {token}
```

## State Management Flow

### Authentication
```
LoginScreen 
  → auth_provider.login()
    → auth_repository.login()
      → api_service.post('/auth/login')
        → FlutterSecureStorage.write('token')
          → Navigate to Dashboard
```

### Create Patient
```
CreatePatientScreen
  → patient_provider.createPatient()
    → patient_repository.createPatient()
      → api_service.post('/patients')
        → Refresh patient list
          → Show success message
```

### Consultation Capture
```
SelectPatientScreen (choose patient)
  → ConsultationCaptureScreen (capture/pick image)
    → consultation_repository.uploadConsultation()
      → api_service.post('/consultations/upload')
        → Backend: Upload to GCS → Gemini OCR → Save to DBs
          → ConsultationDetailScreen (show results)
```

## Data Flow

1. **User Input** → UI Screen
2. **UI Event** → Provider (Riverpod)
3. **Provider** → Repository
4. **Repository** → API Service (Dio)
5. **API Call** → Backend (.NET)
6. **Backend** → External Services (GCS, Gemini)
7. **Backend** → Databases (PostgreSQL, MongoDB)
8. **Response** → Repository → Provider
9. **State Update** → UI Rebuild

## Database Integration

### PostgreSQL (via Cloud SQL Proxy)
- **Connection**: localhost:5433
- **Tables**: Consultations, Patients, Doctors
- **Data**: Basic consultation metadata, relationships

### MongoDB Atlas
- **Connection**: Direct (mongodb+srv://)
- **Collection**: consultations
- **Data**: Full OCR extraction with nested structures

## Key Classes

### Models
- `AuthResponse`: JWT token and user info
- `PatientResponse`: Patient demographics
- `ConsultationDetailResponse`: Full consultation with OCR data
- `ExtractedConsultationData`: Parsed medical information

### Repositories
- `AuthRepository`: Login/register operations
- `PatientRepository`: CRUD operations for patients
- `ConsultationRepository`: Image upload and data retrieval

### Providers (Riverpod)
- `authProvider`: Authentication state
- `patientListProvider`: Patient list state
- `routerProvider`: Navigation with auth guard

### Screens
- `LoginScreen`: Phone/password authentication
- `DashboardScreen`: Main navigation hub
- `ConsultationCaptureScreen`: Camera/gallery integration
- `ConsultationDetailScreen`: OCR results display

## Testing Workflow

1. **Start Backend**
   ```powershell
   cd MedConnect.API
   dotnet run
   ```

2. **Start Flutter**
   ```bash
   cd medconnect_app
   flutter run
   ```

3. **Login**
   - Phone: 9876543210
   - Password: Doctor@123

4. **Create Patient**
   - Tap "New Patient"
   - Fill form
   - Submit

5. **Capture Consultation**
   - Tap "New Consultation"
   - Select patient
   - Capture image
   - Upload

6. **View Results**
   - See extracted data
   - Check symptoms, vitals, diagnosis, medications

## Common Issues

### "Network error"
- Check API is running on port 5000
- Verify Android emulator uses 10.0.2.2

### "Camera not available"
- Grant camera permission
- Use gallery picker instead

### "Token expired"
- Login again
- Token cleared from secure storage

### Build errors
```bash
flutter clean
flutter pub get
flutter run
```

## Next Development Steps

1. ⏳ **Doctor Registration**: Add sign-up flow
2. ⏳ **Patient Edit**: Update patient information
3. ⏳ **Consultation History**: List past consultations
4. ⏳ **Search**: Filter patients and consultations
5. ⏳ **Prescription**: Generate and share prescriptions
6. ⏳ **Lab Results**: Track and display test results

## Performance Tips

- Images are compressed before upload
- OCR processing happens asynchronously
- Token is cached in secure storage
- Patient list refreshes on demand

## Security Considerations

- JWT tokens stored in FlutterSecureStorage (encrypted)
- Tokens automatically injected in API calls
- No sensitive data in logs
- Input validation on forms
- Error messages don't expose system details

## Resources

- [Flutter Documentation](https://flutter.dev/docs)
- [Riverpod Documentation](https://riverpod.dev)
- [Dio Documentation](https://pub.dev/packages/dio)
- [Go Router Documentation](https://pub.dev/packages/go_router)

## Support

For implementation details:
- See [FLUTTER_IMPLEMENTATION_SUMMARY.md](FLUTTER_IMPLEMENTATION_SUMMARY.md)

For testing:
- See [FLUTTER_TESTING_GUIDE.md](FLUTTER_TESTING_GUIDE.md)

For backend API:
- See http://localhost:5000/swagger
