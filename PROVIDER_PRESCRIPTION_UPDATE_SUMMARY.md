# Provider Prescription Workflow - Updated Implementation Summary

## Changes Made

### 1. New Database Models Created

#### ProviderPrescription.cs
- **Table:** `provider_prescriptions`
- **Purpose:** Store provider-scanned prescription metadata
- **Key Fields:**
  - `Id`: Auto-generated primary key
  - `ConsultationId`: Nullable - links to consultation if available
  - `PatientId`: Links to patients table
  - `DoctorId`: Nullable - links to doctor if available
  - `DoctorName`: Text field for doctor name (optional)
  - `PatientName`: Patient name from form
  - `PatientPhoneNo`: Patient phone number
  - `ClinicId`: Nullable - links to clinic if available
  - `ClinicName`: Text field for clinic name (optional)
  - `MedicineForWhom`: "self" or "others" (default: "self")
  - `MongoDocumentId`: Reference to MongoDB document
  - `JsonDocsId`: Reference to JsonDocs table
  - `Status`: Prescription status
  - `CreatedAt`: Timestamp

#### OcrJsonDocument.cs
- **Table:** `JsonDocs`
- **Purpose:** Store raw OCR JSON data from Vertex AI
- **Key Fields:**
  - `Id`: Auto-generated primary key
  - `Log`: JSON string containing OCR extraction results
  - `JsonDocumentId`: MongoDB document ID reference

### 2. Updated PrescriptionScanService

#### New Workflow:
1. **Patient Check/Create** - Verify patient exists in SQL Server
2. **Image Upload** - Upload to Google Cloud Storage
3. **OCR Extraction** - Extract data using Gemini Vertex AI
4. **Save to JsonDocs** - Store raw OCR JSON with MongoDB reference
5. **Save to provider_prescriptions** - Create SQL Server record with all links
6. **Save to MongoDB** - Create MongoDB document with enriched data
7. **AI Enrichment** - Asynchronously enrich medicine data

#### New Parameters:
- `doctorName` (optional) - Doctor's name
- `clinicName` (optional) - Clinic/hospital name
- `medicineForWhom` (optional) - "self" or "others"

### 3. Updated API Controller

**POST /api/v1/prescription-scans/provider-scan**

New form parameters:
```
providerId: string (required)
patientPhone: string (required)
patientName: string (optional)
doctorName: string (optional)       <- NEW
clinicName: string (optional)       <- NEW
medicineForWhom: string (optional)  <- NEW ("self" or "others")
image: file (required)
```

### 4. Updated Flutter UI

**provider_scan_screen.dart**

New form fields added:
- **Doctor Name** (optional text field)
- **Clinic Name** (optional text field)
- **Medicine For** (dropdown: "Self" or "Others")

All fields properly wired to API call.

## Data Flow Diagram

```
Provider Scan Request
        ↓
1. Check/Create Patient (SQL Server: patients table)
        ↓
2. Upload Image (Google Cloud Storage)
        ↓
3. Extract OCR Data (Vertex AI Gemini)
        ↓
4. Save OCR JSON
   ├─→ JsonDocs.Log = JSON string
   └─→ JsonDocs.JsonDocumentId = MongoDB ID
        ↓
5. Create Provider Prescription
   ├─→ provider_prescriptions.PatientId = Patient ID
   ├─→ provider_prescriptions.DoctorName = Form input
   ├─→ provider_prescriptions.ClinicName = Form input
   ├─→ provider_prescriptions.MedicineForWhom = Form input
   ├─→ provider_prescriptions.MongoDocumentId = MongoDB ID
   ├─→ provider_prescriptions.JsonDocsId = JsonDocs.Id
   └─→ provider_prescriptions.Status = "Created"
        ↓
6. Create MongoDB Document
   ├─→ PrescriptionDocument.Id = MongoDB ID
   ├─→ PrescriptionDocument.PrescriptionId = provider_prescriptions.Id
   ├─→ PrescriptionDocument.OcrData = Extracted data
   ├─→ PrescriptionDocument.Medicines = Parsed medicines
   └─→ PrescriptionDocument.OcrRawJson = OCR JSON
        ↓
7. AI Enrichment (Async)
   └─→ Enhance medicine data with AI
```

## Database Schema Relationships

```sql
-- Links between tables:

patients.Id 
  ← provider_prescriptions.PatientId

JsonDocs.Id 
  ← provider_prescriptions.JsonDocsId

provider_prescriptions.MongoDocumentId 
  → MongoDB.PrescriptionDocument._id

JsonDocs.JsonDocumentId 
  → MongoDB.PrescriptionDocument._id

provider_prescriptions.Id 
  ← MongoDB.PrescriptionDocument.prescriptionId
```

## Testing

### Test Provider Scan with New Fields

**PowerShell:**
```powershell
$form = @{
    providerId = "provider-mvp"
    patientPhone = "9876543210"
    patientName = "John Doe"
    doctorName = "Dr. Smith"
    clinicName = "City Hospital"
    medicineForWhom = "self"
    image = Get-Item "prescription.jpg"
}

Invoke-RestMethod -Uri "https://localhost:7001/api/v1/prescription-scans/provider-scan" `
    -Method Post `
    -Form $form `
    -SkipCertificateCheck
```

**cURL:**
```bash
curl -X POST "https://localhost:7001/api/v1/prescription-scans/provider-scan" \
  -F "providerId=provider-mvp" \
  -F "patientPhone=9876543210" \
  -F "patientName=John Doe" \
  -F "doctorName=Dr. Smith" \
  -F "clinicName=City Hospital" \
  -F "medicineForWhom=self" \
  -F "image=@prescription.jpg" \
  -k
```

### Verify Data in SQL Server

```sql
-- Check provider_prescriptions table
SELECT TOP 10 
    pp.Id,
    pp.PatientId,
    pp.PatientName,
    pp.DoctorName,
    pp.ClinicName,
    pp.MedicineForWhom,
    pp.MongoDocumentId,
    pp.JsonDocsId,
    pp.Status,
    pp.CreatedAt
FROM provider_prescriptions pp
ORDER BY pp.CreatedAt DESC;

-- Check JsonDocs table
SELECT TOP 10
    jd.Id,
    jd.JsonDocumentId,
    LEFT(jd.Log, 100) AS OcrJsonPreview
FROM JsonDocs jd
ORDER BY jd.Id DESC;

-- Join to see complete picture
SELECT 
    pp.Id AS PrescriptionId,
    pp.PatientName,
    pp.DoctorName,
    pp.ClinicName,
    pp.MedicineForWhom,
    jd.Id AS JsonDocsId,
    pp.MongoDocumentId
FROM provider_prescriptions pp
LEFT JOIN JsonDocs jd ON pp.JsonDocsId = jd.Id
ORDER BY pp.CreatedAt DESC;
```

### Verify Data in MongoDB

```javascript
// Check MongoDB documents
db.prescriptions.find({
  scanType: "provider",
  prescriptionId: { $exists: true }
}).sort({ createdAt: -1 }).limit(10);

// Verify links
db.prescriptions.aggregate([
  { $match: { scanType: "provider" } },
  { $project: {
      _id: 1,
      prescriptionId: 1,
      patientId: 1,
      providerId: 1,
      "ocrData.doctorName": 1,
      "medicines": { $size: "$medicines" },
      createdAt: 1
  }},
  { $sort: { createdAt: -1 } },
  { $limit: 10 }
]);
```

## Flutter UI Fields

### Form Layout

```
┌──────────────────────────────────────┐
│ Patient Information                  │
├──────────────────────────────────────┤
│ 📱 Patient Phone *                   │
│ [10-digit number]                    │
│                                      │
│ 👤 Patient Name (Optional)           │
│ [Full name]                          │
│                                      │
│ 🏥 Doctor Name (Optional)            │
│ [Prescribing doctor]                 │
│                                      │
│ 🏥 Clinic Name (Optional)            │
│ [Clinic or hospital]                 │
│                                      │
│ 👥 Medicine For                      │
│ [Dropdown: Self / Others]            │
└──────────────────────────────────────┘

┌──────────────────────────────────────┐
│ Prescription Image                   │
├──────────────────────────────────────┤
│ [Image preview or upload button]     │
└──────────────────────────────────────┘

[Upload Prescription]
```

## Benefits of New Design

### 1. Complete Data Storage
- ✅ Raw OCR JSON preserved in JsonDocs
- ✅ Structured data in provider_prescriptions
- ✅ Enriched data in MongoDB
- ✅ All tables properly linked via IDs

### 2. Flexible Metadata
- ✅ Doctor name captured even without doctor ID
- ✅ Clinic name captured even without clinic ID
- ✅ Medicine purpose tracked (self/others)
- ✅ All fields optional for flexibility

### 3. Complete Traceability
- ✅ Can trace from SQL → MongoDB
- ✅ Can trace from MongoDB → SQL
- ✅ Can retrieve original OCR JSON
- ✅ Multiple reference points for data integrity

### 4. Better Reporting
- ✅ Can query by doctor name (text search)
- ✅ Can query by clinic name (text search)
- ✅ Can filter by medicine purpose
- ✅ Can analyze OCR accuracy from raw JSON

## Migration Notes

### Existing Data
- Old prescriptions in `prescriptions` table remain unchanged
- New provider scans use `provider_prescriptions` table
- Both tables can coexist
- Future: Can migrate old data to new structure if needed

### Tables Created
```sql
-- Already created via your script:
CREATE TABLE dbo.JsonDocs (...)
CREATE TABLE dbo.provider_prescriptions (...)
CREATE PROCEDURE dbo.UpsertProviderPrescriptions (...)
```

### EF Core Models
- Models added to MedConnectDbContext
- No migration needed (tables already exist)
- EF Core will map to existing tables

## API Response Example

```json
{
  "success": true,
  "message": "Prescription scanned successfully",
  "data": {
    "id": "67a1b2c3d4e5f6789012345",
    "prescriptionId": 123,
    "imageUrl": "https://storage.googleapis.com/medconnect-images/...",
    "ocrData": {
      "doctorName": "Dr. Smith",
      "patientName": "John Doe",
      "patientAge": 35,
      "prescriptionDate": "2025-12-20T00:00:00Z",
      "diagnosis": "Hypertension",
      "confidence": 0.92
    },
    "medicines": [
      {
        "name": "Amlodipine",
        "genericName": "Amlodipine",
        "dosage": "5mg",
        "frequency": "Once daily",
        "duration": "30 days",
        "instructions": "Take with food",
        "aiEnriched": true
      }
    ],
    "status": "pending",
    "createdAt": "2025-12-25T12:00:00Z"
  }
}
```

## Files Modified

### Backend
1. ✅ `Models/ProviderPrescription.cs` - New model
2. ✅ `Data/MedConnectDbContext.cs` - Added DbSets
3. ✅ `Services/PrescriptionScanService.cs` - Updated workflow
4. ✅ `Controllers/PrescriptionScanController.cs` - Added parameters

### Frontend
1. ✅ `lib/screens/provider_scan_screen.dart` - Added form fields

## Next Steps

1. ✅ Build successful - All code compiles
2. ⏳ Test API with new fields
3. ⏳ Test Flutter UI
4. ⏳ Verify data in all three storage locations:
   - SQL Server: provider_prescriptions
   - SQL Server: JsonDocs
   - MongoDB: prescriptions collection
5. ⏳ Test retrieval and display of scanned prescriptions

## Summary

The provider prescription scanning system now uses:
- **provider_prescriptions** table for structured SQL data
- **JsonDocs** table for raw OCR JSON storage
- **MongoDB** for enriched prescription documents
- All three properly linked via reference IDs
- Enhanced UI with optional doctor, clinic, and purpose fields

All changes are backward compatible and ready for testing! 🎉
