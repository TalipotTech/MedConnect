# MedConnect API - New Controllers Implementation

## Overview
This document describes the four new REST API controllers that complete the MedConnect backend API:

1. **AuthController** - User authentication and JWT management
2. **PatientsController** - Patient profile CRUD operations
3. **ConsultationsController** - Consultation records management
4. **PrescriptionsController** - Prescription workflow and pharmacy integration

## 1. AuthController

**Base Route:** `/api/auth`

### Endpoints

#### POST /api/auth/register
Register a new user (Doctor, Patient, or Pharmacy).

**Request Body:**
```json
{
  "phone": "+254712345678",
  "password": "SecurePassword123",
  "role": "Doctor",
  "email": "doctor@example.com",
  "fullName": "Dr. John Smith",
  "licenseNumber": "MD12345",
  "specialization": "Cardiology"
}
```

**Response (201 Created):**
```json
{
  "accessToken": "eyJhbGc...",
  "refreshToken": "abc123...",
  "user": {
    "id": 1,
    "phone": "+254712345678",
    "email": "doctor@example.com",
    "role": "Doctor",
    "isVerified": false,
    "profileId": 5
  }
}
```

**Features:**
- Creates user account with hashed password (SHA256)
- Automatically creates role-specific profile (Doctor/Patient/Pharmacy)
- Generates JWT access token (30 min) and refresh token
- Returns profileId for role-based operations

#### POST /api/auth/login
Authenticate user and get JWT tokens.

**Request Body:**
```json
{
  "phone": "+254712345678",
  "password": "SecurePassword123"
}
```

**Response (200 OK):** Same as register response

**Features:**
- Validates phone and password
- Checks account active status
- Retrieves profileId based on role
- Returns JWT tokens

#### GET /api/auth/profile
Get current user profile (requires authentication).

**Headers:** `Authorization: Bearer {token}`

**Response (200 OK):**
```json
{
  "id": 1,
  "phone": "+254712345678",
  "email": "doctor@example.com",
  "role": "Doctor",
  "isVerified": false,
  "profileId": 5
}
```

### Security
- Password hashing: SHA256
- JWT signing: HMACSHA256
- Token expiration: 30 minutes (access), 7 days (refresh)
- Role-based authorization
- Claims: userId, phone, role, email, profileId

---

## 2. PatientsController

**Base Route:** `/api/patients`  
**Authorization:** Requires authentication

### Endpoints

#### POST /api/patients
Create a new patient profile (doctors can create "shadow" patients).

**Authorization:** Doctor, Patient  
**Request Body:**
```json
{
  "phone": "+254722123456",
  "fullName": "Jane Doe",
  "dateOfBirth": "1990-05-15",
  "gender": "Female",
  "bloodGroup": "A+",
  "emergencyContact": "+254733987654",
  "latitude": -1.2921,
  "longitude": 36.8219
}
```

**Response (201 Created):**
```json
{
  "id": 10,
  "userId": null,
  "phone": "+254722123456",
  "fullName": "Jane Doe",
  "dateOfBirth": "1990-05-15",
  "age": 34,
  "gender": "Female",
  "bloodGroup": "A+",
  "emergencyContact": "+254733987654",
  "location": {
    "latitude": -1.2921,
    "longitude": 36.8219
  },
  "createdAt": "2024-01-15T10:30:00Z"
}
```

**Features:**
- Validates phone uniqueness
- Automatically calculates age from date of birth
- Handles PostGIS location (Point geometry)
- Supports shadow accounts (UserId = null)

#### GET /api/patients/{id}
Get patient details by ID.

**Response (200 OK):** Same as create response

#### GET /api/patients/search
Search patients by phone or name (doctors only).

**Authorization:** Doctor  
**Query Parameters:**
- `query` (required): Search term
- `limit` (optional, default: 20): Max results

**Response (200 OK):** Array of PatientResponse objects

#### PUT /api/patients/{id}
Update patient profile.

**Authorization:** Doctor, Patient  
**Request Body:** (all fields optional)
```json
{
  "fullName": "Jane Smith",
  "bloodGroup": "A+",
  "emergencyContact": "+254733000000",
  "latitude": -1.2921,
  "longitude": 36.8219
}
```

**Response (200 OK):** Updated PatientResponse

#### DELETE /api/patients/{id}
Soft delete patient (removes user association).

**Authorization:** Doctor, Admin  
**Response (204 No Content)**

#### GET /api/patients/{id}/consultations
Get patient's consultation history.

**Query Parameters:**
- `page` (default: 1)
- `pageSize` (default: 20)

**Response (200 OK):** Array of ConsultationResponse objects

---

## 3. ConsultationsController

**Base Route:** `/api/consultations`  
**Authorization:** Requires authentication

### Endpoints

#### POST /api/consultations
Create a new consultation record (links doctor-patient with OCR data).

**Authorization:** Doctor  
**Request Body:**
```json
{
  "patientId": 10,
  "originalImageUrl": "https://storage.googleapis.com/medconnect-images/consultation-123.jpg",
  "mongoDocumentId": "60d5f484f1b2c8a4e8f9e123",
  "summaryTags": ["fever", "headache", "prescription"],
  "confidenceScore": 0.92
}
```

**Response (201 Created):**
```json
{
  "id": 25,
  "doctorId": 5,
  "doctorName": "Dr. John Smith",
  "patientId": 10,
  "patientName": "Jane Doe",
  "originalImageUrl": "https://storage.googleapis.com/...",
  "mongoDocumentId": "60d5f484f1b2c8a4e8f9e123",
  "summaryTags": ["fever", "headache", "prescription"],
  "confidenceScore": 0.92,
  "createdAt": "2024-01-15T10:45:00Z"
}
```

**Features:**
- Automatically links to authenticated doctor
- Validates patient exists
- Stores MongoDB document reference for full consultation data
- Indexes by patient and doctor for fast queries

#### GET /api/consultations/{id}
Get consultation details by ID.

**Response (200 OK):** Same as create response

#### GET /api/consultations
List consultations with pagination and filters.

**Query Parameters:**
- `patientId` (optional): Filter by patient
- `doctorId` (optional): Filter by doctor
- `minConfidence` (optional): Minimum confidence score
- `page` (default: 1)
- `pageSize` (default: 20)

**Response (200 OK):**
```json
{
  "totalCount": 150,
  "pageSize": 20,
  "currentPage": 1,
  "consultations": [/* array of ConsultationResponse */]
}
```

#### GET /api/consultations/search
Search consultations by summary tags.

**Query Parameters:**
- `tags` (required): Comma-separated tags
- `limit` (default: 20)

**Response (200 OK):** Array of ConsultationResponse objects

#### GET /api/consultations/stats/doctor/{doctorId}
Get consultation statistics for a doctor.

**Authorization:** Doctor, Admin  
**Response (200 OK):**
```json
{
  "doctorId": 5,
  "totalConsultations": 150,
  "averageConfidence": 0.89,
  "uniquePatients": 42,
  "recentConsultations": 15
}
```

#### DELETE /api/consultations/{id}
Delete consultation (admin only).

**Authorization:** Admin  
**Response (204 No Content)**

---

## 4. PrescriptionsController

**Base Route:** `/api/prescriptions`  
**Authorization:** Requires authentication

### Endpoints

#### POST /api/prescriptions
Create a new prescription from a consultation.

**Authorization:** Doctor  
**Request Body:**
```json
{
  "consultationId": 25,
  "mongoDocumentId": "60d5p789f1b2c8a4e8f9e456"
}
```

**Response (201 Created):**
```json
{
  "id": 50,
  "consultationId": 25,
  "patientId": 10,
  "doctorId": 5,
  "mongoDocumentId": "60d5p789f1b2c8a4e8f9e456",
  "status": "Created",
  "sharedWithPharmacyId": null,
  "sharedAt": null,
  "createdAt": "2024-01-15T11:00:00Z"
}
```

**Features:**
- Validates consultation exists and belongs to authenticated doctor
- Automatically links patient and doctor from consultation
- Initial status: Created

#### GET /api/prescriptions/{id}
Get prescription details by ID.

**Response (200 OK):** Same as create response

#### GET /api/prescriptions
List prescriptions with pagination and filters.

**Query Parameters:**
- `patientId` (optional)
- `doctorId` (optional)
- `pharmacyId` (optional)
- `status` (optional): Created, Shared, Dispensed, Completed
- `page` (default: 1)
- `pageSize` (default: 20)

**Response (200 OK):**
```json
{
  "totalCount": 200,
  "pageSize": 20,
  "currentPage": 1,
  "prescriptions": [/* array of PrescriptionResponse */]
}
```

#### POST /api/prescriptions/{id}/share
Share prescription with a pharmacy.

**Authorization:** Doctor, Patient  
**Request Body:**
```json
{
  "pharmacyId": 3
}
```

**Response (200 OK):** Updated PrescriptionResponse with status "Shared"

**Features:**
- Validates pharmacy exists
- Updates status to "Shared"
- Records sharing timestamp

#### PATCH /api/prescriptions/{id}/status
Update prescription status (pharmacy workflow).

**Authorization:** Pharmacy, Doctor  
**Request Body:**
```json
{
  "status": "Dispensed"
}
```

**Response (200 OK):** Updated PrescriptionResponse

**Valid Status Transitions:**
- Created → Shared
- Shared → Dispensed
- Dispensed → Completed

#### GET /api/prescriptions/patient/{patientId}
Get prescriptions for a specific patient.

**Query Parameters:**
- `limit` (default: 50)

**Response (200 OK):** Array of PrescriptionResponse objects

#### GET /api/prescriptions/pharmacy/{pharmacyId}
Get prescriptions shared with a pharmacy.

**Authorization:** Pharmacy  
**Query Parameters:**
- `status` (optional)
- `limit` (default: 50)

**Response (200 OK):** Array of PrescriptionResponse objects

#### DELETE /api/prescriptions/{id}
Delete prescription (admin only).

**Authorization:** Admin  
**Response (204 No Content)**

---

## Common Features

### Error Handling
All endpoints return standard error responses:

```json
{
  "error": "Error message",
  "details": "Additional error details (if available)"
}
```

**Status Codes:**
- `200 OK` - Success
- `201 Created` - Resource created
- `204 No Content` - Success with no response body
- `400 Bad Request` - Invalid request data
- `401 Unauthorized` - Authentication required or invalid token
- `403 Forbidden` - Insufficient permissions
- `404 Not Found` - Resource not found
- `409 Conflict` - Resource already exists (e.g., duplicate phone)
- `500 Internal Server Error` - Server error

### Logging
All controllers include comprehensive logging:
- Request parameters
- Created/updated entity IDs
- Error details
- Authentication context

### Authorization
Controllers use role-based authorization:
- **Doctor**: Full access to patient/consultation/prescription management
- **Patient**: Can view own data, create own profile
- **Pharmacy**: Can view shared prescriptions, update status
- **Admin**: Full access to all endpoints, including delete operations

---

## Testing

### Test Script
Run the comprehensive test suite:

```powershell
.\Test-NewControllers.ps1 -ApiUrl "https://localhost:5000" -SkipSsl
```

**Test Coverage:**
1. Auth: Register (doctor/patient), login, get profile
2. Patients: Create, get, search, update
3. Consultations: Create, list, search by tags, get stats
4. Prescriptions: Create, share, update status, list

### Manual Testing with JWT
Generate a test JWT token:

```powershell
.\Generate-JwtToken.ps1 -Role "Doctor" -UserId "123"
```

Use the token in Swagger or curl:
```bash
curl -H "Authorization: Bearer {token}" \
     https://localhost:5000/api/patients/search?query=254
```

---

## Database Schema

### Key Relationships
```
User (1) ──→ (0..1) Doctor
User (1) ──→ (0..1) Patient
User (1) ──→ (0..1) Pharmacy

Patient (1) ──→ (0..*) Consultations
Doctor (1) ──→ (0..*) Consultations

Consultation (1) ──→ (0..*) Prescriptions
Patient (1) ──→ (0..*) Prescriptions
Doctor (1) ──→ (0..*) Prescriptions

Pharmacy (0..1) ──→ (0..*) Prescriptions (shared)
```

### Indexes
- `User`: Phone (unique), Email (unique)
- `Patient`: Phone, UserId
- `Consultation`: (PatientId, CreatedAt), (DoctorId, CreatedAt)
- `Prescription`: (PatientId, Status), (SharedWithPharmacyId, SharedAt)

---

## Next Steps

1. **Test All Endpoints** ✅
   - Run `Test-NewControllers.ps1`
   - Verify all status codes and responses

2. **Integration Testing**
   - Test with Flutter mobile app
   - Update API base URL from port 8000 to 5000
   - Verify authentication flow
   - Test patient/consultation/prescription workflows

3. **Documentation**
   - Add XML comments to controller methods
   - Configure Swagger UI with examples
   - Add authentication section to Swagger

4. **Deployment**
   - Update `appsettings.json` for production
   - Configure Cloud Run environment variables
   - Set up database connection string
   - Deploy Docker container

5. **Monitoring**
   - Review Serilog output for errors
   - Monitor JWT token expiration
   - Track API performance

---

## API Summary

| Controller | Endpoints | Features |
|------------|-----------|----------|
| **Auth** | 3 | Registration, login, profile, JWT tokens |
| **Patients** | 6 | CRUD, search, location, shadow accounts |
| **Consultations** | 7 | Create, list, search, stats, OCR linking |
| **Prescriptions** | 9 | Create, share, status workflow, pharmacy integration |

**Total:** 25 new endpoints across 4 controllers

All endpoints include proper:
- Authorization (role-based)
- Validation (DTOs with data annotations)
- Error handling (try-catch with logging)
- Response types (ProducesResponseType attributes)
- Pagination (where applicable)
- Filtering (by patient, doctor, status, etc.)
