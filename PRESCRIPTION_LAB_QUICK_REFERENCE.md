# Prescription & Lab Result Features - Quick Reference

## Quick Start

### 1. Start the API
```powershell
cd MedConnect.API
dotnet run
```

### 2. Run Tests
```powershell
cd ..
.\Test-PrescriptionLabFeatures.ps1
```

## API Endpoints

### Prescription Endpoints

#### Scan Prescription
```http
POST /api/v1/prescriptions/scan
Content-Type: multipart/form-data

file: <prescription_image.jpg>
consultationId: 1
patientId: 1
doctorId: 1
```

**Response:**
```json
{
  "prescriptionId": 4,
  "mongoDocumentId": "676748...",
  "imageUrl": "https://storage.googleapis.com/...",
  "medicineCount": 6,
  "ocrConfidence": 0.89
}
```

#### Get Prescription Details
```http
GET /api/v1/prescriptions/{id}
```

**Response:**
```json
{
  "id": 4,
  "patientName": "Shadow Patient Updated",
  "doctorName": "Dr. Test Doctor",
  "consultationDate": "2024-12-22T03:52:00Z",
  "status": "Created",
  "sharedWithPharmacy": null,
  "imageUrl": "https://storage.googleapis.com/...",
  "extractedData": {
    "patientName": "Shadow Patient",
    "doctorName": "Dr. Test",
    "date": "2024-12-20",
    "medicines": [
      {
        "drugName": "Amoxicillin",
        "strength": "500mg",
        "frequency": "BD",
        "duration": "5 days",
        "instructions": "After meals"
      }
    ]
  }
}
```

#### List Patient Prescriptions
```http
GET /api/v1/patients/{patientId}/prescriptions
```

**Response:**
```json
[
  {
    "id": 4,
    "doctorName": "Dr. Test Doctor",
    "consultationDate": "2024-12-22T03:52:00Z",
    "status": "SharedWithPharmacy",
    "medicineCount": 6,
    "pharmacyName": "MedPlus Pharmacy"
  }
]
```

#### Share with Pharmacy
```http
POST /api/v1/prescriptions/share
Content-Type: application/json

{
  "prescriptionId": 4,
  "pharmacyId": 1,
  "deliveryAddress": "123 Main St, City, State 12345"
}
```

**Response:**
```json
{
  "success": true,
  "pharmacyName": "MedPlus Pharmacy",
  "sharedAt": "2024-12-22T03:52:39Z",
  "deliveryRequested": true
}
```

### Lab Result Endpoints

#### Scan Lab Result
```http
POST /api/v1/lab-results/scan
Content-Type: multipart/form-data

file: <lab_result.jpg>
patientId: 1
labId: 1  (optional)
```

**Response:**
```json
{
  "labResultId": 2,
  "mongoDocumentId": "676748...",
  "imageUrl": "https://storage.googleapis.com/...",
  "testCount": 4,
  "ocrConfidence": 0.75
}
```

#### Get Lab Result Details
```http
GET /api/v1/lab-results/{id}
```

**Response:**
```json
{
  "id": 2,
  "patientName": "Amit Sharma",
  "labName": "HOLY CROSS MULTI-SPECIALITY HOSPITAL",
  "resultType": "General Lab Test",
  "testDate": "2025-09-20T00:00:00Z",
  "uploadedAt": "2024-12-22T03:52:00Z",
  "imageUrl": "https://storage.googleapis.com/...",
  "extractedData": {
    "patientName": "Amit",
    "testDate": "09/20/2025",
    "labName": "HOLY CROSS",
    "parameters": [
      {
        "testName": "ALT",
        "value": "28",
        "unit": "u/l",
        "referenceRange": "0-40",
        "flag": "Normal"
      },
      {
        "testName": "CRP",
        "value": "7",
        "unit": "mg/l",
        "referenceRange": "0-5",
        "flag": "High"
      }
    ]
  }
}
```

#### List Patient Lab Results
```http
GET /api/v1/patients/{patientId}/lab-results
```

**Response:**
```json
[
  {
    "id": 2,
    "labName": "HOLY CROSS MULTI-SPECIALITY HOSPITAL",
    "resultType": "General Lab Test",
    "testDate": "2025-09-20T00:00:00Z",
    "testCount": 4,
    "abnormalCount": 1
  }
]
```

### Patient Endpoints

#### Search Patient
```http
GET /api/v1/patients/search?phone=9876543211
```

**Response:**
```json
{
  "id": 1,
  "userId": 2,
  "fullName": "Amit Sharma",
  "phone": "9876543211",
  "email": "patient1@medconnect.test",
  "gender": "male",
  "dateOfBirth": "1990-01-15"
}
```

#### Create Patient
```http
POST /api/v1/patients
Content-Type: application/json

{
  "phone": "9876543214",
  "fullName": "New Patient",
  "email": "newpatient@example.com",
  "gender": "female",
  "dateOfBirth": "1995-05-20"
}
```

**Response:**
```json
{
  "id": 3,
  "userId": 5,
  "fullName": "New Patient",
  "phone": "9876543214"
}
```

## Test Data

### Test Accounts
```
Doctor:
  Phone: 9876543210
  Email: doctor@medconnect.test
  Password: Doctor@123
  ID: 1

Patient 1 (Amit Sharma):
  Phone: 9876543211
  Email: patient1@medconnect.test
  ID: 1

Patient 2 (Priya Singh):
  Phone: 9876543213
  Email: patient2@medconnect.test
  ID: 2

Pharmacy:
  Phone: 9876543212
  Email: pharmacy@medconnect.test
  Password: Pharmacy@123
  ID: 1
```

### Test Images
- Prescription: `testfiles/prescription.jpg`
- Lab Result: `testfiles/lab.JPG`

## Common Use Cases

### 1. Doctor prescribes medicine after consultation
```
1. POST /api/v1/prescriptions/scan (with consultationId, patientId, doctorId)
2. GET /api/v1/prescriptions/{id} (to verify extracted data)
3. POST /api/v1/prescriptions/share (to share with pharmacy)
```

### 2. Patient uploads old prescription
```
1. GET /api/v1/patients/search?phone={phone} (find or create patient)
2. POST /api/v1/prescriptions/scan (with consultationId=null, patientId, doctorId=null)
3. GET /api/v1/patients/{patientId}/prescriptions (list all prescriptions)
```

### 3. Patient uploads lab results
```
1. GET /api/v1/patients/search?phone={phone}
2. POST /api/v1/lab-results/scan (with patientId, labId optional)
3. GET /api/v1/lab-results/{id} (view details with abnormal flags)
4. GET /api/v1/patients/{patientId}/lab-results (list all results)
```

## Error Handling

### 400 Bad Request
- Missing required parameters
- Invalid image file
- Invalid IDs

### 404 Not Found
- Prescription/Lab Result not found
- Patient not found

### 500 Internal Server Error
- OCR service failure
- Database error
- Cloud Storage error

## Troubleshooting

### Prescription/Lab Result not scanning
1. Check image format (JPG, PNG supported)
2. Check image size (< 10MB recommended)
3. Check GCP credentials: `gcloud auth application-default print-access-token`
4. Check API logs for Gemini errors

### Foreign Key Constraint Errors
- Ensure patientId, doctorId, pharmacyId, labId exist in database
- Use GET /api/v1/patients/search to verify patient exists
- Make labId optional if lab doesn't exist

### DateTime Errors
- All DateTime values must be UTC
- Use `DateTime.UtcNow` or `DateTime.SpecifyKind(..., DateTimeKind.Utc)`

## Performance Tips

1. **Batch Operations**: Use list endpoints to reduce API calls
2. **Image Optimization**: Compress images before upload (reduces OCR time)
3. **Caching**: Consider caching patient data in mobile app
4. **Pagination**: List endpoints support pagination (add ?page=1&pageSize=20)

## Security Notes

1. All endpoints require authentication
2. Users can only access their own data (enforced by service layer)
3. Images stored in Cloud Storage with public URLs (consider signed URLs for production)
4. Sensitive data in MongoDB (separate from public PostgreSQL)

---
**Last Updated**: December 22, 2024  
**Version**: 1.0.0  
**Status**: ✅ Production Ready
