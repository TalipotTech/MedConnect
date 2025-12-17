# MedConnect Flutter App - Testing Guide

## Prerequisites
1. Backend API running on localhost:5000
2. Cloud SQL Proxy running on port 5433
3. MongoDB Atlas accessible
4. Flutter SDK installed
5. Android emulator or iOS simulator running

## Testing Steps

### 1. Start the Backend API
```powershell
cd "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\MedConnect.API"
dotnet run
```

### 2. Verify API is Running
Open browser to: http://localhost:5000/swagger

### 3. Start Flutter App
```powershell
cd "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\medconnect_app"
flutter run
```

## Testing Workflow

### Test 1: Doctor Login
1. App should start on login screen
2. Enter credentials:
   - Phone: 9876543210
   - Password: Doctor@123
3. Tap "Login"
4. Should navigate to Dashboard

### Test 2: Create New Patient
1. From Dashboard, tap "New Patient"
2. Fill in patient details:
   - Phone: 9999888877 (10 digits required)
   - Full Name: Test Patient
   - Date of Birth: Select date (patient should be at least 1 year old)
   - Gender: Select from dropdown
   - Blood Group: Select from dropdown
   - Emergency Contact: Optional
3. Tap "Create Patient"
4. Should show success message and navigate back to dashboard

### Test 3: Create Consultation with Camera
1. From Dashboard, tap "New Consultation"
2. Select the patient you just created
3. App will request camera permission - grant it
4. Camera preview should appear
5. Take a photo of a prescription or medical document
   - Or tap gallery icon to pick an existing image
6. Review the captured image
7. Tap "Upload & Process"
8. Progress indicator should show "Processing with Gemini OCR..."
9. After processing (15-30 seconds), navigate to consultation details

### Test 4: View Consultation Details
1. Should display consultation information:
   - Consultation ID
   - Date and time
   - Patient name
   - Doctor name
   - Captured image
2. Should show extracted medical data:
   - Symptoms (if detected)
   - Vital Signs (if detected)
   - Diagnosis (if detected)
   - Medications (if detected)
   - Lab Tests (if detected)
   - Follow-up information (if detected)
   - Additional notes (if any)

### Test 5: View Patient List
1. From Dashboard, tap "My Patients"
2. Should see list of all patients
3. Tap on a patient to see options:
   - New Consultation
   - View History
   - Edit Patient

## Expected API Calls

### Login
```http
POST http://10.0.2.2:5000/api/auth/login
Content-Type: application/json

{
  "phone": "9876543210",
  "password": "Doctor@123"
}
```

### Create Patient
```http
POST http://10.0.2.2:5000/api/patients
Authorization: Bearer {token}
Content-Type: application/json

{
  "phone": "9999888877",
  "fullName": "Test Patient",
  "dateOfBirth": "1990-01-01T00:00:00Z",
  "gender": "Male",
  "bloodGroup": "O+",
  "emergencyContact": "9876543210"
}
```

### Upload Consultation
```http
POST http://10.0.2.2:5000/api/consultations/upload
Authorization: Bearer {token}
Content-Type: multipart/form-data

patientId: 5
image: [binary file data]
```

### Get Consultation Details
```http
GET http://10.0.2.2:5000/api/consultations/2/details
Authorization: Bearer {token}
```

## Troubleshooting

### Issue: Camera not working
- **Android**: Check camera permissions in AndroidManifest.xml
- **iOS**: Check Info.plist for camera usage description
- **Solution**: Grant camera permission when prompted

### Issue: Network error
- **Android Emulator**: Use 10.0.2.2 instead of localhost
- **iOS Simulator**: Use localhost or your machine's IP
- **Check**: Ensure API is running on port 5000

### Issue: Build failed
```powershell
# Clean and rebuild
flutter clean
flutter pub get
flutter pub run build_runner build --delete-conflicting-outputs
flutter run
```

### Issue: Image upload fails
- Check file size (should be < 10MB)
- Verify image format (JPG, PNG supported)
- Check API logs for Gemini OCR errors

### Issue: OCR returns empty data
- Ensure image contains readable text
- Check image quality and resolution
- Verify Gemini API key is configured
- Check API logs for error messages

## Database Verification

### PostgreSQL (via Cloud SQL Proxy)
```sql
-- Check consultations
SELECT * FROM "Consultations" ORDER BY "Id" DESC LIMIT 5;

-- Check patients
SELECT * FROM "Patients" ORDER BY "Id" DESC LIMIT 5;
```

### MongoDB Atlas
```javascript
// Check consultation records
db.consultations.find().sort({created_at: -1}).limit(5).pretty()

// Check extracted data structure
db.consultations.findOne({consultation_id: 2})
```

## Performance Benchmarks

- Login: < 2 seconds
- Patient creation: < 3 seconds
- Image upload: 5-10 seconds (depends on image size)
- Gemini OCR processing: 15-30 seconds
- Consultation details load: < 2 seconds

## Known Limitations

1. Camera not available in some emulators - use gallery picker as fallback
2. OCR accuracy depends on image quality and handwriting legibility
3. First image upload may be slower due to cold start
4. Large images (>5MB) may take longer to upload

## Next Steps After Testing

1. Implement patient edit functionality
2. Add consultation history view
3. Implement prescription generation
4. Add lab results tracking
5. Implement search and filters
6. Add offline support
7. Implement push notifications
