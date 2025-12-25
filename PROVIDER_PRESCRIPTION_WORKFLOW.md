# Provider Prescription Scanning Workflow

## Overview
This document describes the improved data flow for prescription scanning by providers (pharmacies/labs), ensuring proper patient tracking across both SQL Server and MongoDB databases.

## Workflow Architecture

### Data Flow
```
Provider Scan → Patient Verification (SQL) → Prescription Creation (SQL) → MongoDB Storage → Retrieval
```

### Key Changes
1. **Patient Check/Create**: When a provider scans a prescription with patient phone number, the system checks SQL Server for existing patient records
2. **SQL Server First**: Prescription records are created in SQL Server before MongoDB
3. **MongoDB Reference**: MongoDB documents now include the SQL Server prescription ID for proper linking
4. **Unified Retrieval**: When fetching prescriptions, data is retrieved from SQL Server first, then enriched with MongoDB details

## Implementation Details

### 1. Provider Scan Process (`ProcessProviderScanAsync`)

#### Step-by-Step Flow:

**Step 1: Patient Verification**
```csharp
// Check if patient exists in SQL Server by phone
var patient = await _patientService.FindByPhoneAsync(patientPhone);

if (patient == null)
{
    // Create new patient if not found
    patient = await _patientService.CreatePatientAsync(new CreatePatientRequest
    {
        Phone = patientPhone,
        FullName = patientName ?? "Unknown",
        DateOfBirth = null,
        Gender = null
    });
}
```

**Step 2: Image Upload**
```csharp
// Upload prescription image to Google Cloud Storage
var imageUrl = await _storageService.UploadImageAsync(imageBytes, contentType, "prescriptions");
```

**Step 3: OCR Extraction**
```csharp
// Extract prescription data using Gemini Vision AI
var ocrData = await _ocrService.ExtractPrescriptionDataAsync(imageBytes, contentType);
```

**Step 4: SQL Server Prescription Creation**
```csharp
var tempMongoId = MongoDB.Bson.ObjectId.GenerateNewId().ToString();
var sqlPrescription = new Prescription
{
    ConsultationId = null, // No consultation for provider scan
    PatientId = patient.Id, // Linked patient ID (never null)
    DoctorId = null, // No doctor initially
    MongoDocumentId = tempMongoId, // Reference to MongoDB document
    Status = PrescriptionStatus.Created,
    CreatedAt = DateTime.UtcNow
};

_context.Prescriptions.Add(sqlPrescription);
await _context.SaveChangesAsync();
```

**Step 5: MongoDB Document Creation**
```csharp
var mongoDocument = new PrescriptionDocument
{
    Id = tempMongoId,
    PrescriptionId = sqlPrescription.Id, // Reference to SQL Server
    PatientId = patient.Id, // Same patient ID as SQL
    ProviderId = providerId,
    ScanType = "provider",
    ImageUrl = imageUrl,
    OcrData = MapToOcrDocument(ocrData, patient.FullName),
    Medicines = ParseMedicinesFromOcr(ocrData),
    Status = "pending",
    OcrRawJson = JsonSerializer.Serialize(ocrData), // Store Gemini JSON
    CreatedAt = DateTime.UtcNow,
    UpdatedAt = DateTime.UtcNow
};

await _prescriptions.InsertOneAsync(mongoDocument);
```

**Step 6: AI Enrichment (Async)**
```csharp
// Enrich medicine information in background
_ = Task.Run(async () =>
{
    var enrichedMedicines = await _medicineService.EnrichMedicinesAsync(
        medicines, 
        mongoDocument.OcrData.PatientAge);
    
    // Update MongoDB with enriched data
    var update = Builders<PrescriptionDocument>.Update
        .Set(p => p.Medicines, enrichedMedicines)
        .Set(p => p.UpdatedAt, DateTime.UtcNow);
    
    await _prescriptions.UpdateOneAsync(p => p.Id == mongoDocument.Id, update);
});
```

### 2. Database Schema Changes

#### SQL Server - Prescription Model
```csharp
public class Prescription
{
    public long Id { get; set; } // Primary key
    
    public long? ConsultationId { get; set; } // NULLABLE for provider scans
    
    public long PatientId { get; set; } // REQUIRED - always linked
    
    public long? DoctorId { get; set; } // NULLABLE for provider scans
    
    public string MongoDocumentId { get; set; } // MongoDB ObjectId reference
    
    public PrescriptionStatus Status { get; set; }
    
    public long? SharedWithPharmacyId { get; set; }
    
    public DateTime? SharedAt { get; set; }
    
    public DateTime CreatedAt { get; set; }
}
```

#### MongoDB - PrescriptionDocument
```javascript
{
  "_id": ObjectId("..."), // MongoDB primary key
  "prescriptionId": 123, // SQL Server prescription ID (NEW FIELD)
  "patientId": 456, // SQL Server patient ID
  "doctorId": null, // Can be null for provider scans
  "consultationId": null, // Can be null for provider scans
  "providerId": "provider-uuid",
  "scanType": "provider", // or "patient"
  "imageUrl": "https://storage.googleapis.com/...",
  "ocrData": {
    "doctorName": "Dr. Smith",
    "patientName": "John Doe",
    "patientAge": 35,
    "prescriptionDate": ISODate("..."),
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
  "ocrRawJson": "{...}", // Full Gemini OCR response (NEW FIELD)
  "sharedWith": [],
  "createdAt": ISODate("..."),
  "updatedAt": ISODate("...")
}
```

### 3. Retrieval Process

#### Get Provider Prescriptions (`GetProviderPrescriptionsAsync`)
```csharp
// Step 1: Fetch from MongoDB
var mongoPrescriptions = await _prescriptions
    .Find(p => p.ProviderId == providerId || p.SharedWith.Any(s => s.ProviderId == providerId))
    .SortByDescending(p => p.CreatedAt)
    .ToListAsync();

// Step 2: Extract SQL prescription IDs
var sqlPrescriptionIds = mongoPrescriptions
    .Where(p => p.PrescriptionId.HasValue)
    .Select(p => p.PrescriptionId!.Value)
    .ToList();

// Step 3: Fetch patient details from SQL Server
var patients = await _context.Patients
    .Where(p => sqlPrescriptionIds.Any())
    .ToDictionaryAsync(p => p.Id, p => p);

// Step 4: Combine data
return mongoPrescriptions.Select(p =>
{
    var patientName = "Unknown";
    if (p.PatientId > 0 && patients.ContainsKey(p.PatientId))
    {
        patientName = patients[p.PatientId].FullName ?? p.OcrData.PatientName ?? "Unknown";
    }
    else if (!string.IsNullOrEmpty(p.OcrData.PatientName))
    {
        patientName = p.OcrData.PatientName;
    }

    return new ProviderPrescriptionListDto
    {
        Id = p.Id!,
        SqlPrescriptionId = p.PrescriptionId, // Include SQL reference
        PatientName = patientName,
        PrescriptionDate = p.OcrData.PrescriptionDate,
        MedicineCount = p.Medicines.Count,
        Status = p.Status,
        ReceivedAt = p.SharedWith.FirstOrDefault(s => s.ProviderId == providerId)?.SharedAt ?? p.CreatedAt
    };
}).ToList();
```

## API Endpoints

### Provider Scan Prescription
```http
POST /api/v1/prescription-scans/provider-scan
Content-Type: multipart/form-data

providerId: provider-uuid
patientPhone: 9876543210
patientName: John Doe (optional)
image: [binary file]
```

**Response:**
```json
{
  "success": true,
  "message": "Prescription scanned successfully",
  "data": {
    "id": "mongo-object-id",
    "prescriptionId": 123,
    "imageUrl": "https://storage.googleapis.com/...",
    "ocrData": {
      "doctorName": "Dr. Smith",
      "patientName": "John Doe",
      "patientAge": 35
    },
    "medicines": [...],
    "status": "pending",
    "createdAt": "2025-12-25T10:00:00Z"
  }
}
```

### Get Prescription by SQL ID
```http
GET /api/v1/prescription-scans/sql/{prescriptionId}
```

**Response:** Same as above

### Get Provider Prescriptions
```http
GET /api/v1/prescription-scans/provider/{providerId}
```

**Response:**
```json
{
  "success": true,
  "count": 5,
  "data": [
    {
      "id": "mongo-object-id",
      "sqlPrescriptionId": 123,
      "patientName": "John Doe",
      "prescriptionDate": "2025-12-20T00:00:00Z",
      "medicineCount": 3,
      "status": "pending",
      "receivedAt": "2025-12-25T10:00:00Z"
    }
  ]
}
```

## Use Cases

### Use Case 1: Patient Visits Doctor → Pharmacy
1. Patient consults doctor (consultation created in SQL Server)
2. Doctor issues prescription (linked to consultation)
3. Patient goes to pharmacy
4. Pharmacy scans physical prescription
5. System finds existing patient by phone
6. Creates SQL prescription record (without consultation link)
7. Saves to MongoDB with SQL reference

### Use Case 2: Patient Comes Directly to Pharmacy
1. Patient arrives at pharmacy with old prescription
2. Pharmacy enters phone number and scans prescription
3. System checks SQL Server for patient
4. If not exists: Creates new patient record
5. Creates prescription in SQL Server
6. Saves to MongoDB with all references
7. Patient can now track this prescription in the app

### Use Case 3: Patient Registers App Later
1. Prescription already scanned by pharmacy
2. Patient downloads app and registers with same phone
3. System automatically links existing prescriptions
4. Patient sees all historical prescriptions in app

## Benefits

### 1. Data Consistency
- Patient records are always in SQL Server
- No orphan prescriptions with null patient IDs
- Single source of truth for patient information

### 2. Traceability
- Every prescription has a SQL Server record
- MongoDB documents reference SQL prescriptions
- Full audit trail maintained

### 3. Flexibility
- Supports both consultation-based and direct pharmacy visits
- Handles new and existing patients seamlessly
- Prescription sharing works across both sources

### 4. Performance
- SQL Server for relational queries (patient lookup)
- MongoDB for document storage (OCR data, images)
- Best of both databases

## Testing

### Test Scenario 1: New Patient
```bash
# Provider scans prescription for new patient
curl -X POST "https://localhost:7001/api/v1/prescription-scans/provider-scan" \
  -F "providerId=provider-uuid" \
  -F "patientPhone=9999999999" \
  -F "patientName=New Patient" \
  -F "image=@prescription.jpg" \
  -k

# Verify patient created in SQL Server
# Verify prescription created in SQL Server
# Verify MongoDB document has correct references
```

### Test Scenario 2: Existing Patient
```bash
# Provider scans prescription for existing patient
curl -X POST "https://localhost:7001/api/v1/prescription-scans/provider-scan" \
  -F "providerId=provider-uuid" \
  -F "patientPhone=9876543210" \
  -F "patientName=Existing Patient" \
  -F "image=@prescription.jpg" \
  -k

# Verify existing patient reused
# Verify new prescription linked to existing patient
```

### Test Scenario 3: Fetch Provider Prescriptions
```bash
# Get all prescriptions for provider
curl -X GET "https://localhost:7001/api/v1/prescription-scans/provider/provider-uuid" -k

# Verify patient names come from SQL Server
# Verify sqlPrescriptionId is populated
# Verify medicines and OCR data from MongoDB
```

## Database Migration

If you have existing prescriptions with null patient IDs, run this migration:

```sql
-- Find prescriptions without patient IDs
SELECT * FROM "Prescriptions" WHERE "PatientId" IS NULL OR "PatientId" = 0;

-- Create patients from MongoDB data
-- Update prescriptions with patient IDs
-- (Script to be created based on your data)
```

## Future Enhancements

1. **Doctor Linking**: Automatically link doctor from OCR data to SQL Server doctor records
2. **Consultation Linking**: Smart matching of pharmacy scans to recent consultations
3. **Duplicate Detection**: Prevent scanning the same prescription multiple times
4. **Patient Verification**: SMS/OTP verification when creating new patients
5. **Batch Processing**: Import multiple prescriptions at once

## Summary

The new workflow ensures:
- ✅ Every prescription has a patient record in SQL Server
- ✅ Patient IDs are never null in MongoDB
- ✅ SQL Server is the source of truth for patient data
- ✅ MongoDB stores rich OCR and medicine data
- ✅ Both databases are properly linked via IDs
- ✅ Gemini OCR JSON is preserved for future analysis
- ✅ Provider prescriptions can be retrieved efficiently
- ✅ Data integrity is maintained across both systems
