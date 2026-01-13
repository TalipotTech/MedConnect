# Role-Based Authentication - Testing Instructions

## Current Status ✅
- ✅ Backend rebuilt with Admin role in UserRole enum
- ✅ Backend server running on http://localhost:5000
- ✅ All dashboard screens created and ready
- ✅ Router configured for role-based redirects

## Testing Steps

### Step 1: Register Admin User via API

**Option A: Using REST Client (VS Code Extension)**
1. Install "REST Client" extension in VS Code
2. Open `register-admin-lab-users.http`
3. Click "Send Request" above the Admin registration POST request

**Option B: Using PowerShell**
```powershell
# Register Admin User
$adminBody = @{
    phone = "+919999999999"
    password = "Admin@123"
    role = "Admin"
    fullName = "System Admin"
    email = "admin@medconnect.test"
} | ConvertTo-Json

Invoke-RestMethod -Uri "http://localhost:5000/api/auth/register" `
    -Method POST `
    -ContentType "application/json" `
    -Body $adminBody
```

**Option C: Using curl**
```bash
curl -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "phone": "+919999999999",
    "password": "Admin@123",
    "role": "Admin",
    "fullName": "System Admin",
    "email": "admin@medconnect.test"
  }'
```

### Step 2: Register Lab User via API

**PowerShell:**
```powershell
# Register Lab User
$labBody = @{
    phone = "+918888888888"
    password = "Lab@123"
    role = "Lab"
    fullName = "Lab Technician"
    email = "lab@medconnect.test"
} | ConvertTo-Json

Invoke-RestMethod -Uri "http://localhost:5000/api/auth/register" `
    -Method POST `
    -ContentType "application/json" `
    -Body $labBody
```

**curl:**
```bash
curl -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "phone": "+918888888888",
    "password": "Lab@123",
    "role": "Lab",
    "fullName": "Lab Technician",
    "email": "lab@medconnect.test"
  }'
```

### Step 3: Start Flutter Web App

```powershell
cd 'medconnect_app'
flutter run -d chrome
```

### Step 4: Test Role-Based Authentication

#### Test 1: Admin User Login
1. **Login Credentials:**
   - Phone: `+919999999999`
   - Password: `Admin@123`

2. **Expected Behavior:**
   - After login, should redirect to `/dashboard`
   - Should see the full dashboard with ALL features:
     - Find Patient
     - Add Patient
     - Scan Prescription
     - Ask AI
     - AI Diagnosis
     - Medicine Info
     - Prescription Formatter
     - Consultation
     - Tests & Reports
     - Lab Results
     - Patient Records

3. **Verification:**
   - Check URL is `http://localhost:port/dashboard`
   - Count action cards - should be 11 cards
   - Verify all features are accessible

#### Test 2: Lab User Login
1. **Login Credentials:**
   - Phone: `+918888888888`
   - Password: `Lab@123`

2. **Expected Behavior:**
   - After login, should redirect to `/lab-dashboard`
   - Should see lab-specific dashboard with:
     - Find Patient
     - Scan Lab Result
     - Lab Tests
     - Recent Results
   - Stats: Tests Done (0), Results Uploaded (0)

3. **Verification:**
   - Check URL is `http://localhost:port/lab-dashboard`
   - Verify only 4 action cards visible
   - Verify stats section shows "0" for both counts

#### Test 3: Doctor User Login (Existing)
1. **Login Credentials:**
   - Phone: `9876543210`
   - Password: `Doctor@123`

2. **Expected Behavior:**
   - After login, should redirect to `/doctor-dashboard`
   - Should see doctor-specific features

3. **Verification:**
   - Check URL is `http://localhost:port/doctor-dashboard`

#### Test 4: Pharmacy User Login (Existing)
1. **Login Credentials:**
   - Phone: `9876543212`
   - Password: `Pharmacy@123`

2. **Expected Behavior:**
   - After login, should redirect to `/pharmacy-dashboard`
   - Should see pharmacy-specific features

3. **Verification:**
   - Check URL is `http://localhost:port/pharmacy-dashboard`

## Role Mapping Summary

| Role     | Phone Number      | Password     | Dashboard Route         | Features                                      |
|----------|-------------------|--------------|-------------------------|-----------------------------------------------|
| Admin    | +919999999999     | Admin@123    | `/dashboard`            | ALL features (11 action cards)                |
| Doctor   | 9876543210        | Doctor@123   | `/doctor-dashboard`     | Find Patient, New Patient, Quick Consult      |
| Pharmacy | 9876543212        | Pharmacy@123 | `/pharmacy-dashboard`   | Find Patient, Scan Prescription               |
| Lab      | +918888888888     | Lab@123      | `/lab-dashboard`        | Find Patient, Scan Lab Result, Lab Tests      |
| Patient  | 9876543211        | Patient@123  | `/patient-dashboard`    | Patient-specific features                     |

## Troubleshooting

### Issue: Cannot register Admin user - "Role already exists"
**Solution:** User might already be registered. Try logging in instead.

### Issue: Wrong dashboard loads after login
**Possible Causes:**
1. Backend not rebuilt - Rebuild with `cd MedConnect.API && dotnet build && dotnet run`
2. User registered with wrong role - Check database `Users` table `Role` column
3. Flutter cache issue - Run `flutter clean` then `flutter run -d chrome`

### Issue: Login successful but redirects to login screen
**Possible Causes:**
1. Token not being stored - Check browser console for errors
2. Router configuration issue - Verify `router.dart` has all role cases

### Issue: 401 Unauthorized when accessing features
**Possible Causes:**
1. Token expired - Login again
2. JWT secret mismatch - Check `appsettings.json` and restart backend

## Verification Checklist

- [ ] Backend running on http://localhost:5000
- [ ] Admin user registered (+919999999999)
- [ ] Lab user registered (+918888888888)
- [ ] Flutter app running on Chrome
- [ ] Admin login redirects to full dashboard with 11 features
- [ ] Lab login redirects to lab dashboard with 4 features
- [ ] Doctor login redirects to doctor dashboard
- [ ] Pharmacy login redirects to pharmacy dashboard
- [ ] All dashboards have functional logout
- [ ] No console errors during login/routing

## Next Steps After Testing

1. **Production Deployment:**
   - Add Admin and Lab users to production database
   - Verify role-based routing works in production
   - Test all features for each role

2. **Security Hardening:**
   - Change default Admin password
   - Implement password reset for Admin role
   - Add Admin-specific permissions checks on backend APIs

3. **Feature Development:**
   - Implement actual Lab dashboard features (scan lab results, manage tests)
   - Add Admin-specific features (user management, system settings)
   - Add audit logging for Admin actions

## Documentation References
- Full implementation details: `ROLE_BASED_DASHBOARD_IMPLEMENTATION.md`
- API registration file: `register-admin-lab-users.http`
- SQL script (alternative): `add-admin-lab-users.sql`
