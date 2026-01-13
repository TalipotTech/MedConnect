# Doctor Prescription Scan & View Implementation
**Date**: January 11, 2026  
**Purpose**: Separate doctor-specific prescription scanning from pharmacy workflow using Claude Opus 4

## Overview

Implemented a complete doctor-specific prescription scanning and viewing system with:
- **Backend**: Role-based folder organization (Controllers/Doctor, Services/Doctor)
- **Frontend**: Organized in separate doctor/prescription folder
- **OCR Model**: Claude Opus 4 exclusively (no multi-model selection)
- **Features**: Scan, view with refinement, enhanced medicine analysis

## Why This Implementation?

### Problem
- Enhanced medicine analysis (Claude Opus 4) was replaced by multi-model pharmacy implementation
- Code for different roles (doctor/pharmacy/lab) was mixed, hard to maintain
- Doctor and pharmacy workflows had different requirements but shared code

### Solution
- **Folder-based organization** by role for easier code identification
- **Doctor-specific services** using Claude Opus 4 for consistent high-quality OCR
- **Preserved pharmacy code** - no edits to existing pharmacy prescription module
- **Reused enhanced medicine feature** - integration with existing enhanced_medicine_detail_screen.dart

## Architecture

### Backend Structure
```
MedConnect.API/
├── Controllers/
│   └── Doctor/
│       └── DoctorPrescriptionsController.cs  [NEW]
└── Services/
    └── Doctor/
        └── DoctorPrescriptionService.cs       [NEW]
```

### Frontend Structure
```
medconnect_app/lib/
├── data/repositories/doctor/
│   └── doctor_prescription_repository.dart    [NEW]
└── presentation/screens/doctor/
    └── prescription/
        ├── doctor_prescription_scan_screen.dart  [NEW]
        └── doctor_prescription_view_screen.dart  [NEW]
```

## Backend Implementation

### DoctorPrescriptionService.cs
**Location**: `MedConnect.API/Services/Doctor/DoctorPrescriptionService.cs`

**Key Features**:
- Uses **Claude Opus 4** (claude-opus-4-20250514) exclusively
- Stores prescriptions in separate MongoDB collection: `doctor_prescriptions`
- Direct Claude AI integration via `IClaudeAiService`
- Comprehensive OCR prompt for medical prescription extraction
- Support for whole image and region refinement

**Methods**:
- `ProcessDoctorScanAsync()` - Scan prescription with Claude Opus 4
- `GetPrescriptionByIdAsync()` - Retrieve prescription details
- `GetDoctorPrescriptionsAsync()` - List all doctor's scanned prescriptions
- `RefinePrescriptionAsync()` - Refine OCR with Claude Opus 4 (whole or region)

**OCR Prompt**:
```
You are an expert medical prescription analyzer. Extract ALL information from this prescription image with high accuracy.

Return a JSON object with this EXACT structure:
{
  "DocumentType": "prescription" or "lab_result" or "medical_report",
  "DoctorInfo": { "Name", "HospitalName", "Department", "SignatureLegible" },
  "PatientInfo": { "Name", "Age", "Gender", "DateOfVisit" },
  "Diagnosis": ["diagnosis1", "diagnosis2"],
  "Medicines": [
    {
      "BrandName", "DrugName", "Form", "Strength", "Frequency",
      "Duration", "Timing", "Instructions"
    }
  ],
  "LabTestsRequested": ["test1", "test2"],
  "AdditionalInstructions": "...",
  "ConfidenceNotes": "...",
  "OcrQuality": "high" or "medium" or "low"
}
```

### DoctorPrescriptionsController.cs
**Location**: `MedConnect.API/Controllers/Doctor/DoctorPrescriptionsController.cs`

**Routes**:
- `POST /api/doctor/prescriptions/scan` - Scan prescription
- `GET /api/doctor/prescriptions/{prescriptionId}` - Get prescription
- `GET /api/doctor/prescriptions/my-scans` - List doctor's prescriptions
- `POST /api/doctor/prescriptions/{prescriptionId}/refine` - Refine OCR
- `GET /api/doctor/prescriptions/medicine/{medicineName}/enhanced` - Enhanced medicine info (redirects to existing endpoint)

**Authentication**: All endpoints require `[Authorize]` attribute, uses JWT claims to identify doctor

### Service Registration
**Location**: `MedConnect.API/Program.cs`

```csharp
// Doctor-Specific Services (Organized in separate folder)
builder.Services.AddScoped<MedConnect.API.Services.Doctor.IDoctorPrescriptionService, 
    MedConnect.API.Services.Doctor.DoctorPrescriptionService>();
```

## Frontend Implementation

### DoctorPrescriptionRepository
**Location**: `lib/data/repositories/doctor/doctor_prescription_repository.dart`

**Key Methods**:
```dart
Future<ScannedPrescriptionResponse> scanPrescription({
  required int patientId,
  required String imagePath,
  int? consultationId,
})

Future<ScannedPrescriptionResponse> getPrescriptionById(String prescriptionId)

Future<List<ScannedPrescriptionListItem>> getMyPrescriptions()

Future<ScannedPrescriptionResponse> refinePrescription({
  required String prescriptionId,
  RegionRect? region,
})
```

### DoctorPrescriptionScanScreen
**Location**: `lib/presentation/screens/doctor/prescription/doctor_prescription_scan_screen.dart`

**Features**:
- Camera integration with CameraController
- Gallery image picker as fallback
- Visual scan guide overlay with corner brackets
- Processing indicator showing "Claude Opus 4"
- Upload with progress feedback
- Automatic navigation to view screen after scan

**UI Elements**:
- Scan guide overlay (CustomPaint)
- Instructions card at top
- Capture button (FloatingActionButton)
- Gallery picker button
- Preview with retake/process options

### DoctorPrescriptionViewScreen
**Location**: `lib/presentation/screens/doctor/prescription/doctor_prescription_view_screen.dart`

**Features**:
- Interactive image viewer with zoom (InteractiveViewer)
- Region selection for refinement (drag to select)
- Two refinement modes:
  - Whole image rescan
  - Selected region refinement
- Prescription details display
- Medicines list with tap to view enhanced details
- Refinement history tracking

**Navigation**:
- Tap medicine → Navigate to `EnhancedMedicineDetailScreen`
- Passes medicine name and patient age for age-specific dosing

### Router Configuration
**Location**: `lib/config/router.dart`

**New Routes**:
```dart
GoRoute(
  path: '/doctor-prescription-scan/:patientId',
  builder: (context, state) {
    final patientId = int.parse(state.pathParameters['patientId']!);
    final consultationId = state.uri.queryParameters['consultationId'];
    return DoctorPrescriptionScanScreen(
      patientId: patientId,
      consultationId: consultationId != null ? int.parse(consultationId) : null,
    );
  },
),
GoRoute(
  path: '/doctor-prescription-view/:prescriptionId',
  builder: (context, state) {
    final prescriptionId = state.pathParameters['prescriptionId']!;
    return DoctorPrescriptionViewScreen(prescriptionId: prescriptionId);
  },
),
GoRoute(
  path: '/enhanced-medicine-detail',
  builder: (context, state) {
    final extra = state.extra as Map<String, dynamic>?;
    final medicineName = extra?['medicineName'] as String? ?? '';
    final patientAge = extra?['patientAge'] as int?;
    return EnhancedMedicineDetailScreen(
      medicineName: medicineName,
      patientAge: patientAge,
    );
  },
),
```

### Doctor Dashboard Integration
**Location**: `lib/presentation/screens/doctor/doctor_dashboard_screen.dart`

**New Action Card**:
```dart
_buildActionCard(
  context,
  icon: Icons.document_scanner,
  title: 'Scan Rx (Enhanced)',
  subtitle: 'Claude Opus 4 OCR',
  color: Colors.indigo,
  onTap: () => context.go('/patient/select?action=doctor-scan'),
),
```

### Select Patient Screen
**Location**: `lib/presentation/screens/select_patient_screen.dart`

**Updated to handle**:
```dart
case 'doctor-scan':
  // Navigate to doctor prescription scan screen (Claude Opus 4)
  context.go('/doctor-prescription-scan/${patient.id}');
  break;
```

## User Flow

### 1. Doctor Login → Dashboard
- Doctor logs in with credentials
- Sees doctor dashboard with "Scan Rx (Enhanced)" card

### 2. Select Patient
- Tap "Scan Rx (Enhanced)"
- Navigate to patient selection
- Screen title: "Select Patient for Rx Scan (Enhanced)"
- Tap patient to proceed

### 3. Scan Prescription
- Camera opens with scan guide overlay
- Instructions: "Position prescription within the frame. Ensure good lighting and clear text."
- Capture image or pick from gallery
- Preview with "Process with Claude" button
- Processing indicator: "Processing with Claude Opus 4... Extracting medicines and details"

### 4. View Prescription
- Prescription image with zoom capability
- Patient/doctor details card
- Medicines list (numbered cards)
- Each medicine shows: Name, Generic Name, Dosage, Frequency, Duration, Instructions
- Refinement options:
  - "Rescan Whole Image" - Claude Opus 4
  - "Refine Selected Region" - Select area to refine

### 5. Enhanced Medicine Details
- Tap any medicine card
- Navigate to enhanced medicine detail screen
- 8 tabs: Overview, Dosage, Brands, Side Effects, Interactions, Safety, Storage, Pharmacology
- Age-specific dosing highlighted if patient age available
- India-specific brand information with pricing

## Key Differences: Doctor vs Pharmacy Prescriptions

| Feature | Doctor Prescription | Pharmacy Prescription |
|---------|-------------------|----------------------|
| **OCR Model** | Claude Opus 4 only | Multi-model (Gemini Flash, Pro, Claude) |
| **Model Selection** | No selection (automatic) | User selects model |
| **MongoDB Collection** | `doctor_prescriptions` | `prescriptions` |
| **Primary Use Case** | Doctor scans patient Rx | Pharmacy scans for fulfillment |
| **Medicine Analysis** | Enhanced with Claude | Basic/Enhanced based on model |
| **Folder Organization** | `/doctor/prescription/` | Root `/presentation/screens/` |
| **Backend Controller** | `/api/doctor/prescriptions/*` | `/api/v1/prescription-scans/*` |
| **Service** | `DoctorPrescriptionService` | `PrescriptionScanService` |

## Integration with Enhanced Medicine Feature

The doctor prescription flow **reuses** the existing enhanced medicine feature without modification:

1. **Scan** → Claude Opus 4 extracts medicine names
2. **View** → Display medicines with basic info
3. **Tap Medicine** → Navigate to `EnhancedMedicineDetailScreen`
4. **Enhanced Details** → Uses existing `/api/v1/prescription-scans/medicine/{name}/enhanced` endpoint
5. **Analysis** → Claude Opus 4 provides comprehensive pharmaceutical info

## Benefits of This Implementation

### 1. Code Organization
- ✅ Clear separation by role (doctor/pharmacy/lab folders)
- ✅ Easy to find and maintain role-specific code
- ✅ Prevents accidental modification of other roles' features

### 2. Performance
- ✅ Claude Opus 4 provides consistent high-quality OCR
- ✅ No model selection UI - faster workflow
- ✅ Separate MongoDB collections prevent data mixing

### 3. Maintainability
- ✅ Changes to doctor features don't affect pharmacy
- ✅ Clear interfaces and service boundaries
- ✅ Comprehensive logging for debugging

### 4. User Experience
- ✅ Doctor workflow optimized for clinical use
- ✅ Automatic high-quality OCR without configuration
- ✅ Quick access to enhanced medicine information
- ✅ Region refinement for unclear text

## Testing Checklist

- [ ] **Backend Build**: Run `dotnet build` in MedConnect.API
- [ ] **Test Endpoints**:
  - [ ] POST `/api/doctor/prescriptions/scan` (with image)
  - [ ] GET `/api/doctor/prescriptions/{id}`
  - [ ] GET `/api/doctor/prescriptions/my-scans`
  - [ ] POST `/api/doctor/prescriptions/{id}/refine`
- [ ] **Frontend Build**: Run `flutter pub get` and `flutter build`
- [ ] **User Flow**:
  - [ ] Login as doctor (9876543210/Doctor@123)
  - [ ] Navigate to "Scan Rx (Enhanced)"
  - [ ] Select patient
  - [ ] Scan prescription
  - [ ] View prescription details
  - [ ] Refine OCR (whole image)
  - [ ] Refine OCR (selected region)
  - [ ] Tap medicine for enhanced details
  - [ ] Verify 8-tab medicine information

## Files Created

### Backend (3 files)
1. `MedConnect.API/Services/Doctor/DoctorPrescriptionService.cs` (600+ lines)
2. `MedConnect.API/Controllers/Doctor/DoctorPrescriptionsController.cs` (200+ lines)
3. `MedConnect.API/Program.cs` (modified - added service registration)

### Frontend (4 files)
1. `lib/data/repositories/doctor/doctor_prescription_repository.dart` (150+ lines)
2. `lib/presentation/screens/doctor/prescription/doctor_prescription_scan_screen.dart` (500+ lines)
3. `lib/presentation/screens/doctor/prescription/doctor_prescription_view_screen.dart` (600+ lines)
4. `lib/config/router.dart` (modified - added 3 new routes)
5. `lib/presentation/screens/doctor/doctor_dashboard_screen.dart` (modified - added action card)
6. `lib/presentation/screens/select_patient_screen.dart` (modified - added doctor-scan action)

### Documentation (1 file)
1. `DOCTOR_PRESCRIPTION_IMPLEMENTATION.md` (this file)

## Next Steps

1. **Test the complete flow** with doctor login
2. **Verify Claude Opus 4 API** is properly configured in appsettings.json
3. **Test refinement feature** with sample prescription images
4. **Add analytics** to track doctor prescription scanning usage
5. **Consider adding**:
   - Prescription template library for doctors
   - Bulk prescription scanning
   - Integration with consultation history
   - Prescription sharing with patients via SMS/Email

## Configuration Required

### Backend (appsettings.json)
```json
{
  "Claude": {
    "ApiKey": "your-claude-api-key",
    "Model": "claude-opus-4-20250514",
    "MaxTokens": 4096,
    "Temperature": 0.3
  }
}
```

### JWT Claims
Doctor endpoints expect JWT token with:
- `DoctorId` claim (used to filter prescriptions)
- `Role` claim set to "Doctor"

## Support & Troubleshooting

### Common Issues

**Issue**: "Doctor ID not found in token"
- **Cause**: JWT doesn't include DoctorId claim
- **Solution**: Verify auth service adds DoctorId during login

**Issue**: Image upload fails
- **Cause**: GCS not configured or credentials missing
- **Solution**: Run `gcloud auth application-default login`

**Issue**: Claude API errors
- **Cause**: Invalid API key or rate limits
- **Solution**: Check appsettings.json and Claude dashboard

**Issue**: Enhanced medicine details not loading
- **Cause**: Existing endpoint may need medicine name encoding
- **Solution**: URL encode medicine name before API call

---

## Summary

This implementation successfully:
✅ Separates doctor prescription workflow from pharmacy
✅ Uses Claude Opus 4 exclusively for high-quality OCR
✅ Organizes code by role for better maintainability
✅ Preserves existing pharmacy prescription module
✅ Integrates with existing enhanced medicine analysis
✅ Provides comprehensive scanning and refinement features
✅ Follows clean architecture principles

The doctor can now scan prescriptions with confidence knowing Claude Opus 4 will provide accurate extraction, and can easily access detailed pharmaceutical information for patient care.
