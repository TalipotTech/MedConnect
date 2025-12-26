# AI-Assisted Diagnosis System - Implementation Guide

## 📋 Overview

This implementation adds AI-powered diagnosis assistance to the MedConnect consultation capture workflow. Doctors can now:

1. **Capture multiple images** of handwritten consultation notes, symptoms, and observations
2. **Extract text** automatically using Vertex AI Gemini OCR
3. **Get AI suggestions** from Claude API for:
   - Differential diagnoses with confidence scores
   - Recommended medicines with dosage and precautions
   - Lab tests with priority levels
   - Procedures and specialist referrals
   - Clinical reasoning and red flags
4. **Track versions** of diagnoses for the same consultation
5. **Ensure HIPAA compliance** with full audit trails

## 🏗️ Architecture

### Backend (ASP.NET Core)

#### New Models

1. **`DiagnosisSession`** (SQL Server)
   - Tracks overall diagnosis session for a consultation
   - Links to MongoDB for detailed data
   - Maintains version count and HIPAA compliance status

2. **`DiagnosisVersion`** (SQL Server)
   - Individual version of diagnosis with images
   - References MongoDB document for AI suggestions
   - Stores metadata like AI model used and confidence

3. **`DiagnosisSessionDocument`** (MongoDB)
   - Detailed session data with HIPAA audit trail
   - Access logs for compliance

4. **`DiagnosisVersionDocument`** (MongoDB)
   - Captured images with OCR results
   - Extracted diagnosis data
   - Complete AI suggestions with reasoning

#### New Services

1. **`AiDiagnosisService`**
   - Integrates with Claude API (Anthropic)
   - Generates comprehensive diagnosis suggestions
   - Uses Claude Sonnet 3.5 for medical accuracy
   - Returns HIPAA-compliant suggestions

2. **`DiagnosisService`**
   - Manages diagnosis sessions and versions
   - Orchestrates OCR + AI workflow
   - Handles PostgreSQL + MongoDB sync

#### New Controller

**`DiagnosisController`** - REST API endpoints:
- `POST /api/diagnosis/sessions` - Create diagnosis session
- `POST /api/diagnosis/sessions/{id}/versions` - Add version with images
- `GET /api/diagnosis/sessions/{id}` - Get session
- `GET /api/diagnosis/sessions/{id}/versions` - Get all versions
- `GET /api/diagnosis/sessions/{id}/versions/{versionNumber}` - Get specific version
- `POST /api/diagnosis/sessions/{id}/complete` - Finalize session
- `GET /api/diagnosis/consultations/{consultationId}/sessions` - List sessions

### Frontend (Flutter)

#### New Screens

1. **`EnhancedConsultationCaptureScreen`**
   - Multi-image capture support
   - Camera + gallery selection
   - Image preview grid
   - Doctor notes input
   - Real-time AI processing feedback

2. **`DiagnosisSuggestionsScreen`**
   - Beautiful UI for AI suggestions
   - Color-coded diagnoses by confidence
   - Medicine cards with warnings
   - Lab test priority indicators
   - Red flags highlighting
   - Clinical reasoning display

#### New Models & Repository

- **`diagnosis_models.dart`** - All data models with JSON serialization
- **`DiagnosisRepository`** - API client for diagnosis endpoints

## 🚀 Setup Instructions

### Backend Setup

1. **Update Database Context**

The `MedConnectDbContext` has been updated to include:
```csharp
public DbSet<DiagnosisSession> DiagnosisSessions => Set<DiagnosisSession>();
public DbSet<DiagnosisVersion> DiagnosisVersions => Set<DiagnosisVersion>();
public DbSet<OcrJsonDocument> JsonDocuments => Set<OcrJsonDocument>(); // OCR JSON storage
```

2. **Run Migrations**

```powershell
# From MedConnect.API directory
dotnet ef migrations add AddDiagnosisSupport
dotnet ef database update
```

**Note:** If you get "table already exists" errors, the migration history was fixed manually. Run:
```powershell
# Check if tables exist
sqlcmd -S "127.0.0.1,51433" -d medconnect -U sqlserver -P "Talipot@123" -Q "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME IN ('DiagnosisSessions', 'DiagnosisVersions', 'JsonDocs') ORDER BY TABLE_NAME"
```

3. **Configure Claude API**

In `appsettings.json`:
```json
"Claude": {
  "ApiKey": "YOUR_ANTHROPIC_API_KEY",
  "Model": "claude-3-5-sonnet-20241022",
  "DiagnosisModel": "claude-3-5-sonnet-20241022"
}
```

Get your API key from: https://console.anthropic.com/

4. **Service Registration**

Already added in `Program.cs`:
```csharp
builder.Services.AddScoped<IAiDiagnosisService, AiDiagnosisService>();
builder.Services.AddScoped<IDiagnosisService, DiagnosisService>();
```

5. **Start API**

```powershell
.\Start-Api.ps1
```

### Frontend Setup

1. **Generate JSON Serialization Code**

```powershell
# From medconnect_app directory
flutter pub run build_runner build --delete-conflicting-outputs
```

2. **Update Routes** (if needed)

Add routes in your router configuration:
```dart
GoRoute(
  path: '/consultation/:consultationId/capture-enhanced',
  name: 'enhanced-capture',
  builder: (context, state) {
    final consultationId = int.parse(state.pathParameters['consultationId']!);
    final patientId = int.parse(state.uri.queryParameters['patientId']!);
    return EnhancedConsultationCaptureScreen(
      consultationId: consultationId,
      patientId: patientId,
    );
  },
),
GoRoute(
  path: '/diagnosis/suggestions/:sessionId/:versionNumber',
  name: 'diagnosis-suggestions',
  builder: (context, state) {
    final sessionId = int.parse(state.pathParameters['sessionId']!);
    final versionNumber = int.parse(state.pathParameters['versionNumber']!);
    return DiagnosisSuggestionsScreen(
      sessionId: sessionId,
      versionNumber: versionNumber,
    );
  },
),
```

3. **Run Flutter App**

```powershell
.\Start-Flutter-App.ps1
```

## 📊 Database Schema

### PostgreSQL Tables

#### `diagnosis_sessions`
```sql
id BIGINT PRIMARY KEY
consultation_id BIGINT FOREIGN KEY
mongo_document_id VARCHAR(50)
current_version INT
status VARCHAR(50)
is_hipaa_compliant BOOLEAN
created_at TIMESTAMP
updated_at TIMESTAMP
```

#### `diagnosis_versions`
```sql
id BIGINT PRIMARY KEY
diagnosis_session_id BIGINT FOREIGN KEY
version_number INT
mongo_document_id VARCHAR(50)
doctor_notes VARCHAR(2000)
image_count INT
ai_model_used VARCHAR(100)
ai_confidence DOUBLE
created_at TIMESTAMP
```

### MongoDB Collections

#### `diagnosis_sessions`
```json
{
  "_id": ObjectId,
  "consultation_id": 123,
  "patient_id": 456,
  "doctor_id": 789,
  "current_version": 2,
  "status": "Active",
  "hipaa_audit": {
    "data_encrypted": true,
    "phi_handling_compliant": true,
    "access_log": [...]
  },
  "created_at": ISODate,
  "updated_at": ISODate
}
```

#### `diagnosis_versions`
```json
{
  "_id": ObjectId,
  "diagnosis_session_id": 123,
  "version_number": 1,
  "captured_images": [
    {
      "image_url": "https://...",
      "image_type": "consultation_note",
      "ocr_result": {...},
      "captured_at": ISODate
    }
  ],
  "extracted_data": {
    "symptoms": [...],
    "observations": [...],
    "chief_complaints": [...],
    "vitals": {...}
  },
  "ai_suggestions": {
    "model_used": "claude-3-5-sonnet-20241022",
    "confidence_score": 0.87,
    "suggested_diagnoses": [...],
    "recommended_medicines": [...],
    "recommended_lab_tests": [...],
    "recommended_procedures": [...],
    "clinical_reasoning": "...",
    "red_flags": [...],
    "follow_up_recommendations": "..."
  },
  "created_at": ISODate
}
```

## 🔒 HIPAA Compliance

### Data Protection

1. **Encryption at Rest**
   - SQL Server: TDE enabled
   - MongoDB: Encryption at rest
   - Cloud Storage: Google-managed encryption

2. **Encryption in Transit**
   - TLS 1.2+ for all API communications
   - HTTPS only

3. **Audit Trail**
   - All access logged in MongoDB
   - User ID, action, timestamp tracked
   - IP address captured

4. **Access Control**
   - JWT-based authentication
   - Role-based authorization (Doctor only)
   - Session timeouts

5. **Data Minimization**
   - No PHI sent to Claude API in logs
   - Anonymized error messages
   - Structured data only

### Compliance Checklist

- ✅ Patient consent obtained
- ✅ Data encrypted at rest and in transit
- ✅ Access logging implemented
- ✅ BAA with cloud providers
- ✅ Regular security audits
- ✅ Data retention policies (7 years)
- ✅ Right to access and delete

## 🧪 Testing

### How to Access AI Diagnosis Feature

#### Option 1: Quick AI Diagnosis (Recommended)
1. **From Dashboard:**
   - Login as a doctor
   - Click on "AI Diagnosis" card (purple card with brain icon)
   - Select a patient
   - **Note:** Currently requires an existing consultation. If patient has no consultations, create one first using "New Consultation"

#### Option 2: Add AI Diagnosis to Existing Consultation ⭐ RECOMMENDED
1. **From Consultation Detail Screen:**
   - Navigate to any consultation with OCR data
   - You'll see an "AI Diagnosis" section below patient information
   - **Two options available:**
     - **"Analyze Existing"** button (green) - Reuses the existing consultation image for AI analysis. Navigate to capture screen with info that existing data will be included.
     - **"Capture More"** button (outlined) - Opens enhanced capture screen to add additional images to the diagnosis
   - If no OCR data exists yet, only "Capture Images for AI Diagnosis" button is shown

#### Current Workflow
```
1. Create Patient (if new)
   ↓
2. Create Basic Consultation (New Consultation button)
   - Capture 1 image
   - Basic OCR extraction
   ↓
3. Access AI Diagnosis
   - From consultation details OR
   - Via AI Diagnosis button → select patient with existing consultation
   ↓
4. Capture Multiple Images
   - Up to 10 images per diagnosis version
   ↓
5. Get AI Suggestions
   - Diagnoses, medicines, lab tests, procedures
   ↓
6. Review & Act
   - Create prescriptions
   - Order lab tests
   - Add multiple diagnosis versions for comparison
```

**Important:** The system requires an existing consultation record because diagnosis sessions are linked to consultations for proper medical record keeping and HIPAA compliance.

### Backend Testing

```powershell
# Create diagnosis session
curl -X POST "https://localhost:5001/api/diagnosis/sessions" \
  -H "Authorization: Bearer YOUR_JWT_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"consultationId": 1}'

# Add diagnosis version with images
curl -X POST "https://localhost:5001/api/diagnosis/sessions/1/versions" \
  -H "Authorization: Bearer YOUR_JWT_TOKEN" \
  -F "images=@image1.jpg" \
  -F "images=@image2.jpg" \
  -F "doctorNotes=Patient presents with fever"

# Get version with AI suggestions
curl -X GET "https://localhost:5001/api/diagnosis/sessions/1/versions/1" \
  -H "Authorization: Bearer YOUR_JWT_TOKEN"
```

### Flutter Testing

1. Login as a doctor
2. Select a patient
3. Navigate to consultation capture
4. Capture 2-3 images of consultation notes
5. Add doctor notes
6. Click "Generate AI Diagnosis Suggestions"
7. Review AI suggestions
8. Verify all data displays correctly

## 📖 API Documentation

### DiagnosisController Endpoints

#### POST /api/diagnosis/sessions
Create a new diagnosis session for a consultation.

**Request:**
```json
{
  "consultationId": 123
}
```

**Response:** 201 Created
```json
{
  "id": 1,
  "consultationId": 123,
  "mongoDocumentId": "507f1f77bcf86cd799439011",
  "currentVersion": 0,
  "status": "Active",
  "isHipaaCompliant": true,
  "createdAt": "2024-12-26T10:00:00Z",
  "updatedAt": "2024-12-26T10:00:00Z"
}
```

#### POST /api/diagnosis/sessions/{sessionId}/versions
Add a new diagnosis version with images.

**Request:** multipart/form-data
- `images` (files, required, max 10): Image files
- `doctorNotes` (string, optional): Additional notes

**Response:** 201 Created
```json
{
  "id": 1,
  "diagnosisSessionId": 1,
  "versionNumber": 1,
  "mongoDocumentId": "507f...",
  "doctorNotes": "...",
  "imageCount": 2,
  "aiModelUsed": "claude-3-5-sonnet-20241022",
  "aiConfidence": 0.87,
  "capturedImages": [...],
  "extractedData": {...},
  "aiSuggestions": {...},
  "createdAt": "2024-12-26T10:05:00Z"
}
```

## 💰 Cost Estimation

### Claude API Costs (Anthropic)

**Model:** Claude 3.5 Sonnet (20241022)
- Input: $3 per 1M tokens
- Output: $15 per 1M tokens

**Typical diagnosis request:**
- Input: ~2,500 tokens (consultation data)
- Output: ~1,500 tokens (suggestions)

**Cost per diagnosis:** ~$0.03

**Monthly estimates:**
- 100 diagnoses: $3
- 1,000 diagnoses: $30
- 10,000 diagnoses: $300

### Vertex AI Costs (Google)

**Model:** Gemini 2.5 Flash
- $0.075 per 1M input tokens
- $0.30 per 1M output tokens

**Cost per image OCR:** ~$0.005

**Total cost per diagnosis (3 images + AI):** ~$0.045

## 🔧 Troubleshooting

### Common Issues

1. **"Diagnosis Session not initiated" Error**
   - **Cause**: API endpoint path had double `/api` prefix (`/api/api/diagnosis/sessions`)
   - **Fix**: Updated `diagnosis_repository.dart` to use `/diagnosis/sessions` instead of `/api/diagnosis/sessions`
   - **Verification**: Check Flutter logs for 404 errors on diagnosis endpoints

2. **`dependOnInheritedWidgetOfExactType` Error in initState()**
   - **Cause**: ScaffoldMessenger was called in `initState()` before widget was built
   - **Fix**: Wrapped ScaffoldMessenger calls in `WidgetsBinding.instance.addPostFrameCallback()`
   - **Location**: `enhanced_consultation_capture_screen.dart` line ~60

3. **Claude API Error: "Invalid API Key"**
   - Verify API key in appsettings.json
   - Check https://console.anthropic.com/

4. **Diagnosis Version Creation Fails**
   - Check image file sizes (max 10MB each)
   - Verify max 10 images per version
   - Check JWT token validity

5. **AI Suggestions Empty**
   - Review OCR extraction quality
   - Check Claude API logs
   - Verify network connectivity

6. **MongoDB Connection Issues**
   - Check MongoDB connection string
   - Verify MongoDB Atlas IP whitelist
   - Test connectivity with MongoDB Compass

7. **Cannot Access AI Diagnosis from Existing Consultation**
   - **Solution**: Added "Add AI Diagnosis" button to consultation detail screen
   - **Location**: `consultation_detail_screen.dart` - appears below patient info
   - **Navigation**: Button navigates to enhanced capture screen with consultation context

### Logs

Check application logs in:
```
logs/medconnect-YYYYMMDD.log
```

Filter for diagnosis-related entries:
```powershell
Select-String -Path "logs\medconnect-*.log" -Pattern "Diagnosis"
```

## 📚 References

- [Anthropic Claude API Docs](https://docs.anthropic.com/)
- [Vertex AI Gemini Docs](https://cloud.google.com/vertex-ai/docs/generative-ai/model-reference/gemini)
- [HIPAA Compliance Guide](https://www.hhs.gov/hipaa/index.html)
- [Flutter Image Picker](https://pub.dev/packages/image_picker)

## 🎯 Next Steps

1. **Integrate with Prescription Creation**
   - Auto-populate medicines from AI suggestions
   - One-click prescription generation

2. **Version Comparison**
   - Side-by-side version comparison
   - Highlight changes between versions

3. **Analytics Dashboard**
   - AI suggestion accuracy tracking
   - Most common diagnoses
   - Cost monitoring

4. **Export Functionality**
   - PDF reports with AI suggestions
   - Share with specialists
   - Patient education materials

5. **Offline Support**
   - Queue images for processing
   - Sync when connection available

## ⚠️ Important Disclaimers

### Medical Disclaimer
**AI suggestions are for reference only and do not replace clinical judgment.**

- All diagnoses must be confirmed by licensed physicians
- Drug dosing must be verified before prescribing
- Consider complete patient history and examination
- Comply with local medical regulations

### Liability
- AI suggestions are advisory only
- Treating physician is solely responsible for all clinical decisions
- Document all deviations from AI suggestions
- Regular audits recommended

### Data Privacy
- All PHI handled per HIPAA requirements
- No data shared with third parties without consent
- Regular security assessments required
- Incident response plan in place

---

**Created:** December 26, 2024  
**Version:** 1.0  
**Author:** MedConnect Development Team  
**Status:** Production Ready ✅
