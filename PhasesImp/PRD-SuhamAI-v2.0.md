# Product Requirements Document (PRD)
# Suham.AI v2.0 - Provider & Patient Platform

**Document Version:** 2.0  
**Date:** December 2025  
**Product:** Suham.AI Healthcare Platform  

---

## 📋 Executive Summary

### Overview

Suham.AI v2.0 transforms from a simple prescription scanner into a comprehensive healthcare platform connecting **Providers** (Pharmacies, Labs, X-ray centers) with **Patients**. The platform leverages multiple AI services for prescription extraction, medicine information, and conversational assistance.

### Key Changes from v1.0

| Aspect | v1.0 | v2.0 |
|--------|------|------|
| Database | PostgreSQL | MS SQL Server + MongoDB |
| Users | Single user type | Providers + Patients |
| AI | Gemini Flash only | Gemini 2.5 + Claude API |
| Features | Scan only | Scan + Info + Chat + Share |

---

What we aim to build:
Next ToDos. 1. Option for Providers (Pharmacy/Lab,xray) etc to register .2. WHen a patient brings a prescription to the pharmacy (medical store)  the provider will login the app and scan the prescription which will be send to Gemini Vertex to extract and return json to Mongodb,from which the app displays the content. Another AI api should read the readable prescription returned from gemini and show information regarding  each medicine prescribed,like what it's used for ,dosoge of different ages etc. the pharmacist should get a clear picture about the medicine. We need an option for the pharmacist to ask more questions to a chatbot within the page itself. Suggest the best AI Api for this (not free versions). The pharamacist can share the data with the user by typing the phone number and search the patient or whatsapp it (future addition). The patient who log in can view the content. 2 .Option for Patients . The same feature we need for a patient to read a prescription by just scan the image using mobile get all the details and features as described above. He can save it and use for future references.

## 🏗️ System Architecture

```
┌─────────────────────────────────────────────────────────────────────────────────────┐
│                           SUHAM.AI v2.0 ARCHITECTURE                                 │
├─────────────────────────────────────────────────────────────────────────────────────┤
│                                                                                      │
│  ┌──────────────────────┐     ┌──────────────────────┐                              │
│  │   PROVIDER APP       │     │    PATIENT APP       │                              │
│  │   (Pharmacy/Lab)     │     │    (Mobile/Web)      │                              │
│  │                      │     │                      │                              │
│  │  • Scan Prescription │     │  • Scan Prescription │                              │
│  │  • View Medicine Info│     │  • View History      │                              │
│  │  • AI Chatbot        │     │  • Medicine Info     │                              │
│  │  • Share to Patient  │     │  • Saved Rx          │                              │
│  └──────────┬───────────┘     └──────────┬───────────┘                              │
│             │                            │                                           │
│             └────────────┬───────────────┘                                           │
│                          ▼                                                           │
│  ┌───────────────────────────────────────────────────────────────────────────────┐  │
│  │                         .NET CORE 8 BACKEND API                                │  │
│  │                                                                                │  │
│  │  ┌─────────────┐ ┌─────────────┐ ┌─────────────┐ ┌─────────────────────────┐  │  │
│  │  │    Auth     │ │ Prescription│ │  Medicine   │ │      AI Services        │  │  │
│  │  │  Controller │ │  Controller │ │  Controller │ │      Controller         │  │  │
│  │  └─────────────┘ └─────────────┘ └─────────────┘ └─────────────────────────┘  │  │
│  │         │               │               │                    │                 │  │
│  │  ┌──────┴───────────────┴───────────────┴────────────────────┴──────────────┐ │  │
│  │  │                          SERVICE LAYER                                    │ │  │
│  │  │                                                                           │ │  │
│  │  │  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐  │ │  │
│  │  │  │ Auth Service │  │  OCR Service │  │ Medicine     │  │ Chat Service │  │ │  │
│  │  │  │ (JWT/OAuth)  │  │  (Gemini)    │  │ Info Service │  │ (Claude API) │  │ │  │
│  │  │  └──────────────┘  └──────────────┘  └──────────────┘  └──────────────┘  │ │  │
│  │  │                                                                           │ │  │
│  │  │  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐  │ │  │
│  │  │  │ Provider     │  │ Patient      │  │ Share        │  │ Notification │  │ │  │
│  │  │  │ Service      │  │ Service      │  │ Service      │  │ Service      │  │ │  │
│  │  │  └──────────────┘  └──────────────┘  └──────────────┘  └──────────────┘  │ │  │
│  │  └───────────────────────────────────────────────────────────────────────────┘ │  │
│  └───────────────────────────────────────────────────────────────────────────────┘  │
│                          │                              │                            │
│            ┌─────────────┴──────────────┐   ┌──────────┴───────────┐                │
│            ▼                            ▼   ▼                      ▼                │
│  ┌──────────────────┐     ┌──────────────────┐     ┌──────────────────────────┐    │
│  │   MS SQL Server  │     │     MongoDB      │     │      AI Services         │    │
│  │                  │     │                  │     │                          │    │
│  │  • Users         │     │  • Prescriptions │     │  ┌────────────────────┐  │    │
│  │  • Providers     │     │  • Medicine Data │     │  │ Google Vertex AI   │  │    │
│  │  • Patients      │     │  • Chat History  │     │  │ Gemini 2.5 Flash   │  │    │
│  │  • Relationships │     │  • OCR Results   │     │  │ Gemini 2.5 Pro     │  │    │
│  │  • Audit Logs    │     │                  │     │  └────────────────────┘  │    │
│  └──────────────────┘     └──────────────────┘     │                          │    │
│                                                     │  ┌────────────────────┐  │    │
│                                                     │  │ Anthropic Claude   │  │    │
│                                                     │  │ (Chatbot + Med     │  │    │
│                                                     │  │  Information)      │  │    │
│                                                     │  └────────────────────┘  │    │
│                                                     └──────────────────────────┘    │
└─────────────────────────────────────────────────────────────────────────────────────┘
```

---

## 🤖 AI Services Recommendation

### 1. Prescription OCR (Primary)
**Google Vertex AI - Gemini 2.5**

| Model | Use Case | Pricing (per 1M tokens) |
|-------|----------|------------------------|
| **Gemini 2.5 Flash** | Standard prescriptions, printed text | Input: $0.075, Output: $0.30 |
| **Gemini 2.5 Pro** | Complex handwritten prescriptions | Input: $1.25, Output: $5.00 |

**Recommendation:** Use Flash for initial scan, fall back to Pro for low-confidence results.

### 2. Medicine Information & Chatbot (Recommended)
**Anthropic Claude API** ⭐ RECOMMENDED

| Model | Use Case | Pricing (per 1M tokens) |
|-------|----------|------------------------|
| **Claude 3.5 Sonnet** | Medicine info, detailed explanations | Input: $3.00, Output: $15.00 |
| **Claude 3.5 Haiku** | Quick Q&A, simple queries | Input: $0.25, Output: $1.25 |

**Why Claude for Medicine Information:**
- ✅ Excellent at nuanced medical explanations
- ✅ Better safety guardrails for health info
- ✅ Consistent, structured responses
- ✅ Superior context understanding for follow-up questions
- ✅ Can cite sources and express uncertainty appropriately

### 3. Alternative Options (Not Recommended for Medical)

| Service | Pros | Cons |
|---------|------|------|
| OpenAI GPT-4 | Fast, good reasoning | Less medical focus, higher hallucination |
| Google Gemini (Chat) | Already using Vertex | Less nuanced for medical Q&A |
| Cohere | Good embeddings | Not specialized for medical |

### 4. Drug Database APIs (Supplementary)

| API | Purpose | Cost |
|-----|---------|------|
| **OpenFDA** | Official drug data | Free (rate limited) |
| **RxNav/RxNorm** | Drug interactions | Free |
| **DrugBank** | Comprehensive drug DB | $2,500+/year |
| **Medi-Span** | Clinical drug data | Enterprise pricing |

**Recommendation:** Use Claude for conversational info + OpenFDA for authoritative drug data.

---

## 👥 User Types & Roles

### 1. Provider (Pharmacy/Lab/Diagnostic Center)

```
Provider Registration:
├── Business Information
│   ├── Business Name
│   ├── License Number
│   ├── Type (Pharmacy/Lab/Diagnostic/Hospital)
│   ├── Address
│   └── GST Number (optional)
├── Contact Information
│   ├── Phone (verified via OTP)
│   ├── Email
│   └── WhatsApp Business Number
├── Owner/Admin Details
│   ├── Name
│   ├── Aadhaar/PAN (optional)
│   └── Photo
└── Verification
    ├── Drug License Upload (for Pharmacy)
    ├── Lab Registration (for Lab)
    └── Manual Verification by Admin
```

### 2. Patient

```
Patient Registration:
├── Basic Information
│   ├── Name
│   ├── Phone (verified via OTP)
│   ├── Email (optional)
│   └── Date of Birth
├── Health Profile (optional)
│   ├── Allergies
│   ├── Chronic Conditions
│   └── Current Medications
└── Preferences
    ├── Language
    ├── Notification Settings
    └── Data Sharing Consent
```

---

## 📱 Feature Specifications

### Feature 1: Provider Registration & Onboarding

**User Story:** As a pharmacy owner, I want to register my business so I can use Suham.AI to scan customer prescriptions.

**Flow:**
```
1. Download App → Select "I'm a Provider"
2. Enter Business Details → Upload License
3. Verify Phone via OTP
4. Pending Approval (Admin reviews)
5. Approved → Access Dashboard
```

**API Endpoints:**
```
POST   /api/v1/providers/register
POST   /api/v1/providers/verify-otp
GET    /api/v1/providers/status
PUT    /api/v1/providers/profile
POST   /api/v1/providers/documents
```

---

### Feature 2: Prescription Scanning (Provider)

**User Story:** As a pharmacist, I want to scan a customer's prescription to get detailed medicine information and help them understand their medications.

**Flow:**
```
┌─────────────────────────────────────────────────────────────────┐
│                    PRESCRIPTION SCAN FLOW                        │
├─────────────────────────────────────────────────────────────────┤
│                                                                  │
│  1. CAPTURE                                                      │
│     ┌─────────────┐                                              │
│     │ 📷 Camera   │ ──► Capture prescription image               │
│     │    Scan     │                                              │
│     └─────────────┘                                              │
│            │                                                     │
│            ▼                                                     │
│  2. OCR EXTRACTION (Gemini 2.5 via Vertex AI)                   │
│     ┌─────────────────────────────────────────────────────────┐ │
│     │ Image ──► Gemini Flash ──► JSON Extract                 │ │
│     │                                                         │ │
│     │ If confidence < 85% ──► Retry with Gemini Pro          │ │
│     │                                                         │ │
│     │ Output:                                                 │ │
│     │ {                                                       │ │
│     │   "patientName": "...",                                │ │
│     │   "doctorName": "...",                                 │ │
│     │   "medications": [                                     │ │
│     │     { "name": "Paracetamol", "dosage": "500mg", ... } │ │
│     │   ]                                                    │ │
│     │ }                                                      │ │
│     └─────────────────────────────────────────────────────────┘ │
│            │                                                     │
│            ▼                                                     │
│  3. STORE IN MONGODB                                             │
│     ┌─────────────────────────────────────────────────────────┐ │
│     │ prescriptions collection                                │ │
│     │ {                                                       │ │
│     │   _id: ObjectId,                                       │ │
│     │   providerId: "...",                                   │ │
│     │   patientPhone: "...",                                 │ │
│     │   ocrResult: { ... },                                  │ │
│     │   medicineDetails: [ ... ],                            │ │
│     │   createdAt: ISODate                                   │ │
│     │ }                                                      │ │
│     └─────────────────────────────────────────────────────────┘ │
│            │                                                     │
│            ▼                                                     │
│  4. ENRICH WITH MEDICINE INFO (Claude API)                      │
│     ┌─────────────────────────────────────────────────────────┐ │
│     │ For each medication:                                    │ │
│     │                                                         │ │
│     │ ┌─────────────────────────────────────────────────────┐│ │
│     │ │ Medicine: Paracetamol 500mg                         ││ │
│     │ │                                                     ││ │
│     │ │ 📋 Generic Name: Acetaminophen                      ││ │
│     │ │ 💊 Category: Analgesic, Antipyretic                 ││ │
│     │ │ 🎯 Used For: Pain relief, fever reduction           ││ │
│     │ │                                                     ││ │
│     │ │ 📊 Dosage by Age:                                   ││ │
│     │ │    • Adults: 500-1000mg every 4-6 hours            ││ │
│     │ │    • Children 6-12: 250-500mg every 4-6 hours      ││ │
│     │ │    • Children 2-6: 120-250mg every 4-6 hours       ││ │
│     │ │    • Max: 4000mg/day (adults)                      ││ │
│     │ │                                                     ││ │
│     │ │ ⚠️ Warnings:                                        ││ │
│     │ │    • Avoid with liver disease                      ││ │
│     │ │    • Don't exceed recommended dose                 ││ │
│     │ │    • Avoid alcohol                                 ││ │
│     │ │                                                     ││ │
│     │ │ 🔄 Interactions: Warfarin, Alcohol                  ││ │
│     │ │ 💡 Tips: Take with food if stomach upset           ││ │
│     │ └─────────────────────────────────────────────────────┘│ │
│     └─────────────────────────────────────────────────────────┘ │
│            │                                                     │
│            ▼                                                     │
│  5. DISPLAY & INTERACT                                           │
│     ┌─────────────────────────────────────────────────────────┐ │
│     │  📱 Prescription Details Screen                         │ │
│     │                                                         │ │
│     │  [Patient: John Doe]  [Dr. Smith]  [Date: 20 Dec 2025] │ │
│     │                                                         │ │
│     │  ┌─ Medications ─────────────────────────────────────┐ │ │
│     │  │ 1. Paracetamol 500mg    [ℹ️ Info] [❓ Ask AI]     │ │ │
│     │  │ 2. Amoxicillin 250mg    [ℹ️ Info] [❓ Ask AI]     │ │ │
│     │  │ 3. Omeprazole 20mg      [ℹ️ Info] [❓ Ask AI]     │ │ │
│     │  └───────────────────────────────────────────────────┘ │ │
│     │                                                         │ │
│     │  ┌─ AI Chatbot ──────────────────────────────────────┐ │ │
│     │  │ 💬 Ask anything about this prescription...        │ │ │
│     │  │                                                   │ │ │
│     │  │ User: "Can the patient take this with diabetes?" │ │ │
│     │  │ AI: "Based on the prescription..."               │ │ │
│     │  └───────────────────────────────────────────────────┘ │ │
│     │                                                         │ │
│     │  [📤 Share with Patient]  [💾 Save]  [🖨️ Print]       │ │
│     └─────────────────────────────────────────────────────────┘ │
│                                                                  │
└─────────────────────────────────────────────────────────────────┘
```

---

### Feature 3: AI Chatbot (In-Page)

**User Story:** As a pharmacist, I want to ask follow-up questions about the prescription without leaving the screen.

**Implementation:**
```
┌─────────────────────────────────────────────────────────────┐
│                     AI CHATBOT WIDGET                        │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  Context Injection:                                          │
│  ┌────────────────────────────────────────────────────────┐ │
│  │ System Prompt:                                         │ │
│  │ "You are a pharmaceutical assistant helping a          │ │
│  │  pharmacist understand a prescription. Here is the     │ │
│  │  prescription data: {prescription_json}                │ │
│  │                                                        │ │
│  │  Answer questions about:                               │ │
│  │  - Drug interactions                                   │ │
│  │  - Dosage appropriateness                             │ │
│  │  - Side effects                                       │ │
│  │  - Patient-specific concerns                          │ │
│  │                                                        │ │
│  │  Always recommend consulting a doctor for serious     │ │
│  │  concerns. Be accurate and cite sources when possible."│ │
│  └────────────────────────────────────────────────────────┘ │
│                                                              │
│  Example Queries:                                            │
│  ├── "Is this dosage safe for a 70-year-old?"              │
│  ├── "Can these medicines be taken together?"              │
│  ├── "What are the side effects of Amoxicillin?"          │
│  ├── "Should this be taken before or after food?"         │
│  └── "Are there any alternatives for kidney patients?"    │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

---

### Feature 4: Share with Patient

**User Story:** As a pharmacist, I want to share the prescription details with the patient via their phone number.

**Flow:**
```
1. Pharmacist clicks "Share with Patient"
2. Enters patient phone number
3. System checks if patient exists:
   ├── EXISTS → Link prescription to patient account
   └── NEW → Send SMS invite to download app
4. Patient receives notification/SMS
5. Patient opens app → Views prescription
```

**Future: WhatsApp Integration**
```
• WhatsApp Business API integration
• Send prescription summary as message
• Include medicine reminders
• Share PDF/Image of prescription
```

---

### Feature 5: Patient Self-Scan

**User Story:** As a patient, I want to scan my prescription at home and understand my medications.

**Flow:**
```
1. Open App → Login/Register
2. Tap "Scan Prescription"
3. Capture image → Same OCR flow
4. View extracted data + Medicine info
5. Save to "My Prescriptions"
6. Access chatbot for questions
```

**Patient Dashboard:**
```
┌─────────────────────────────────────────────────────────────┐
│                    MY PRESCRIPTIONS                          │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  📅 December 2025                                            │
│  ┌───────────────────────────────────────────────────────┐  │
│  │ 📋 Dr. Sharma - 20 Dec 2025                           │  │
│  │    3 medications • Apollo Pharmacy                    │  │
│  │    [View Details]                                     │  │
│  └───────────────────────────────────────────────────────┘  │
│                                                              │
│  ┌───────────────────────────────────────────────────────┐  │
│  │ 📋 Dr. Patel - 15 Dec 2025                            │  │
│  │    2 medications • Self-scanned                       │  │
│  │    [View Details]                                     │  │
│  └───────────────────────────────────────────────────────┘  │
│                                                              │
│  📅 November 2025                                            │
│  ┌───────────────────────────────────────────────────────┐  │
│  │ 📋 Dr. Kumar - 28 Nov 2025                            │  │
│  │    5 medications • MedPlus                            │  │
│  │    [View Details]                                     │  │
│  └───────────────────────────────────────────────────────┘  │
│                                                              │
│  [📷 Scan New Prescription]                                  │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

---

## 💾 Database Schema

### MS SQL Server (Relational Data)

```sql
-- Users & Authentication
CREATE TABLE Users (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    Phone VARCHAR(15) NOT NULL UNIQUE,
    Email VARCHAR(255),
    PasswordHash VARCHAR(255),
    UserType VARCHAR(20) NOT NULL, -- 'Provider', 'Patient', 'Admin'
    IsActive BIT DEFAULT 1,
    IsVerified BIT DEFAULT 0,
    CreatedAt DATETIME2 DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2
);

-- Providers (Pharmacy, Lab, etc.)
CREATE TABLE Providers (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    UserId UNIQUEIDENTIFIER FOREIGN KEY REFERENCES Users(Id),
    BusinessName NVARCHAR(255) NOT NULL,
    BusinessType VARCHAR(50) NOT NULL, -- 'Pharmacy', 'Lab', 'Diagnostic', 'Hospital'
    LicenseNumber VARCHAR(100),
    GSTNumber VARCHAR(20),
    Address NVARCHAR(500),
    City VARCHAR(100),
    State VARCHAR(100),
    Pincode VARCHAR(10),
    Latitude DECIMAL(10, 8),
    Longitude DECIMAL(11, 8),
    VerificationStatus VARCHAR(20) DEFAULT 'Pending', -- 'Pending', 'Approved', 'Rejected'
    VerifiedAt DATETIME2,
    VerifiedBy UNIQUEIDENTIFIER,
    CreatedAt DATETIME2 DEFAULT GETUTCDATE()
);

-- Patients
CREATE TABLE Patients (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    UserId UNIQUEIDENTIFIER FOREIGN KEY REFERENCES Users(Id),
    FullName NVARCHAR(255),
    DateOfBirth DATE,
    Gender VARCHAR(10),
    BloodGroup VARCHAR(5),
    Allergies NVARCHAR(MAX), -- JSON array
    ChronicConditions NVARCHAR(MAX), -- JSON array
    EmergencyContact VARCHAR(15),
    CreatedAt DATETIME2 DEFAULT GETUTCDATE()
);

-- Provider-Patient Relationships
CREATE TABLE ProviderPatientLinks (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    ProviderId UNIQUEIDENTIFIER FOREIGN KEY REFERENCES Providers(Id),
    PatientId UNIQUEIDENTIFIER FOREIGN KEY REFERENCES Patients(Id),
    LinkedAt DATETIME2 DEFAULT GETUTCDATE(),
    LinkedBy VARCHAR(20) -- 'Provider', 'Patient'
);

-- Prescription References (Link to MongoDB)
CREATE TABLE PrescriptionRefs (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    MongoDocumentId VARCHAR(50) NOT NULL, -- MongoDB ObjectId
    PatientId UNIQUEIDENTIFIER FOREIGN KEY REFERENCES Patients(Id),
    ProviderId UNIQUEIDENTIFIER FOREIGN KEY REFERENCES Providers(Id),
    ScannedBy VARCHAR(20) NOT NULL, -- 'Provider', 'Patient'
    SharedAt DATETIME2,
    CreatedAt DATETIME2 DEFAULT GETUTCDATE()
);

-- Audit Log
CREATE TABLE AuditLogs (
    Id BIGINT IDENTITY(1,1) PRIMARY KEY,
    UserId UNIQUEIDENTIFIER,
    Action VARCHAR(100),
    EntityType VARCHAR(50),
    EntityId VARCHAR(50),
    Details NVARCHAR(MAX),
    IPAddress VARCHAR(45),
    UserAgent NVARCHAR(500),
    CreatedAt DATETIME2 DEFAULT GETUTCDATE()
);

-- Indexes
CREATE INDEX IX_Users_Phone ON Users(Phone);
CREATE INDEX IX_Providers_BusinessType ON Providers(BusinessType);
CREATE INDEX IX_Providers_City ON Providers(City);
CREATE INDEX IX_PrescriptionRefs_PatientId ON PrescriptionRefs(PatientId);
CREATE INDEX IX_PrescriptionRefs_ProviderId ON PrescriptionRefs(ProviderId);
```

### MongoDB (Document Data)

```javascript
// Database: suhamai
// Collection: prescriptions
{
  _id: ObjectId("..."),
  referenceId: "uuid-from-sql", // Links to PrescriptionRefs.Id
  
  // Source Info
  source: {
    type: "provider", // "provider" | "patient"
    providerId: "uuid",
    patientId: "uuid",
    patientPhone: "+91XXXXXXXXXX"
  },
  
  // Original Image
  image: {
    url: "https://storage.googleapis.com/...",
    thumbnailUrl: "...",
    uploadedAt: ISODate("2025-12-20T10:30:00Z")
  },
  
  // OCR Results from Gemini
  ocrResult: {
    model: "gemini-2.5-flash",
    confidence: 0.92,
    processedAt: ISODate("2025-12-20T10:30:05Z"),
    
    extractedData: {
      patientName: "John Doe",
      patientAge: "45",
      patientGender: "Male",
      
      doctorName: "Dr. Sharma",
      doctorSpecialty: "General Physician",
      clinicName: "City Clinic",
      clinicAddress: "123 Main St",
      
      prescriptionDate: "2025-12-20",
      diagnosis: "Upper Respiratory Infection",
      
      medications: [
        {
          name: "Paracetamol",
          genericName: "Acetaminophen",
          strength: "500mg",
          dosage: "1 tablet",
          frequency: "3 times daily",
          duration: "5 days",
          timing: "After meals",
          quantity: 15,
          instructions: "Take with water"
        },
        {
          name: "Amoxicillin",
          genericName: "Amoxicillin",
          strength: "250mg",
          dosage: "1 capsule",
          frequency: "3 times daily",
          duration: "7 days",
          timing: "Before meals",
          quantity: 21,
          instructions: "Complete the course"
        }
      ],
      
      labTests: [],
      followUp: "After 7 days if symptoms persist"
    },
    
    rawText: "Full OCR text..."
  },
  
  // Medicine Information from Claude
  medicineDetails: [
    {
      medicationIndex: 0,
      name: "Paracetamol",
      enrichedAt: ISODate("2025-12-20T10:30:10Z"),
      
      info: {
        genericName: "Acetaminophen",
        brandNames: ["Crocin", "Dolo", "Calpol"],
        category: "Analgesic, Antipyretic",
        
        description: "Paracetamol is a common pain reliever and fever reducer...",
        
        usedFor: [
          "Pain relief (headache, muscle pain, toothache)",
          "Fever reduction",
          "Cold and flu symptoms"
        ],
        
        dosageByAge: {
          adults: {
            regular: "500-1000mg every 4-6 hours",
            maximum: "4000mg per day",
            notes: "Do not exceed 8 tablets of 500mg in 24 hours"
          },
          children_6_12: {
            regular: "250-500mg every 4-6 hours",
            maximum: "2000mg per day",
            notes: "Based on weight: 10-15mg/kg per dose"
          },
          children_2_6: {
            regular: "120-250mg every 4-6 hours",
            maximum: "1000mg per day",
            notes: "Use pediatric formulation"
          },
          infants: {
            regular: "60-120mg every 4-6 hours",
            notes: "Consult pediatrician for exact dosing"
          }
        },
        
        sideEffects: {
          common: ["Nausea", "Stomach pain"],
          rare: ["Allergic reaction", "Liver damage (overdose)"],
          serious: ["Severe skin reaction (very rare)"]
        },
        
        warnings: [
          "Do not exceed recommended dose",
          "Avoid alcohol while taking",
          "Caution with liver disease",
          "Check other medications for paracetamol content"
        ],
        
        contraindications: [
          "Severe liver impairment",
          "Known allergy to paracetamol"
        ],
        
        interactions: [
          {
            drug: "Warfarin",
            severity: "Moderate",
            effect: "May increase bleeding risk"
          },
          {
            drug: "Alcohol",
            severity: "High",
            effect: "Increases liver damage risk"
          }
        ],
        
        storage: "Store below 25°C in a dry place",
        
        pregnancy: {
          category: "B",
          notes: "Generally considered safe, consult doctor"
        }
      }
    }
  ],
  
  // Chat History
  chatHistory: [
    {
      id: "chat-1",
      timestamp: ISODate("2025-12-20T10:35:00Z"),
      userType: "provider",
      userId: "uuid",
      
      messages: [
        {
          role: "user",
          content: "Can the patient take this with diabetes medication?",
          timestamp: ISODate("2025-12-20T10:35:00Z")
        },
        {
          role: "assistant",
          content: "Based on the prescription, Paracetamol is generally safe...",
          timestamp: ISODate("2025-12-20T10:35:02Z"),
          model: "claude-3.5-sonnet"
        }
      ]
    }
  ],
  
  // Sharing History
  shares: [
    {
      sharedAt: ISODate("2025-12-20T10:40:00Z"),
      sharedBy: "provider-uuid",
      sharedWith: "+91XXXXXXXXXX",
      method: "sms", // "sms" | "whatsapp" | "in-app"
      status: "delivered"
    }
  ],
  
  // Metadata
  status: "active", // "active" | "archived"
  createdAt: ISODate("2025-12-20T10:30:00Z"),
  updatedAt: ISODate("2025-12-20T10:40:00Z")
}

// Collection: chatSessions
{
  _id: ObjectId("..."),
  prescriptionId: ObjectId("..."),
  userId: "uuid",
  userType: "provider", // "provider" | "patient"
  
  context: {
    prescriptionSummary: "...",
    medications: ["Paracetamol", "Amoxicillin"]
  },
  
  messages: [
    {
      role: "system",
      content: "You are a pharmaceutical assistant...",
      timestamp: ISODate("...")
    },
    {
      role: "user", 
      content: "...",
      timestamp: ISODate("...")
    },
    {
      role: "assistant",
      content: "...",
      timestamp: ISODate("..."),
      tokenUsage: { input: 150, output: 200 }
    }
  ],
  
  tokenUsage: {
    total: 1500,
    input: 800,
    output: 700
  },
  
  createdAt: ISODate("..."),
  lastMessageAt: ISODate("...")
}
```

---

## 🔌 API Endpoints

### Authentication
```
POST   /api/v1/auth/register          # Register new user
POST   /api/v1/auth/login             # Login
POST   /api/v1/auth/send-otp          # Send OTP
POST   /api/v1/auth/verify-otp        # Verify OTP
POST   /api/v1/auth/refresh-token     # Refresh JWT
POST   /api/v1/auth/logout            # Logout
```

### Provider
```
POST   /api/v1/providers/register     # Register provider
GET    /api/v1/providers/profile      # Get profile
PUT    /api/v1/providers/profile      # Update profile
POST   /api/v1/providers/documents    # Upload documents
GET    /api/v1/providers/dashboard    # Dashboard stats
```

### Patient
```
POST   /api/v1/patients/register      # Register patient
GET    /api/v1/patients/profile       # Get profile
PUT    /api/v1/patients/profile       # Update profile
GET    /api/v1/patients/prescriptions # List prescriptions
```

### Prescription
```
POST   /api/v1/prescriptions/scan             # Scan prescription
GET    /api/v1/prescriptions/{id}             # Get prescription
GET    /api/v1/prescriptions                  # List prescriptions
DELETE /api/v1/prescriptions/{id}             # Delete prescription
POST   /api/v1/prescriptions/{id}/share       # Share with patient
GET    /api/v1/prescriptions/{id}/medicines   # Get medicine details
```

### AI/Chat
```
POST   /api/v1/ai/enrich-medicine     # Get medicine info
POST   /api/v1/ai/chat                # Chat with AI
GET    /api/v1/ai/chat/{sessionId}    # Get chat history
POST   /api/v1/ai/chat/{sessionId}    # Continue chat
```

### Search
```
GET    /api/v1/search/patients?phone={phone}  # Search patient by phone
GET    /api/v1/search/medicines?q={query}     # Search medicines
```

---

## 🔐 Security Requirements

1. **Authentication**: JWT with refresh tokens
2. **Authorization**: Role-based (Provider/Patient/Admin)
3. **Data Encryption**: AES-256 for sensitive data at rest
4. **API Security**: Rate limiting, request signing
5. **HIPAA Compliance**: Audit logs, data retention policies
6. **Image Security**: Signed URLs, auto-expiry

---

## 📊 Analytics & Monitoring

### Key Metrics
- Prescriptions scanned per day
- AI API usage (tokens, cost)
- User engagement (sessions, chat messages)
- Provider verification funnel
- Patient conversion rate

### Cost Tracking
- Gemini API usage per provider
- Claude API usage per chat session
- Monthly cost projections
- Per-scan cost analysis

---

## 🚀 Implementation Phases

### Phase 1 (MVP) - 4 weeks
- [ ] Provider registration & verification
- [ ] Prescription scanning with Gemini
- [ ] Basic medicine info display
- [ ] Patient sharing via phone number

### Phase 2 - 3 weeks
- [ ] Claude chatbot integration
- [ ] Patient app with history
- [ ] Enhanced medicine details
- [ ] Push notifications

### Phase 3 - 3 weeks
- [ ] WhatsApp integration
- [ ] Lab report scanning
- [ ] Medicine reminders
- [ ] Analytics dashboard

### Phase 4 - 2 weeks
- [ ] Multi-language support
- [ ] Offline mode
- [ ] Print/PDF export
- [ ] Admin dashboard

---

## 💰 Cost Estimation (Monthly)

| Service | Usage | Cost |
|---------|-------|------|
| Gemini Flash (OCR) | 50K scans | ~$50 |
| Gemini Pro (Fallback) | 5K scans | ~$40 |
| Claude Sonnet (Med Info) | 50K queries | ~$200 |
| Claude Haiku (Chat) | 100K messages | ~$50 |
| MS SQL Server (Azure) | Basic tier | ~$30 |
| MongoDB Atlas | M10 cluster | ~$60 |
| GCP App Engine | Flex instance | ~$50 |
| **Total** | | **~$480/month** |

---

## ✅ Success Criteria

1. **Performance**: Scan-to-result < 5 seconds
2. **Accuracy**: 95%+ OCR accuracy
3. **Adoption**: 100+ providers in first month
4. **Engagement**: 5+ scans per provider per day
5. **Satisfaction**: 4.5+ app rating

---

*Document approved for implementation.*
