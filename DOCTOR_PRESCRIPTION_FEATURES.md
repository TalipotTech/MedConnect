# Doctor Prescription Features - Complete Guide

## Overview
Doctor-specific prescription scanning ("Advanced scanning") with Gemini OCR and enhanced medicine information from the configured advanced model.

## Models (configured, not hardcoded)
No model name is hardcoded in the app or in this feature's code. The API picks them from configuration; the app shows "Advanced scanning".

| Step | Config key (env override) | Current value |
|---|---|---|
| Scan (OCR) | `VertexAI:FlashModel` (`VertexAI__FlashModel`) | `gemini-3.7-flash` |
| Refine (whole image or region) | `VertexAI:ProModel` (`VertexAI__ProModel`) | `gemini-3.1-pro-preview` |
| Enhanced medicine details (8 tabs) | `Prescriptions:EnhancedMedicineModel` (`Prescriptions__EnhancedMedicineModel`) picks the tier; the tier's id comes from `Claude:Models:<Tier>:Name` | `ClaudeOpus` → `claude-opus-5-5` |

Enhanced details cached from a different model (for example the earlier Haiku default) are fetched again with the configured model and saved as a new version. The model actually used is shown as the data source (`<model> (fresh)` / `<model> (cached)`) and stored in each refinement's history entry.

## Key Difference from Pharmacy Workflow
- **OCR Strategy**: configured Gemini flash model (scan) + pro model (refinement) - SAME AS PHARMACY
- **Medicine Info**: configured advanced model via the existing enhanced medicine endpoint
- **Collections**: `doctor_prescriptions` (separate from pharmacy's `prescriptions`)
- **Organization**: All doctor features in dedicated folders

---

## Backend Files

### 1. Service Layer
**File**: `MedConnect.API/Services/Doctor/DoctorPrescriptionService.cs`
- **Purpose**: Handles doctor prescription scanning logic
- **OCR**: Uses `IGeminiOcrService` with the configured flash model for the initial scan
- **Refinement**: Uses the configured pro model (whole image or region)
- **Medicine Info**: Uses `IMedicineInfoService` for enhanced details from the configured advanced model
- **Key Methods**:
  - `ProcessDoctorScanAsync()` - Initial scan (flash model)
  - `RefinePrescriptionAsync()` - Refinement (pro model)
  - `GetDoctorPrescriptionByIdAsync()` - Retrieve by ID
  - `GetMyPrescriptionsAsync()` - Get all scans by logged-in doctor

### 2. Controller Layer
**File**: `MedConnect.API/Controllers/Doctor/DoctorPrescriptionsController.cs`
- **Base Route**: `/api/doctor/prescriptions`
- **Endpoints**:
  - `POST /scan` - Scan new prescription
  - `GET /{prescriptionId}` - Get prescription by ID
  - `GET /my-scans` - Get all doctor's scans
  - `POST /{prescriptionId}/refine` - Refine OCR (whole or region)
- **Authentication**: JWT with DoctorId claim

### 3. Service Registration
**File**: `MedConnect.API/Program.cs`
- **Registration**: `builder.Services.AddScoped<IDoctorPrescriptionService, DoctorPrescriptionService>()`
- **Location**: Look for "Doctor Services" comment section

---

## Frontend Files

### 1. Repository Layer
**File**: `lib/data/repositories/doctor/doctor_prescription_repository.dart`
- **Purpose**: API client for doctor prescription endpoints
- **Methods**:
  - `scanPrescription()` - Upload and scan prescription
  - `getPrescriptionById()` - Fetch prescription details
  - `getMyPrescriptions()` - List all doctor's scans
  - `refinePrescription()` - Refine with region selection
- **Note**: Comments updated to reflect Gemini OCR strategy

### 2. Scan Screen
**File**: `lib/presentation/screens/doctor/prescription/doctor_prescription_scan_screen.dart`
- **Purpose**: Camera-based prescription scanning
- **Features**:
  - Camera preview with scan guide overlay
  - Gallery picker fallback
  - Processing indicator
  - Auto-navigation to view screen after scan
- **AppBar Subtitle**: "Advanced scanning"
- **Upload Button**: "Scan Prescription" ("Scanning..." while processing)

### 3. View Screen
**File**: `lib/presentation/screens/doctor/prescription/doctor_prescription_view_screen.dart`
- **Purpose**: View scanned prescription with refinement
- **Features**:
  - InteractiveViewer for image zoom
  - Region selection for targeted refinement
  - Whole image refinement
  - Medicine tap → Enhanced medicine detail (configured advanced model)
  - Refinement history display (each entry records the model used)
- **AppBar Subtitle**: "Advanced scanning"
- **Refinement Message**: "Refining with advanced scanning..."
- **Success Message**: "Prescription refined with advanced scanning"

### 4. Enhanced Medicine Screen (EXISTING, REUSED)
**File**: `lib/presentation/screens/enhanced_medicine_detail_screen.dart`
- **Purpose**: 8-tab comprehensive medicine information
- **Data Source**: configured advanced model via `/api/v1/prescription-scans/medicine/{name}/enhanced`
- **Tabs**: Overview, Dosage, Brands, Side Effects, Interactions, Safety, Storage, Pharmacology
- **Usage**: Shared by both pharmacy and doctor prescription workflows

---

## Navigation & Routing

### 1. Router Configuration
**File**: `lib/config/router.dart`
- **Routes**:
  ```dart
  '/doctor-prescription-scan/:patientId' → DoctorPrescriptionScanScreen
  '/doctor-prescription-view/:prescriptionId' → DoctorPrescriptionViewScreen
  '/enhanced-medicine-detail' → EnhancedMedicineDetailScreen (shared)
  ```

### 2. Doctor Dashboard
**File**: `lib/presentation/screens/doctor/doctor_dashboard_screen.dart`
- **Card**: "Scan Rx (Enhanced)"
- **Subtitle**: "Advanced scanning"
- **Action**: Routes to `/patient/select?action=doctor-scan`

### 3. Patient Selection
**File**: `lib/presentation/screens/select_patient_screen.dart`
- **Action**: `doctor-scan`
- **Title**: "Select Patient for Rx Scan (Enhanced)"
- **Navigation**: Routes to `/doctor-prescription-scan/{patientId}`

---

## Testing the Feature

### 1. Login as Doctor
```bash
Phone: 9876543210
Password: Doctor@123
```

### 2. Navigate to Feature
1. Doctor Dashboard → "Scan Rx (Enhanced)" card
2. Select Patient screen → Choose patient
3. Scan screen → Capture or upload prescription image

### 3. View & Refine
1. View screen displays scanned prescription
2. Tap medicine → See enhanced details (8 tabs) from the configured advanced model (`Prescriptions:EnhancedMedicineModel`, currently Claude Opus 5.5)
3. Use whole image refinement → configured pro model (`VertexAI:ProModel`)
4. Or select region → Refine selected area with the configured pro model

### 4. API Endpoints
```bash
# Scan prescription
POST http://localhost:5000/api/doctor/prescriptions/scan
Authorization: Bearer <doctor-jwt-token>
Body: FormData with patientId, image file

# Get prescription
GET http://localhost:5000/api/doctor/prescriptions/{prescriptionId}
Authorization: Bearer <doctor-jwt-token>

# Refine prescription
POST http://localhost:5000/api/doctor/prescriptions/{prescriptionId}/refine
Authorization: Bearer <doctor-jwt-token>
Body: { "region": { "x": 100, "y": 100, "width": 200, "height": 200 } }
```

---

## Medicine Information Flow

### Enhanced Medicine Detail (configured advanced model)
1. **Trigger**: User taps medicine in view screen
2. **Navigation**: Routes to `/enhanced-medicine-detail` with medicine name
3. **API Call**: GET `/api/v1/prescription-scans/medicine/{name}/enhanced?patientAge={age}`
4. **Response**: 8-tab comprehensive information:
   - Overview (uses, composition, class)
   - Dosage guidelines
   - Brand alternatives
   - Side effects
   - Drug interactions
   - Safety information
   - Storage instructions
   - Pharmacology details

### Data Source
- **Backend**: `MedicineInfoService.cs` → calls the model tier set by `Prescriptions:EnhancedMedicineModel`
- **Frontend**: Existing `enhanced_medicine_detail_screen.dart` (shared)
- **Endpoint**: `/api/v1/prescription-scans/medicine/{name}/enhanced`

---

## Key Architecture Decisions

### 1. Folder-Based Organization
```
Backend:
├── Controllers/Doctor/DoctorPrescriptionsController.cs
└── Services/Doctor/DoctorPrescriptionService.cs

Frontend:
├── data/repositories/doctor/doctor_prescription_repository.dart
└── presentation/screens/doctor/prescription/
    ├── doctor_prescription_scan_screen.dart
    └── doctor_prescription_view_screen.dart
```

### 2. Separation of Concerns
- **Gemini**: OCR extraction (scan & refinement)
- **Claude**: Medicine information analysis
- **Collections**: Separate MongoDB collections (doctor_prescriptions vs prescriptions)
- **Endpoints**: Separate API routes (/api/doctor/prescriptions vs /api/v1/prescription-scans)

### 3. Reuse of Existing Features
- Enhanced medicine detail screen (shared)
- Medicine info service (shared)
- Image storage service (shared)
- Gemini OCR service (shared with pharmacy)

---

## Recently Updated Files

Earlier change (historical): OCR moved from Claude to Gemini. Model names below are from that time; since 2026-12-19 every model comes from configuration (see "Models" above).

### Backend
✅ `MedConnect.API/Services/Doctor/DoctorPrescriptionService.cs`
- Changed from `IClaudeAiService` to `IGeminiOcrService`
- ProcessDoctorScanAsync uses `gemini-2.5-flash`
- RefinePrescriptionAsync uses `gemini-2.5-pro`

### Frontend
✅ `lib/data/repositories/doctor/doctor_prescription_repository.dart`
- Updated comments to reflect Gemini OCR strategy

✅ `lib/presentation/screens/doctor/prescription/doctor_prescription_scan_screen.dart`
- AppBar subtitle: "Powered by Gemini 2.5"
- Processing message: "Processing with Gemini 2.5..."
- Upload button: "Process with Gemini"

✅ `lib/presentation/screens/doctor/prescription/doctor_prescription_view_screen.dart`
- Refinement message: "Refining with Gemini 2.5 Pro..."
- Success message: "Prescription refined successfully with Gemini Pro 2.5"

✅ `lib/presentation/screens/doctor/doctor_dashboard_screen.dart`
- Card subtitle: "Gemini 2.5 OCR"

✅ `lib/presentation/screens/select_patient_screen.dart`
- Comment updated: "Gemini 2.5 OCR"

---

## Next Steps

1. **Backend**: Already updated and ready
2. **Frontend**: Build Flutter app to test changes
3. **Testing**: 
   - Scan prescription with doctor login
   - Verify OCR extraction
   - Test region refinement
   - Tap medicine → Verify enhanced details (data source shows the configured model)

---

## Important Notes

- ✅ Pharmacy prescription workflow is **completely untouched**
- ✅ Enhanced medicine screen is **shared** between pharmacy and doctor
- ✅ All doctor features are in **dedicated folders** for easy identification
- ✅ OCR uses **Gemini** (same as pharmacy)
- ✅ Medicine info uses the **configured advanced model** (existing endpoint)
- ✅ Separate MongoDB collections prevent data conflicts
