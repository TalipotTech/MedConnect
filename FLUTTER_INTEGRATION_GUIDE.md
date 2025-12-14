# Flutter App Integration with .NET Core API

## Changes Made

### 1. API Base URL Updated
**File**: `medconnect_app/lib/core/constants/api_constants.dart`

- **Old**: `http://localhost:8000/api/v1`
- **New**: `http://localhost:5000/api`

### 2. Endpoint Structure Updated
The .NET Core API uses `/api` prefix instead of `/api/v1`:

#### Authentication Endpoints
- ✅ `/api/auth/login` - Login
- ✅ `/api/auth/register` - Register
- ✅ `/api/auth/profile` - Get current user profile (changed from `/me`)
- ❌ `/api/auth/logout` - Not yet implemented in .NET API

#### Patient Endpoints
- ✅ `/api/patients` - Create/List patients
- ✅ `/api/patients/{id}` - Get/Update/Delete patient
- ✅ `/api/patients/search` - Search patients
- ✅ `/api/patients/{id}/consultations` - Get patient consultation history

#### Consultation Endpoints
- ✅ `/api/consultations` - Create/List consultations
- ✅ `/api/consultations/{id}` - Get consultation
- ✅ `/api/consultations/search` - Search by tags
- ✅ `/api/consultations/stats/doctor/{id}` - Doctor statistics

#### Prescription Endpoints
- ✅ `/api/prescriptions` - Create/List prescriptions
- ✅ `/api/prescriptions/{id}` - Get prescription
- ✅ `/api/prescriptions/patient/{id}` - Get patient prescriptions
- ✅ `/api/prescriptions/pharmacy/{id}` - Get pharmacy prescriptions
- ✅ `/api/prescriptions/{id}/share` - Share prescription with pharmacy
- ✅ `/api/prescriptions/{id}/status` - Update prescription status

#### Lab Results
- ⚠️ Lab Results endpoints not yet implemented in .NET API
- Flutter app will need to handle 404 responses gracefully

### 3. README Updated
**File**: `medconnect_app/README.md`

Updated all references:
- Backend port: 8000 → 5000
- API prefix: `/api/v1` → `/api`
- Health check: `http://localhost:5000/swagger`

## Important Differences Between Python and .NET API

### 1. JSON Property Naming
**Python Backend**: Used snake_case (e.g., `access_token`, `refresh_token`, `full_name`)
**NET API**: Uses camelCase by default (e.g., `accessToken`, `refreshToken`, `fullName`)

### 2. Response Structure Differences

#### Login Response
**Python**:
```json
{
  "access_token": "...",
  "refresh_token": "...",
  "token_type": "bearer"
}
```

**NET**:
```json
{
  "accessToken": "...",
  "refreshToken": "...",
  "user": {
    "id": 1,
    "phone": "9876543210",
    "email": "doctor@medconnect.test",
    "role": "Doctor",
    "isVerified": true,
    "profileId": 1
  }
}
```

#### User Profile Response
**Python**: `/auth/me`
```json
{
  "id": 1,
  "phone": "9876543210",
  "role": "Doctor",
  "full_name": "Dr. Kumar",
  ...
}
```

**NET**: `/auth/profile`
```json
{
  "id": 1,
  "phone": "9876543210",
  "email": "doctor@medconnect.test",
  "role": "Doctor",
  "isVerified": true,
  "profileId": 1
}
```

### 3. Request Format Differences

#### Register Request
**Flutter Model (snake_case)**:
```dart
{
  'phone': phone,
  'password': password,
  'role': role,
  'full_name': fullName,
  'email': email
}
```

**NET API Expects (camelCase or PascalCase)**:
```json
{
  "phone": "9876543210",
  "password": "Doctor@123",
  "role": "Doctor",
  "fullName": "Dr. Kumar",
  "email": "doctor@test.com",
  "licenseNumber": "MCI-2024-12345",
  "specialization": "General Medicine"
}
```

## Required Flutter Model Updates

### Option 1: Update Flutter Models to Use camelCase
**Recommended approach** - Match the .NET API's camelCase convention.

**File**: `medconnect_app/lib/data/models/user_model.dart`
```dart
@JsonSerializable()
class TokenModel {
  final String accessToken;  // Remove @JsonKey annotation
  final String refreshToken;
  final UserModel user;      // Add user object
  
  // Remove tokenType if not used
}

@JsonSerializable()
class UserModel {
  final int id;
  final String phone;
  final String? email;
  final String role;
  final bool isVerified;
  final bool isActive;
  final int? profileId;  // Add profileId
  
  // Remove full_name, created_at mappings
}
```

### Option 2: Configure .NET API to Use snake_case
Add to `Program.cs` after `builder.Services.AddControllers()`:
```csharp
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = 
            JsonNamingPolicy.SnakeCaseLower;
    });
```

## Testing Steps

### 1. Start the .NET API
```powershell
cd "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\MedConnect.API"
dotnet run
```

API will be available at: `http://localhost:5000`
Swagger documentation: `http://localhost:5000/swagger`

### 2. Verify Test Accounts
Pre-seeded accounts from `DatabaseSeeder.cs`:

**Doctor Account**:
- Phone: `9876543210`
- Password: `Doctor@123`
- Email: `doctor@medconnect.test`

**Pharmacy Account**:
- Phone: `9876543212`
- Password: `Pharmacy@123`
- Email: `pharmacy@medconnect.test`

**Patient Accounts**:
- Phone: `9876543211` (Amit Sharma)
- Phone: `9876543213` (Priya Singh)

### 3. Test API Endpoints
Use the PowerShell test script:
```powershell
.\Test-NewControllers.ps1 -ApiUrl "http://localhost:5000"
```

Current test status: **20/20 tests passing (100% success rate)**

### 4. Run Flutter App
```bash
cd "e:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\medconnect_app"
flutter pub get
flutter run
```

### 5. Test Authentication Flow
1. Open the app
2. Try to register a new doctor:
   - Phone: `9123456789`
   - Password: `Test@123`
   - Full Name: `Dr. Test`
   - License Number: `TEST-2024-001`
   - Specialization: `Cardiology`

3. Try to login with seeded account:
   - Phone: `9876543210`
   - Password: `Doctor@123`

### 6. Monitor API Logs
The .NET API uses Serilog for logging. Watch the console output for:
- Request details
- Authentication attempts
- Errors or validation failures

### 7. Check Network Requests in Flutter
Use Flutter DevTools to inspect network requests:
```bash
flutter run --observatory-port=9200
```

Monitor:
- Request URLs (should point to port 5000)
- Request headers (Authorization: Bearer token)
- Response bodies (check for JSON parsing errors)

## Common Issues and Solutions

### Issue 1: JSON Deserialization Errors
**Symptom**: "Failed to deserialize" or "Unexpected key" errors

**Solution**: Property names don't match. Either:
1. Update Flutter models to use camelCase (recommended)
2. Configure .NET API to use snake_case

### Issue 2: 401 Unauthorized Errors
**Symptom**: All protected endpoints return 401

**Solution**:
1. Check JWT token is being saved after login
2. Verify Authorization header format: `Bearer {token}`
3. Check token expiration (30 minutes)
4. Test token with PowerShell script: `.\Generate-JwtToken.ps1`

### Issue 3: Cannot Connect to Backend
**Symptom**: Connection refused or timeout errors

**For Android Emulator**:
- Update `api_constants.dart`: `http://10.0.2.2:5000/api`
- Android emulator uses `10.0.2.2` to access host machine

**For iOS Simulator**:
- Update `api_constants.dart`: `http://localhost:5000/api`
- iOS simulator can use `localhost`

**For Physical Device**:
- Find your computer's IP: `ipconfig` (Windows) or `ifconfig` (macOS/Linux)
- Update `api_constants.dart`: `http://192.168.x.x:5000/api`
- Ensure firewall allows connections on port 5000

### Issue 4: Missing Endpoints
**Symptom**: 404 Not Found for some endpoints

**Solutions**:
- Lab Results: Not yet implemented, handle 404 gracefully
- Logout: Not implemented, just clear local tokens
- Refresh Token: Endpoint `/api/auth/refresh` not yet implemented

### Issue 5: Prescription Status Enum Mismatch
**Flutter uses**: `pending`, `shared`, `processing`, `ready`, `delivered`
**.NET uses**: `Created`, `SharedWithPharmacy`, `Processing`, `Ready`, `OutForDelivery`, `Delivered`, `Cancelled`

**Solution**: Update Flutter prescription model enum values to match .NET

## Next Steps

1. ✅ **DONE**: Update API URL configuration
2. ✅ **DONE**: Update endpoint paths
3. ✅ **DONE**: Update README documentation
4. ⏳ **TODO**: Update Flutter models for camelCase JSON
5. ⏳ **TODO**: Test authentication flow
6. ⏳ **TODO**: Test patient management
7. ⏳ **TODO**: Test consultation creation with OCR
8. ⏳ **TODO**: Test prescription workflow
9. ⏳ **TODO**: Handle missing lab results gracefully
10. ⏳ **TODO**: Update prescription status enum
11. ⏳ **TODO**: Deploy to Cloud Run
12. ⏳ **TODO**: Update production API URL in Flutter

## API Documentation

Full API documentation available at:
- Swagger UI: `http://localhost:5000/swagger`
- Implementation Guide: `NEW_CONTROLLERS_IMPLEMENTATION.md`
- Test Script: `Test-NewControllers.ps1`
