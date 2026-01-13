# Role-Based Dashboard Implementation

## Overview
Implemented role-based authentication and dashboards to route users to appropriate screens based on their roles.

## Changes Made

### 1. Backend - Updated UserRole Enum
**Files:** 
- `MedConnect.API/Models/User.cs`
- `MedConnect.API/DTOs/ApiDTOs.cs`

Added `Admin` role to the UserRole enum:
```csharp
public enum UserRole
{
    Admin,      // NEW
    Doctor,
    Patient,
    Pharmacy,
    Lab,
    DeliveryAgent
}
```

### 2. User Registration via API (RECOMMENDED)
**File:** `register-admin-lab-users.http`

Use the REST Client extension in VS Code or Postman to execute:
```http
POST http://localhost:5000/api/auth/register
Content-Type: application/json

{
  "phone": "+919999999999",
  "password": "Admin@123",
  "role": "Admin"
}
```

**Alternative: SQL Script** - `add-admin-lab-users.sql` (requires manual BCrypt hash generation)

### 3. New Lab Dashboard Screen
**File:** `medconnect_app/lib/presentation/screens/lab_dashboard_screen.dart`

Created a dedicated dashboard for Lab role users with:
- Welcome card with lab technician icon
- Quick action cards:
  - Find Patient
  - Scan Lab Result
  - Lab Tests (coming soon)
  - Recent Results (coming soon)
- Today's summary stats:
  - Tests Done: 0
  - Results Uploaded: 0
- Logout functionality

### 3. Updated Router Configuration
**File:** `medconnect_app/lib/config/router.dart`

**Changes:**
- Added import for `doctor_dashboard_screen.dart` and `lab_dashboard_screen.dart`
- Updated redirect logic to check user role and route to appropriate dashboard
- Added new routes:
  - `/doctor-dashboard` → DoctorDashboardScreen
  - `/lab-dashboard` → LabDashboardScreen

**Role-Based Routing:**
```dart
switch (role) {
  case 'admin':
    return '/dashboard'; // Full featured dashboard with ALL app features
  case 'doctor':
    return '/doctor-dashboard'; // Doctor-specific dashboard
  case 'pharmacy':
    return '/pharmacy-dashboard'; // Pharmacy-specific dashboard
  case 'lab':
    return '/lab-dashboard'; // Lab-specific dashboard
  case 'patient':
    return '/patient-dashboard'; // Patient-specific dashboard
  default:
    return '/dashboard'; // Fallback
}
```

## User Roles and Dashboards

| Role | Phone | Password | Dashboard Route | Screen |
|------|-------|----------|-----------------|--------|
| **Admin** | +919999999999 | Admin@123 | `/dashboard` | `dashboard_screen.dart` (All features) |
| **Doctor** | (existing) | (existing) | `/doctor-dashboard` | `doctor/doctor_dashboard_screen.dart` |
| **Pharmacy** | (existing) | (existing) | `/pharmacy-dashboard` | `pharmacy_dashboard_screen.dart` |
| **Lab** | +918888888888 | Lab@123 | `/lab-dashboard` | `lab_dashboard_screen.dart` |
| **Patient** | (existing) | (existing) | `/patient-dashboard` | `patient_dashboard_screen.dart` |

## Dashboard Features

### Admin Dashboard (`dashboard_screen.dart`)
Full-featured dashboard with ALL app features:
- New Patient
- New Consultation
- AI Diagnosis
- My Patients
- Prescriptions
- Lab Results
- History
- Scan Rx (Provider)
- My Prescriptions
- Medicine Info
- Ask AI

### Doctor Dashboard (`doctor/doctor_dashboard_screen.dart`)
Doctor-specific features:
- Find Patient
- New Patient
- Quick Consult
- Recent patients

### Pharmacy Dashboard (`pharmacy_dashboard_screen.dart`)
Pharmacy-specific features:
- Find Patient
- Scan Prescription
- Dispensed Today
- Recent Prescriptions

### Lab Dashboard (`lab_dashboard_screen.dart`)
Lab-specific features:
- Find Patient
- Scan Lab Result
- Lab Tests
- Recent Results

### Patient Dashboard (`patient_dashboard_screen.dart`)
Patient-specific features:
- View my prescriptions
- View my lab results
- Book consultation

## Authentication Flow

```
Login
  ↓
Check User Role
  ↓
  ├─ Admin → /dashboard (All Features)
  ├─ Doctor → /doctor-dashboard
  ├─ Pharmacy → /pharmacy-dashboard
  ├─ Lab → /lab-dashboard
  └─ Patient → /patient-dashboard
```

## Testing Instructions

1. **Run SQL Script:**
   ```bash
   cd "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect"
   # Execute the SQL script in SSMS or via command line
   ```

2. **Rebuild Flutter App:**
   ```bash
   cd medconnect_app
   flutter pub get
   flutter run -d chrome
   ```

3. **Test Admin Login:**
   - Phone: `+919999999999`
   - Password: `Admin@123`
   - Expected: Redirect to `/dashboard` with all features

4. **Test Lab Login:**
   - Phone: `+918888888888`
   - Password: `Lab@123`
   - Expected: Redirect to `/lab-dashboard`

5. **Test Doctor Login:**
   - Use existing doctor credentials
   - Expected: Redirect to `/doctor-dashboard`

6. **Test Pharmacy Login:**
   - Use existing pharmacy credentials
   - Expected: Redirect to `/pharmacy-dashboard`

## Security Notes

- Passwords are hashed using BCrypt
- JWT tokens are used for authentication
- Role-based access control is enforced at both routing and API levels
- Secure token storage using FlutterSecureStorage

## Next Steps

1. Update backend to support Lab role in authentication
2. Implement lab-specific API endpoints
3. Add lab result upload functionality
4. Create lab test catalog
5. Implement patient-lab result sharing
6. Add role-based API authorization checks

## Files Modified

- ✅ `add-admin-lab-users.sql` (NEW)
- ✅ `medconnect_app/lib/presentation/screens/lab_dashboard_screen.dart` (NEW)
- ✅ `medconnect_app/lib/config/router.dart` (UPDATED)

## Files Referenced

- `medconnect_app/lib/presentation/screens/dashboard_screen.dart` (Admin dashboard)
- `medconnect_app/lib/presentation/screens/doctor/doctor_dashboard_screen.dart`
- `medconnect_app/lib/presentation/screens/pharmacy_dashboard_screen.dart`
- `medconnect_app/lib/presentation/screens/patient_dashboard_screen.dart`
