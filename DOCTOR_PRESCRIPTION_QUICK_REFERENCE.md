# Doctor Prescription Quick Reference

## Quick Start

### For Doctor Users
1. Login with doctor credentials
2. Tap **"Scan Rx (Enhanced)"** on dashboard
3. Select patient
4. Capture prescription image
5. View results with enhanced medicine details

### API Endpoints
```
POST   /api/doctor/prescriptions/scan
GET    /api/doctor/prescriptions/{id}
GET    /api/doctor/prescriptions/my-scans
POST   /api/doctor/prescriptions/{id}/refine
```

## File Locations

### Backend
- Service: `MedConnect.API/Services/Doctor/DoctorPrescriptionService.cs`
- Controller: `MedConnect.API/Controllers/Doctor/DoctorPrescriptionsController.cs`

### Frontend
- Repository: `lib/data/repositories/doctor/doctor_prescription_repository.dart`
- Scan Screen: `lib/presentation/screens/doctor/prescription/doctor_prescription_scan_screen.dart`
- View Screen: `lib/presentation/screens/doctor/prescription/doctor_prescription_view_screen.dart`

## Key Features

✅ **Claude Opus 4 OCR** - High-accuracy extraction  
✅ **Region Refinement** - Refine unclear sections  
✅ **Enhanced Medicine** - 8-tab detailed information  
✅ **Separate Storage** - MongoDB `doctor_prescriptions` collection  
✅ **Role-Based** - Organized by folder structure

## Routes

```dart
// Scan prescription for a patient
/doctor-prescription-scan/{patientId}

// View prescription details
/doctor-prescription-view/{prescriptionId}

// Enhanced medicine details (reused)
/enhanced-medicine-detail
```

## Testing

```bash
# Backend
cd MedConnect.API
dotnet build
dotnet run

# Frontend
cd medconnect_app
flutter pub get
flutter run
```

## Test Credentials
- **Doctor**: 9876543210 / Doctor@123
- **Admin**: +919900000001 / AdminTest@123

## MongoDB Collections
- **Doctor Prescriptions**: `doctor_prescriptions`
- **Pharmacy Prescriptions**: `prescriptions` (unchanged)

## Differences: Doctor vs Pharmacy

| Feature | Doctor | Pharmacy |
|---------|--------|----------|
| Model | Claude Opus 4 | Multi-model |
| Collection | `doctor_prescriptions` | `prescriptions` |
| Folder | `/doctor/prescription/` | Root screens |
| API | `/api/doctor/*` | `/api/v1/prescription-scans/*` |
