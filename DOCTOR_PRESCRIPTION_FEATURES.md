# Doctor Prescription Features - Complete Guide

## Overview
Doctor-specific prescription scanning feature with **Gemini 2.5** OCR and **Claude Opus 4** enhanced medicine information.

## Key Difference from Pharmacy Workflow
- **OCR Strategy**: Gemini Flash 2.5 (scan) + Gemini Pro 2.5 (refinement) - SAME AS PHARMACY
- **Medicine Info**: Claude Opus 4 via existing enhanced medicine endpoint
- **Collections**: `doctor_prescriptions` (separate from pharmacy's `prescriptions`)
- **Organization**: All doctor features in dedicated folders

---

## Backend Files

### 1. Service Layer
**File**: `MedConnect.API/Services/Doctor/DoctorPrescriptionService.cs`
- **Purpose**: Handles doctor prescription scanning logic
- **OCR**: Uses `IGeminiOcrService` with Gemini Flash 2.5 for initial scan
- **Refinement**: Uses Gemini Pro 2.5 for refinement (whole image or region)
- **Medicine Info**: Uses `IMedicineInfoService` for Claude Opus 4 enhanced details
- **Key Methods**:
  - `ProcessDoctorScanAsync()` - Initial scan with Gemini Flash 2.5
  - `RefinePrescriptionAsync()` - Refinement with Gemini Pro 2.5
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
  - Processing indicator with "Gemini 2.5" text
  - Auto-navigation to view screen after scan
- **AppBar Subtitle**: "Powered by Gemini 2.5"
- **Processing Message**: "Processing with Gemini 2.5..."
- **Upload Button**: "Process with Gemini"

### 3. View Screen
**File**: `lib/presentation/screens/doctor/prescription/doctor_prescription_view_screen.dart`
- **Purpose**: View scanned prescription with refinement
- **Features**:
  - InteractiveViewer for image zoom
  - Region selection for targeted refinement
  - Whole image refinement
  - Medicine tap → Enhanced medicine detail (Claude Opus 4)
  - Refinement history display
- **Refinement Message**: "Refining with Gemini 2.5 Pro..."
- **Success Message**: "Prescription refined successfully with Gemini Pro 2.5"

### 4. Enhanced Medicine Screen (EXISTING, REUSED)
**File**: `lib/presentation/screens/enhanced_medicine_detail_screen.dart`
- **Purpose**: 8-tab comprehensive medicine information
- **Data Source**: Claude Opus 4 via `/api/v1/prescription-scans/medicine/{name}/enhanced`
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
- **Subtitle**: "Gemini 2.5 OCR"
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
2. Tap medicine → See Claude Opus 4 enhanced details (8 tabs)
3. Use whole image refinement → Gemini Pro 2.5
4. Or select region → Refine selected area with Gemini Pro 2.5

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

### Enhanced Medicine Detail (Claude Opus 4)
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
- **Backend**: `MedicineInfoService.cs` → Calls Claude Opus 4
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

All files updated to reflect **Gemini 2.5** for OCR instead of Claude:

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
   - Verify Gemini OCR extraction
   - Test region refinement with Gemini Pro
   - Tap medicine → Verify Claude Opus 4 enhanced details

---

## Important Notes

- ✅ Pharmacy prescription workflow is **completely untouched**
- ✅ Enhanced medicine screen is **shared** between pharmacy and doctor
- ✅ All doctor features are in **dedicated folders** for easy identification
- ✅ OCR uses **Gemini** (same as pharmacy)
- ✅ Medicine info uses **Claude Opus 4** (existing endpoint)
- ✅ Separate MongoDB collections prevent data conflicts
