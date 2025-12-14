# MedConnect - Technical Specification v2.1

## Updated Technology Stack

---

## 1. Technology Stack Overview

| Layer | Technology | Rationale |
|-------|------------|-----------|
| **Mobile App** | Flutter (Dart) | Single codebase for iOS/Android; excellent camera control libraries |
| **Backend API** | Python (FastAPI) | Native AI support, high performance (async), auto-documentation (Swagger) |
| **AI Model** | Gemini 1.5 Pro (Vertex AI) | Multimodal reasoning (Image-to-JSON); HIPAA compliant (via BAA) |
| **Relational DB** | PostgreSQL | User management, auth, complex relationship queries |
| **Document DB** | MongoDB | Storing variable schema medical records (Lab reports/Prescriptions) |
| **Storage** | AWS S3 / Google Cloud Storage | Encrypted storage for original raw images |
| **Cache** | Redis | Sessions, real-time data, rate limiting |
| **Real-time** | WebSocket (FastAPI) | Live notifications |

### Key Design Decision: Integer IDs vs UUIDs

| Aspect | INTEGER (BIGSERIAL) | UUID |
|--------|---------------------|------|
| **Index Size** | 8 bytes | 16 bytes |
| **Index Performance** | ✅ Faster B-tree operations | Slower comparisons |
| **Storage** | ✅ 50% smaller | Larger |
| **Joins** | ✅ Faster | Slower |
| **Security** | Predictable (use with auth) | Non-guessable |
| **Distributed** | Needs coordination | ✅ No collisions |

**Our Choice**: `BIGSERIAL` (auto-increment integers) for better indexing and query performance. Security handled via proper authentication.

---

## 2. System Architecture

```
┌─────────────────────────────────────────────────────────────────────────────────┐
│                                 CLIENT LAYER                                     │
│  ┌─────────────────────────────────────────────────────────────────────────┐    │
│  │                         Flutter Mobile App                               │    │
│  │  ┌───────────┐  ┌───────────┐  ┌───────────┐  ┌───────────────────┐    │    │
│  │  │  Doctor   │  │ Pharmacy  │  │    Lab    │  │  Delivery Agent   │    │    │
│  │  │  Module   │  │  Module   │  │  Module   │  │     Module        │    │    │
│  │  └───────────┘  └───────────┘  └───────────┘  └───────────────────┘    │    │
│  └─────────────────────────────────────────────────────────────────────────┘    │
└─────────────────────────────────────────────────────────────────────────────────┘
                                        │
                                        ▼
┌─────────────────────────────────────────────────────────────────────────────────┐
│                                 API GATEWAY                                      │
│                    (FastAPI with JWT Auth + Rate Limiting)                       │
└─────────────────────────────────────────────────────────────────────────────────┘
                                        │
                    ┌───────────────────┼───────────────────┐
                    ▼                   ▼                   ▼
┌──────────────────────┐  ┌──────────────────┐  ┌──────────────────────┐
│   Core API Services  │  │   AI Processing  │  │   Real-time Service  │
│      (FastAPI)       │  │  (Gemini 1.5 Pro)│  │    (WebSockets)      │
│                      │  │                  │  │                      │
│  • Auth Service      │  │  • OCR Service   │  │  • Notifications     │
│  • Patient Service   │  │  • Image Process │  │  • Live Updates      │
│  • Consult Service   │  │  • Data Extract  │  │  • Delivery Track    │
│  • Prescription Svc  │  │                  │  │                      │
│  • Delivery Service  │  │                  │  │                      │
└──────────┬───────────┘  └────────┬─────────┘  └──────────────────────┘
           │                       │
           ▼                       ▼
┌─────────────────────────────────────────────────────────────────────────────────┐
│                                 DATA LAYER                                       │
│                                                                                  │
│  ┌─────────────────┐  ┌─────────────────┐  ┌─────────────────┐  ┌───────────┐  │
│  │   PostgreSQL    │  │    MongoDB      │  │  Cloud Storage  │  │   Redis   │  │
│  │   (BIGSERIAL)   │  │                 │  │   (S3/GCS)      │  │           │  │
│  │  • Users        │  │  • Consultations│  │                 │  │  • Cache  │  │
│  │  • Doctors      │  │  • Prescriptions│  │  • Raw Images   │  │  • Sessions│ │
│  │  • Patients     │  │  • Lab Results  │  │  • Documents    │  │  • Pub/Sub│  │
│  │  • Pharmacies   │  │  • OCR Results  │  │                 │  │           │  │
│  │  • Deliveries   │  │                 │  │                 │  │           │  │
│  └─────────────────┘  └─────────────────┘  └─────────────────┘  └───────────┘  │
│                                                                                  │
└─────────────────────────────────────────────────────────────────────────────────┘
```

---

## 3. Database Strategy: Hybrid Approach

### Why Two Databases?

| Data Type | Database | Reason |
|-----------|----------|--------|
| Users, Auth, Relationships | **PostgreSQL** | ACID compliance, foreign keys, complex JOINs |
| Medical Records (variable schema) | **MongoDB** | Flexible schema for different lab formats, nested documents |

### Data Flow Example

```
Doctor captures consultation note
         │
         ▼
┌─────────────────────────────────────────┐
│ 1. Image uploaded to Cloud Storage      │
│    → Returns: image_url                 │
└─────────────────────────────────────────┘
         │
         ▼
┌─────────────────────────────────────────┐
│ 2. Create reference in PostgreSQL       │
│    consultations table (relational)     │
│    → Returns: consultation_id (BIGINT)  │
└─────────────────────────────────────────┘
         │
         ▼
┌─────────────────────────────────────────┐
│ 3. Gemini processes image               │
│    → Returns: structured JSON           │
└─────────────────────────────────────────┘
         │
         ▼
┌─────────────────────────────────────────┐
│ 4. Store OCR result in MongoDB          │
│    (links to PostgreSQL via consult_id) │
└─────────────────────────────────────────┘
```

---

## 4. PostgreSQL Schema (Relational Data)

```sql
-- =============================================
-- POSTGRESQL SCHEMA - Relational/Structured Data
-- Using BIGSERIAL for better indexing performance
-- =============================================

-- Enable extensions
CREATE EXTENSION IF NOT EXISTS "postgis";

-- Enum types
CREATE TYPE user_role AS ENUM ('doctor', 'pharmacy', 'lab', 'delivery_agent', 'admin');
CREATE TYPE gender_type AS ENUM ('male', 'female', 'other');
CREATE TYPE delivery_status AS ENUM ('pending', 'assigned', 'picked_up', 'in_transit', 'delivered', 'cancelled');
CREATE TYPE payment_status AS ENUM ('pending', 'paid', 'refunded');
CREATE TYPE prescription_status AS ENUM ('draft', 'shared', 'viewed', 'processing', 'ready', 'dispensed', 'delivered');

-- =============================================
-- USERS & AUTHENTICATION
-- =============================================

CREATE TABLE users (
    id BIGSERIAL PRIMARY KEY,
    phone VARCHAR(15) UNIQUE NOT NULL,
    email VARCHAR(255) UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    role user_role NOT NULL,
    is_verified BOOLEAN DEFAULT FALSE,
    is_active BOOLEAN DEFAULT TRUE,
    last_login TIMESTAMP,
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

CREATE TABLE refresh_tokens (
    id BIGSERIAL PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    token VARCHAR(500) NOT NULL,
    expires_at TIMESTAMP NOT NULL,
    created_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- DOCTORS
-- =============================================

CREATE TABLE doctors (
    id BIGSERIAL PRIMARY KEY,
    user_id BIGINT UNIQUE NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    full_name VARCHAR(255) NOT NULL,
    specialization VARCHAR(100),
    qualification VARCHAR(255),
    license_number VARCHAR(50) UNIQUE,
    experience_years INT,
    clinic_name VARCHAR(255),
    clinic_address TEXT,
    clinic_location GEOGRAPHY(POINT, 4326),
    consultation_fee DECIMAL(10,2),
    profile_photo_url VARCHAR(500),
    signature_url VARCHAR(500),
    share_data_globally BOOLEAN DEFAULT TRUE,
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- PATIENTS
-- =============================================

CREATE TABLE patients (
    id BIGSERIAL PRIMARY KEY,
    phone VARCHAR(15) UNIQUE NOT NULL,
    full_name VARCHAR(255) NOT NULL,
    date_of_birth DATE,
    gender gender_type,
    blood_group VARCHAR(5),
    address TEXT,
    city VARCHAR(100),
    pincode VARCHAR(10),
    location GEOGRAPHY(POINT, 4326),
    emergency_contact_name VARCHAR(255),
    emergency_contact_phone VARCHAR(15),
    profile_photo_url VARCHAR(500),
    registered_by_doctor_id BIGINT REFERENCES doctors(id),
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

-- Patient medical info (structured, rarely changes)
CREATE TABLE patient_medical_info (
    patient_id BIGINT PRIMARY KEY REFERENCES patients(id) ON DELETE CASCADE,
    allergies TEXT[],
    chronic_conditions TEXT[],
    current_medications TEXT[],
    surgical_history TEXT[],
    family_history JSONB,
    updated_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- PHARMACIES
-- =============================================

CREATE TABLE pharmacies (
    id BIGSERIAL PRIMARY KEY,
    user_id BIGINT UNIQUE NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    name VARCHAR(255) NOT NULL,
    license_number VARCHAR(50),
    gst_number VARCHAR(20),
    address TEXT NOT NULL,
    city VARCHAR(100),
    pincode VARCHAR(10),
    location GEOGRAPHY(POINT, 4326),
    phone VARCHAR(15),
    email VARCHAR(255),
    operating_hours JSONB,
    delivery_enabled BOOLEAN DEFAULT TRUE,
    delivery_radius_km DECIMAL(5,2) DEFAULT 5.0,
    is_active BOOLEAN DEFAULT TRUE,
    rating DECIMAL(2,1) DEFAULT 0,
    total_orders INT DEFAULT 0,
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- LABS
-- =============================================

CREATE TABLE labs (
    id BIGSERIAL PRIMARY KEY,
    user_id BIGINT UNIQUE NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    name VARCHAR(255) NOT NULL,
    license_number VARCHAR(50),
    address TEXT NOT NULL,
    city VARCHAR(100),
    pincode VARCHAR(10),
    location GEOGRAPHY(POINT, 4326),
    phone VARCHAR(15),
    email VARCHAR(255),
    services_offered TEXT[],
    home_collection_available BOOLEAN DEFAULT FALSE,
    is_active BOOLEAN DEFAULT TRUE,
    rating DECIMAL(2,1) DEFAULT 0,
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- DELIVERY AGENTS
-- =============================================

CREATE TABLE delivery_agents (
    id BIGSERIAL PRIMARY KEY,
    user_id BIGINT UNIQUE NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    full_name VARCHAR(255) NOT NULL,
    phone VARCHAR(15) NOT NULL,
    profile_photo_url VARCHAR(500),
    vehicle_type VARCHAR(20),
    vehicle_number VARCHAR(20),
    license_number VARCHAR(50),
    current_location GEOGRAPHY(POINT, 4326),
    is_available BOOLEAN DEFAULT TRUE,
    is_active BOOLEAN DEFAULT TRUE,
    rating DECIMAL(2,1) DEFAULT 5.0,
    total_deliveries INT DEFAULT 0,
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- CONSULTATIONS (Reference table - details in MongoDB)
-- =============================================

CREATE TABLE consultations (
    id BIGSERIAL PRIMARY KEY,
    patient_id BIGINT NOT NULL REFERENCES patients(id),
    doctor_id BIGINT NOT NULL REFERENCES doctors(id),
    consultation_date TIMESTAMP DEFAULT NOW(),
    original_image_url VARCHAR(500),
    mongo_document_id VARCHAR(50),  -- Reference to MongoDB document
    is_shared BOOLEAN DEFAULT TRUE,
    created_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- PRESCRIPTIONS (Reference table - details in MongoDB)
-- =============================================

CREATE TABLE prescriptions (
    id BIGSERIAL PRIMARY KEY,
    consultation_id BIGINT REFERENCES consultations(id),
    patient_id BIGINT NOT NULL REFERENCES patients(id),
    doctor_id BIGINT NOT NULL REFERENCES doctors(id),
    original_image_url VARCHAR(500),
    mongo_document_id VARCHAR(50),  -- Reference to MongoDB document
    status prescription_status DEFAULT 'draft',
    shared_with_pharmacy_id BIGINT REFERENCES pharmacies(id),
    shared_at TIMESTAMP,
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- LAB RESULTS (Reference table - details in MongoDB)
-- =============================================

CREATE TABLE lab_results (
    id BIGSERIAL PRIMARY KEY,
    patient_id BIGINT NOT NULL REFERENCES patients(id),
    referred_by_doctor_id BIGINT REFERENCES doctors(id),
    lab_id BIGINT REFERENCES labs(id),
    original_image_url VARCHAR(500),
    result_type VARCHAR(100),
    mongo_document_id VARCHAR(50),  -- Reference to MongoDB document
    test_date DATE,
    uploaded_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- DELIVERIES
-- =============================================

CREATE TABLE deliveries (
    id BIGSERIAL PRIMARY KEY,
    prescription_id BIGINT NOT NULL REFERENCES prescriptions(id),
    pharmacy_id BIGINT NOT NULL REFERENCES pharmacies(id),
    agent_id BIGINT REFERENCES delivery_agents(id),
    patient_id BIGINT NOT NULL REFERENCES patients(id),
    
    pickup_address TEXT NOT NULL,
    pickup_location GEOGRAPHY(POINT, 4326),
    delivery_address TEXT NOT NULL,
    delivery_location GEOGRAPHY(POINT, 4326),
    
    status delivery_status DEFAULT 'pending',
    
    medicine_amount DECIMAL(10,2),
    delivery_fee DECIMAL(10,2),
    total_amount DECIMAL(10,2),
    payment_method VARCHAR(20),
    payment_status payment_status DEFAULT 'pending',
    
    estimated_delivery_time TIMESTAMP,
    assigned_at TIMESTAMP,
    picked_up_at TIMESTAMP,
    delivered_at TIMESTAMP,
    
    delivery_notes TEXT,
    proof_of_delivery_url VARCHAR(500),
    
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- RELATIONSHIPS & FAVORITES
-- =============================================

CREATE TABLE doctor_pharmacy_favorites (
    id BIGSERIAL PRIMARY KEY,
    doctor_id BIGINT NOT NULL REFERENCES doctors(id) ON DELETE CASCADE,
    pharmacy_id BIGINT NOT NULL REFERENCES pharmacies(id) ON DELETE CASCADE,
    is_preferred BOOLEAN DEFAULT FALSE,
    created_at TIMESTAMP DEFAULT NOW(),
    UNIQUE(doctor_id, pharmacy_id)
);

CREATE TABLE doctor_lab_favorites (
    id BIGSERIAL PRIMARY KEY,
    doctor_id BIGINT NOT NULL REFERENCES doctors(id) ON DELETE CASCADE,
    lab_id BIGINT NOT NULL REFERENCES labs(id) ON DELETE CASCADE,
    is_preferred BOOLEAN DEFAULT FALSE,
    created_at TIMESTAMP DEFAULT NOW(),
    UNIQUE(doctor_id, lab_id)
);

-- Doctor-to-Doctor sharing permissions
CREATE TABLE doctor_sharing_permissions (
    id BIGSERIAL PRIMARY KEY,
    patient_id BIGINT NOT NULL REFERENCES patients(id),
    owner_doctor_id BIGINT NOT NULL REFERENCES doctors(id),
    shared_with_doctor_id BIGINT NOT NULL REFERENCES doctors(id),
    can_view BOOLEAN DEFAULT TRUE,
    can_add_records BOOLEAN DEFAULT FALSE,
    granted_at TIMESTAMP DEFAULT NOW(),
    expires_at TIMESTAMP,
    UNIQUE(patient_id, owner_doctor_id, shared_with_doctor_id)
);

-- =============================================
-- LAB REFERRALS
-- =============================================

CREATE TABLE lab_referrals (
    id BIGSERIAL PRIMARY KEY,
    patient_id BIGINT NOT NULL REFERENCES patients(id),
    doctor_id BIGINT NOT NULL REFERENCES doctors(id),
    lab_id BIGINT NOT NULL REFERENCES labs(id),
    tests_required TEXT[],
    clinical_notes TEXT,
    urgency VARCHAR(20) DEFAULT 'routine',
    status VARCHAR(20) DEFAULT 'pending',
    created_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- NOTIFICATIONS
-- =============================================

CREATE TABLE notifications (
    id BIGSERIAL PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    title VARCHAR(255) NOT NULL,
    message TEXT,
    type VARCHAR(50),
    reference_type VARCHAR(50),
    reference_id BIGINT,
    is_read BOOLEAN DEFAULT FALSE,
    created_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- AUDIT LOG (Optional - for compliance)
-- =============================================

CREATE TABLE audit_logs (
    id BIGSERIAL PRIMARY KEY,
    user_id BIGINT REFERENCES users(id),
    action VARCHAR(50) NOT NULL,
    table_name VARCHAR(50) NOT NULL,
    record_id BIGINT,
    old_values JSONB,
    new_values JSONB,
    ip_address INET,
    user_agent TEXT,
    created_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- INDEXES (Optimized for BIGINT)
-- =============================================

-- Users
CREATE INDEX idx_users_phone ON users(phone);
CREATE INDEX idx_users_email ON users(email);
CREATE INDEX idx_users_role ON users(role);

-- Patients
CREATE INDEX idx_patients_phone ON patients(phone);
CREATE INDEX idx_patients_name ON patients(full_name);
CREATE INDEX idx_patients_registered_by ON patients(registered_by_doctor_id);

-- Consultations
CREATE INDEX idx_consultations_patient ON consultations(patient_id);
CREATE INDEX idx_consultations_doctor ON consultations(doctor_id);
CREATE INDEX idx_consultations_date ON consultations(consultation_date DESC);
CREATE INDEX idx_consultations_patient_date ON consultations(patient_id, consultation_date DESC);

-- Prescriptions
CREATE INDEX idx_prescriptions_patient ON prescriptions(patient_id);
CREATE INDEX idx_prescriptions_doctor ON prescriptions(doctor_id);
CREATE INDEX idx_prescriptions_status ON prescriptions(status);
CREATE INDEX idx_prescriptions_pharmacy ON prescriptions(shared_with_pharmacy_id);
CREATE INDEX idx_prescriptions_patient_date ON prescriptions(patient_id, created_at DESC);

-- Lab Results
CREATE INDEX idx_lab_results_patient ON lab_results(patient_id);
CREATE INDEX idx_lab_results_doctor ON lab_results(referred_by_doctor_id);
CREATE INDEX idx_lab_results_lab ON lab_results(lab_id);
CREATE INDEX idx_lab_results_patient_date ON lab_results(patient_id, test_date DESC);

-- Deliveries
CREATE INDEX idx_deliveries_status ON deliveries(status);
CREATE INDEX idx_deliveries_agent ON deliveries(agent_id);
CREATE INDEX idx_deliveries_pharmacy ON deliveries(pharmacy_id);
CREATE INDEX idx_deliveries_patient ON deliveries(patient_id);
CREATE INDEX idx_deliveries_prescription ON deliveries(prescription_id);

-- Geolocation indexes (GIST for spatial queries)
CREATE INDEX idx_pharmacies_location ON pharmacies USING GIST(location);
CREATE INDEX idx_labs_location ON labs USING GIST(location);
CREATE INDEX idx_agents_location ON delivery_agents USING GIST(current_location);
CREATE INDEX idx_doctors_clinic_location ON doctors USING GIST(clinic_location);

-- Notifications
CREATE INDEX idx_notifications_user ON notifications(user_id, is_read);
CREATE INDEX idx_notifications_user_created ON notifications(user_id, created_at DESC);

-- Audit logs
CREATE INDEX idx_audit_logs_user ON audit_logs(user_id);
CREATE INDEX idx_audit_logs_table ON audit_logs(table_name, record_id);
CREATE INDEX idx_audit_logs_created ON audit_logs(created_at DESC);

-- =============================================
-- TRIGGERS
-- =============================================

-- Auto-update updated_at timestamp
CREATE OR REPLACE FUNCTION update_updated_at()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at = NOW();
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER update_users_updated_at 
    BEFORE UPDATE ON users
    FOR EACH ROW EXECUTE FUNCTION update_updated_at();

CREATE TRIGGER update_patients_updated_at 
    BEFORE UPDATE ON patients
    FOR EACH ROW EXECUTE FUNCTION update_updated_at();

CREATE TRIGGER update_doctors_updated_at 
    BEFORE UPDATE ON doctors
    FOR EACH ROW EXECUTE FUNCTION update_updated_at();

CREATE TRIGGER update_prescriptions_updated_at 
    BEFORE UPDATE ON prescriptions
    FOR EACH ROW EXECUTE FUNCTION update_updated_at();

CREATE TRIGGER update_pharmacies_updated_at 
    BEFORE UPDATE ON pharmacies
    FOR EACH ROW EXECUTE FUNCTION update_updated_at();

CREATE TRIGGER update_deliveries_updated_at 
    BEFORE UPDATE ON deliveries
    FOR EACH ROW EXECUTE FUNCTION update_updated_at();

-- =============================================
-- VIEWS (Common queries optimized)
-- =============================================

-- Patient timeline view
CREATE VIEW patient_timeline AS
SELECT 
    p.id AS patient_id,
    p.full_name AS patient_name,
    'consultation' AS record_type,
    c.id AS record_id,
    c.consultation_date AS record_date,
    d.full_name AS doctor_name,
    d.specialization,
    c.mongo_document_id
FROM patients p
JOIN consultations c ON p.id = c.patient_id
JOIN doctors d ON c.doctor_id = d.id

UNION ALL

SELECT 
    p.id AS patient_id,
    p.full_name AS patient_name,
    'lab_result' AS record_type,
    lr.id AS record_id,
    lr.test_date AS record_date,
    l.name AS source_name,
    lr.result_type AS specialization,
    lr.mongo_document_id
FROM patients p
JOIN lab_results lr ON p.id = lr.patient_id
LEFT JOIN labs l ON lr.lab_id = l.id

ORDER BY record_date DESC;

-- Active deliveries view
CREATE VIEW active_deliveries AS
SELECT 
    d.id AS delivery_id,
    d.status,
    d.created_at,
    p.full_name AS patient_name,
    p.phone AS patient_phone,
    d.delivery_address,
    ph.name AS pharmacy_name,
    ph.address AS pharmacy_address,
    da.full_name AS agent_name,
    da.phone AS agent_phone,
    d.total_amount,
    d.payment_status
FROM deliveries d
JOIN patients p ON d.patient_id = p.id
JOIN pharmacies ph ON d.pharmacy_id = ph.id
LEFT JOIN delivery_agents da ON d.agent_id = da.id
WHERE d.status NOT IN ('delivered', 'cancelled');
```

---

## 5. MongoDB Schema (Document Data)

```javascript
// =============================================
// MONGODB COLLECTIONS - Flexible Medical Records
// Note: consultation_id, patient_id, etc. are now BIGINT integers
// =============================================

// Collection: consultation_records
{
    "_id": ObjectId("..."),
    "consultation_id": 12345,  // Links to PostgreSQL (BIGINT)
    "patient_id": 1001,
    "doctor_id": 501,
    
    // Raw OCR output
    "raw_ocr_text": "Full extracted text...",
    "ocr_confidence": 0.92,
    "processing_model": "gemini-1.5-pro",
    "processed_at": ISODate("2024-01-15T10:30:00Z"),
    
    // Structured extracted data
    "extracted_data": {
        "chief_complaint": "Fever and body ache for 3 days",
        "history_of_present_illness": "Patient reports high fever...",
        "symptoms": [
            { "name": "fever", "duration": "3 days", "severity": "high" },
            { "name": "body ache", "duration": "3 days", "severity": "moderate" },
            { "name": "headache", "duration": "2 days", "severity": "mild" }
        ],
        "vital_signs": {
            "temperature": { "value": 101.2, "unit": "F" },
            "blood_pressure": { "systolic": 120, "diastolic": 80, "unit": "mmHg" },
            "pulse": { "value": 88, "unit": "bpm" },
            "spo2": { "value": 98, "unit": "%" },
            "weight": { "value": 70, "unit": "kg" }
        },
        "physical_examination": "Throat congested, mild lymphadenopathy",
        "diagnosis": {
            "primary": "Viral fever",
            "secondary": ["Upper respiratory tract infection"],
            "icd_codes": ["J06.9", "R50.9"]
        },
        "clinical_notes": "Advised rest and hydration...",
        "follow_up": {
            "required": true,
            "days": 5,
            "notes": "If fever persists"
        }
    },
    
    // Metadata
    "created_at": ISODate("2024-01-15T10:30:00Z"),
    "updated_at": ISODate("2024-01-15T10:30:00Z")
}

// Collection: prescription_records
{
    "_id": ObjectId("..."),
    "prescription_id": 5001,  // Links to PostgreSQL (BIGINT)
    "consultation_id": 12345,
    "patient_id": 1001,
    "doctor_id": 501,
    
    "raw_ocr_text": "...",
    "ocr_confidence": 0.89,
    
    "extracted_data": {
        "medicines": [
            {
                "name": "Paracetamol",
                "brand": "Dolo",
                "strength": "650mg",
                "form": "tablet",
                "dosage": {
                    "morning": 1,
                    "afternoon": 0,
                    "evening": 1,
                    "night": 0,
                    "frequency": "twice daily",
                    "timing": "after food"
                },
                "duration": {
                    "value": 5,
                    "unit": "days"
                },
                "quantity": 10,
                "instructions": "Take with warm water"
            },
            {
                "name": "Cetirizine",
                "brand": "Cetzine",
                "strength": "10mg",
                "form": "tablet",
                "dosage": {
                    "morning": 0,
                    "afternoon": 0,
                    "evening": 0,
                    "night": 1,
                    "frequency": "once daily",
                    "timing": "at bedtime"
                },
                "duration": {
                    "value": 5,
                    "unit": "days"
                },
                "quantity": 5,
                "instructions": null
            }
        ],
        "additional_instructions": "Drink plenty of fluids. Avoid cold drinks.",
        "diet_advice": "Light, easily digestible food",
        "tests_advised": ["CBC if fever persists"],
        "emergency_instructions": "Visit ER if fever > 103°F"
    },
    
    "created_at": ISODate("2024-01-15T10:35:00Z")
}

// Collection: lab_result_records
// Note: This has the most variable schema as different labs have different formats
{
    "_id": ObjectId("..."),
    "lab_result_id": 8001,  // Links to PostgreSQL (BIGINT)
    "patient_id": 1001,
    "lab_id": 201,
    "referred_by_doctor_id": 501,
    
    "raw_ocr_text": "...",
    "ocr_confidence": 0.94,
    
    "lab_info": {
        "name": "City Diagnostics",
        "address": "123 Main St",
        "accreditation": "NABL"
    },
    
    "test_info": {
        "name": "Complete Blood Count (CBC)",
        "category": "Hematology",
        "sample_type": "Blood",
        "sample_collected_at": ISODate("2024-01-14T09:00:00Z"),
        "report_generated_at": ISODate("2024-01-14T14:00:00Z")
    },
    
    // Flexible parameters structure for different test types
    "parameters": [
        {
            "group": "Red Blood Cell",
            "tests": [
                {
                    "name": "Hemoglobin",
                    "value": 14.5,
                    "unit": "g/dL",
                    "reference_range": { "min": 13.0, "max": 17.0 },
                    "flag": "normal"
                },
                {
                    "name": "RBC Count",
                    "value": 5.2,
                    "unit": "million/cumm",
                    "reference_range": { "min": 4.5, "max": 5.5 },
                    "flag": "normal"
                },
                {
                    "name": "PCV/Hematocrit",
                    "value": 42,
                    "unit": "%",
                    "reference_range": { "min": 40, "max": 50 },
                    "flag": "normal"
                }
            ]
        },
        {
            "group": "White Blood Cell",
            "tests": [
                {
                    "name": "Total WBC Count",
                    "value": 11500,
                    "unit": "/cumm",
                    "reference_range": { "min": 4000, "max": 11000 },
                    "flag": "high"
                },
                {
                    "name": "Neutrophils",
                    "value": 70,
                    "unit": "%",
                    "reference_range": { "min": 40, "max": 70 },
                    "flag": "normal"
                }
            ]
        },
        {
            "group": "Platelets",
            "tests": [
                {
                    "name": "Platelet Count",
                    "value": 250000,
                    "unit": "/cumm",
                    "reference_range": { "min": 150000, "max": 400000 },
                    "flag": "normal"
                }
            ]
        }
    ],
    
    "summary": {
        "abnormal_count": 1,
        "critical_count": 0,
        "interpretation": "Mild leukocytosis suggestive of infection"
    },
    
    "pathologist_remarks": "Findings consistent with viral infection",
    
    "created_at": ISODate("2024-01-14T14:30:00Z")
}

// =============================================
// MongoDB Indexes
// =============================================

// Consultation records - INTEGER index for fast lookups
db.consultation_records.createIndex({ "consultation_id": 1 }, { unique: true })
db.consultation_records.createIndex({ "patient_id": 1 })
db.consultation_records.createIndex({ "doctor_id": 1 })
db.consultation_records.createIndex({ "patient_id": 1, "created_at": -1 })
db.consultation_records.createIndex({ "created_at": -1 })

// Prescription records
db.prescription_records.createIndex({ "prescription_id": 1 }, { unique: true })
db.prescription_records.createIndex({ "patient_id": 1 })
db.prescription_records.createIndex({ "consultation_id": 1 })
db.prescription_records.createIndex({ "extracted_data.medicines.name": 1 })

// Lab result records
db.lab_result_records.createIndex({ "lab_result_id": 1 }, { unique: true })
db.lab_result_records.createIndex({ "patient_id": 1 })
db.lab_result_records.createIndex({ "lab_id": 1 })
db.lab_result_records.createIndex({ "parameters.tests.flag": 1 })
db.lab_result_records.createIndex({ "patient_id": 1, "created_at": -1 })
```

---

## 6. Backend Project Structure (FastAPI)

```
medconnect-backend/
├── app/
│   ├── __init__.py
│   ├── main.py                     # FastAPI app entry point
│   ├── config.py                   # Configuration settings
│   │
│   ├── api/
│   │   ├── __init__.py
│   │   ├── deps.py                 # Dependencies (auth, db sessions)
│   │   ├── v1/
│   │   │   ├── __init__.py
│   │   │   ├── router.py           # API router aggregator
│   │   │   ├── auth.py             # Authentication endpoints
│   │   │   ├── doctors.py          # Doctor endpoints
│   │   │   ├── patients.py         # Patient endpoints
│   │   │   ├── consultations.py    # Consultation endpoints
│   │   │   ├── prescriptions.py    # Prescription endpoints
│   │   │   ├── pharmacies.py       # Pharmacy endpoints
│   │   │   ├── labs.py             # Lab endpoints
│   │   │   ├── deliveries.py       # Delivery endpoints
│   │   │   └── agents.py           # Delivery agent endpoints
│   │
│   ├── core/
│   │   ├── __init__.py
│   │   ├── security.py             # JWT, password hashing
│   │   ├── config.py               # Settings from env
│   │   └── exceptions.py           # Custom exceptions
│   │
│   ├── db/
│   │   ├── __init__.py
│   │   ├── postgresql.py           # PostgreSQL connection
│   │   ├── mongodb.py              # MongoDB connection
│   │   └── redis.py                # Redis connection
│   │
│   ├── models/
│   │   ├── __init__.py
│   │   ├── postgresql/             # SQLAlchemy models
│   │   │   ├── user.py
│   │   │   ├── doctor.py
│   │   │   ├── patient.py
│   │   │   ├── consultation.py
│   │   │   ├── prescription.py
│   │   │   ├── pharmacy.py
│   │   │   ├── lab.py
│   │   │   ├── delivery.py
│   │   │   └── agent.py
│   │   │
│   │   └── mongodb/                # Pydantic models for MongoDB
│   │       ├── consultation_record.py
│   │       ├── prescription_record.py
│   │       └── lab_result_record.py
│   │
│   ├── schemas/                    # Pydantic schemas (API I/O)
│   │   ├── __init__.py
│   │   ├── auth.py
│   │   ├── user.py
│   │   ├── patient.py
│   │   ├── consultation.py
│   │   ├── prescription.py
│   │   └── ...
│   │
│   ├── services/
│   │   ├── __init__.py
│   │   ├── auth_service.py
│   │   ├── patient_service.py
│   │   ├── consultation_service.py
│   │   ├── prescription_service.py
│   │   ├── delivery_service.py
│   │   ├── notification_service.py
│   │   └── ai/
│   │       ├── __init__.py
│   │       ├── gemini_service.py   # Gemini API integration
│   │       ├── ocr_processor.py    # Image processing
│   │       └── prompts.py          # AI prompts
│   │
│   ├── utils/
│   │   ├── __init__.py
│   │   ├── storage.py              # S3/GCS helpers
│   │   ├── sms.py                  # SMS/OTP service
│   │   └── helpers.py
│   │
│   └── websocket/
│       ├── __init__.py
│       ├── manager.py              # WebSocket connection manager
│       └── handlers.py             # Event handlers
│
├── alembic/                        # Database migrations
│   ├── versions/
│   └── env.py
│
├── tests/
│   ├── __init__.py
│   ├── conftest.py
│   ├── test_auth.py
│   ├── test_patients.py
│   └── ...
│
├── requirements.txt
├── Dockerfile
├── docker-compose.yml
├── .env.example
└── README.md
```

---

## 7. Core Backend Implementation

### 7.1 SQLAlchemy Models (with Integer IDs)

```python
# app/models/postgresql/base.py

from sqlalchemy import Column, BigInteger, DateTime, func
from sqlalchemy.orm import DeclarativeBase

class Base(DeclarativeBase):
    pass

class TimestampMixin:
    """Mixin for created_at and updated_at timestamps"""
    created_at = Column(DateTime, server_default=func.now(), nullable=False)
    updated_at = Column(DateTime, server_default=func.now(), onupdate=func.now(), nullable=False)
```

```python
# app/models/postgresql/user.py

from sqlalchemy import Column, BigInteger, String, Boolean, DateTime, Enum
from sqlalchemy.orm import relationship
import enum

from .base import Base, TimestampMixin

class UserRole(enum.Enum):
    doctor = "doctor"
    pharmacy = "pharmacy"
    lab = "lab"
    delivery_agent = "delivery_agent"
    admin = "admin"

class User(Base, TimestampMixin):
    __tablename__ = "users"
    
    id = Column(BigInteger, primary_key=True, autoincrement=True)
    phone = Column(String(15), unique=True, nullable=False, index=True)
    email = Column(String(255), unique=True, index=True)
    password_hash = Column(String(255), nullable=False)
    role = Column(Enum(UserRole), nullable=False)
    is_verified = Column(Boolean, default=False)
    is_active = Column(Boolean, default=True)
    last_login = Column(DateTime)
    
    # Relationships
    doctor = relationship("Doctor", back_populates="user", uselist=False)
    pharmacy = relationship("Pharmacy", back_populates="user", uselist=False)
    lab = relationship("Lab", back_populates="user", uselist=False)
    delivery_agent = relationship("DeliveryAgent", back_populates="user", uselist=False)
```

```python
# app/models/postgresql/patient.py

from sqlalchemy import Column, BigInteger, String, Date, Text, ForeignKey, Enum
from sqlalchemy.dialects.postgresql import ARRAY
from sqlalchemy.orm import relationship
from geoalchemy2 import Geography
import enum

from .base import Base, TimestampMixin

class Gender(enum.Enum):
    male = "male"
    female = "female"
    other = "other"

class Patient(Base, TimestampMixin):
    __tablename__ = "patients"
    
    id = Column(BigInteger, primary_key=True, autoincrement=True)
    phone = Column(String(15), unique=True, nullable=False, index=True)
    full_name = Column(String(255), nullable=False, index=True)
    date_of_birth = Column(Date)
    gender = Column(Enum(Gender))
    blood_group = Column(String(5))
    address = Column(Text)
    city = Column(String(100))
    pincode = Column(String(10))
    location = Column(Geography(geometry_type='POINT', srid=4326))
    emergency_contact_name = Column(String(255))
    emergency_contact_phone = Column(String(15))
    profile_photo_url = Column(String(500))
    registered_by_doctor_id = Column(BigInteger, ForeignKey("doctors.id"))
    
    # Relationships
    registered_by = relationship("Doctor", back_populates="registered_patients")
    consultations = relationship("Consultation", back_populates="patient")
    prescriptions = relationship("Prescription", back_populates="patient")
    lab_results = relationship("LabResult", back_populates="patient")
    medical_info = relationship("PatientMedicalInfo", back_populates="patient", uselist=False)
```

```python
# app/models/postgresql/consultation.py

from sqlalchemy import Column, BigInteger, String, DateTime, Boolean, ForeignKey, func
from sqlalchemy.orm import relationship

from .base import Base

class Consultation(Base):
    __tablename__ = "consultations"
    
    id = Column(BigInteger, primary_key=True, autoincrement=True)
    patient_id = Column(BigInteger, ForeignKey("patients.id"), nullable=False, index=True)
    doctor_id = Column(BigInteger, ForeignKey("doctors.id"), nullable=False, index=True)
    consultation_date = Column(DateTime, server_default=func.now())
    original_image_url = Column(String(500))
    mongo_document_id = Column(String(50))  # Reference to MongoDB
    is_shared = Column(Boolean, default=True)
    created_at = Column(DateTime, server_default=func.now())
    
    # Relationships
    patient = relationship("Patient", back_populates="consultations")
    doctor = relationship("Doctor", back_populates="consultations")
    prescription = relationship("Prescription", back_populates="consultation", uselist=False)
```

### 7.2 Pydantic Schemas (API Input/Output)

```python
# app/schemas/patient.py

from pydantic import BaseModel, Field
from typing import Optional, List
from datetime import date, datetime
from enum import Enum

class Gender(str, Enum):
    male = "male"
    female = "female"
    other = "other"

class PatientBase(BaseModel):
    phone: str = Field(..., min_length=10, max_length=15)
    full_name: str = Field(..., min_length=1, max_length=255)
    date_of_birth: Optional[date] = None
    gender: Optional[Gender] = None
    blood_group: Optional[str] = Field(None, max_length=5)
    address: Optional[str] = None
    city: Optional[str] = None
    pincode: Optional[str] = None
    emergency_contact_name: Optional[str] = None
    emergency_contact_phone: Optional[str] = None

class PatientCreate(PatientBase):
    pass

class PatientUpdate(BaseModel):
    full_name: Optional[str] = None
    date_of_birth: Optional[date] = None
    gender: Optional[Gender] = None
    blood_group: Optional[str] = None
    address: Optional[str] = None
    city: Optional[str] = None
    pincode: Optional[str] = None

class PatientMedicalInfoUpdate(BaseModel):
    allergies: Optional[List[str]] = None
    chronic_conditions: Optional[List[str]] = None
    current_medications: Optional[List[str]] = None
    surgical_history: Optional[List[str]] = None

class PatientResponse(PatientBase):
    id: int  # BIGINT maps to int in Python
    registered_by_doctor_id: Optional[int] = None
    created_at: datetime
    updated_at: datetime
    
    class Config:
        from_attributes = True

class PatientWithMedicalInfo(PatientResponse):
    allergies: Optional[List[str]] = None
    chronic_conditions: Optional[List[str]] = None
```

```python
# app/schemas/consultation.py

from pydantic import BaseModel
from typing import Optional, Dict, Any, List
from datetime import datetime

class SymptomDetail(BaseModel):
    name: str
    duration: Optional[str] = None
    severity: Optional[str] = None

class VitalSigns(BaseModel):
    temperature: Optional[Dict[str, Any]] = None
    blood_pressure: Optional[Dict[str, Any]] = None
    pulse: Optional[Dict[str, Any]] = None
    spo2: Optional[Dict[str, Any]] = None
    weight: Optional[Dict[str, Any]] = None

class DiagnosisDetail(BaseModel):
    primary: Optional[str] = None
    secondary: Optional[List[str]] = None
    icd_codes: Optional[List[str]] = None

class ExtractedConsultationData(BaseModel):
    chief_complaint: Optional[str] = None
    history_of_present_illness: Optional[str] = None
    symptoms: Optional[List[SymptomDetail]] = None
    vital_signs: Optional[VitalSigns] = None
    physical_examination: Optional[str] = None
    diagnosis: Optional[DiagnosisDetail] = None
    clinical_notes: Optional[str] = None
    follow_up: Optional[Dict[str, Any]] = None

class ConsultationCreate(BaseModel):
    patient_id: int

class ConsultationResponse(BaseModel):
    id: int
    patient_id: int
    doctor_id: int
    consultation_date: datetime
    original_image_url: Optional[str] = None
    extracted_data: Optional[ExtractedConsultationData] = None
    ocr_confidence: Optional[float] = None
    is_shared: bool = True
    created_at: datetime
    
    class Config:
        from_attributes = True
```

### 7.3 Consultation Service

```python
# app/services/consultation_service.py

from sqlalchemy.ext.asyncio import AsyncSession
from sqlalchemy import select
from typing import Optional, List
from motor.motor_asyncio import AsyncIOMotorDatabase

from app.models.postgresql.consultation import Consultation
from app.schemas.consultation import ConsultationCreate, ConsultationResponse, ExtractedConsultationData
from app.services.ai.gemini_service import gemini_service
from app.utils.storage import upload_to_cloud_storage

class ConsultationService:
    
    async def create_consultation(
        self,
        db: AsyncSession,
        mongodb: AsyncIOMotorDatabase,
        doctor_id: int,
        patient_id: int,
        image_data: Optional[bytes] = None,
        image_filename: Optional[str] = None,
        content_type: str = "image/jpeg"
    ) -> ConsultationResponse:
        """
        Create a new consultation with optional image processing.
        """
        image_url = None
        ocr_result = None
        mongo_doc_id = None
        
        # 1. Upload image to cloud storage if provided
        if image_data:
            image_url = await upload_to_cloud_storage(
                file_data=image_data,
                filename=f"consultations/{doctor_id}/{patient_id}/{image_filename}",
                content_type=content_type
            )
            
            # 2. Process with Gemini OCR
            ocr_result = await gemini_service.process_consultation_image(
                image_data=image_data,
                mime_type=content_type
            )
        
        # 3. Create consultation in PostgreSQL
        consultation = Consultation(
            patient_id=patient_id,
            doctor_id=doctor_id,
            original_image_url=image_url
        )
        db.add(consultation)
        await db.commit()
        await db.refresh(consultation)
        
        # 4. Store OCR result in MongoDB
        if ocr_result and "error" not in ocr_result:
            mongo_doc = {
                "consultation_id": consultation.id,  # Integer ID
                "patient_id": patient_id,
                "doctor_id": doctor_id,
                "raw_ocr_text": ocr_result.get("raw_ocr_text"),
                "ocr_confidence": ocr_result.get("confidence"),
                "processing_model": "gemini-1.5-pro",
                "extracted_data": ocr_result.get("extracted_data", {}),
                "created_at": consultation.created_at
            }
            
            result = await mongodb.consultation_records.insert_one(mongo_doc)
            mongo_doc_id = str(result.inserted_id)
            
            # Update PostgreSQL with MongoDB reference
            consultation.mongo_document_id = mongo_doc_id
            await db.commit()
        
        # Build response
        extracted_data = None
        if ocr_result and "extracted_data" in ocr_result:
            extracted_data = ExtractedConsultationData(**ocr_result["extracted_data"])
        
        return ConsultationResponse(
            id=consultation.id,
            patient_id=consultation.patient_id,
            doctor_id=consultation.doctor_id,
            consultation_date=consultation.consultation_date,
            original_image_url=image_url,
            extracted_data=extracted_data,
            ocr_confidence=ocr_result.get("confidence") if ocr_result else None,
            is_shared=consultation.is_shared,
            created_at=consultation.created_at
        )
    
    async def get_consultation(
        self,
        db: AsyncSession,
        mongodb: AsyncIOMotorDatabase,
        consultation_id: int
    ) -> Optional[ConsultationResponse]:
        """
        Get consultation by ID with OCR data from MongoDB.
        """
        # Get from PostgreSQL
        result = await db.execute(
            select(Consultation).where(Consultation.id == consultation_id)
        )
        consultation = result.scalar_one_or_none()
        
        if not consultation:
            return None
        
        # Get OCR data from MongoDB
        extracted_data = None
        ocr_confidence = None
        
        if consultation.mongo_document_id:
            from bson import ObjectId
            mongo_doc = await mongodb.consultation_records.find_one(
                {"_id": ObjectId(consultation.mongo_document_id)}
            )
            if mongo_doc:
                extracted_data = ExtractedConsultationData(**mongo_doc.get("extracted_data", {}))
                ocr_confidence = mongo_doc.get("ocr_confidence")
        
        return ConsultationResponse(
            id=consultation.id,
            patient_id=consultation.patient_id,
            doctor_id=consultation.doctor_id,
            consultation_date=consultation.consultation_date,
            original_image_url=consultation.original_image_url,
            extracted_data=extracted_data,
            ocr_confidence=ocr_confidence,
            is_shared=consultation.is_shared,
            created_at=consultation.created_at
        )
    
    async def get_patient_consultations(
        self,
        db: AsyncSession,
        mongodb: AsyncIOMotorDatabase,
        patient_id: int,
        limit: int = 20,
        offset: int = 0
    ) -> List[ConsultationResponse]:
        """
        Get all consultations for a patient with pagination.
        """
        result = await db.execute(
            select(Consultation)
            .where(Consultation.patient_id == patient_id)
            .order_by(Consultation.consultation_date.desc())
            .limit(limit)
            .offset(offset)
        )
        consultations = result.scalars().all()
        
        responses = []
        for consultation in consultations:
            # Fetch MongoDB data
            extracted_data = None
            ocr_confidence = None
            
            if consultation.mongo_document_id:
                from bson import ObjectId
                mongo_doc = await mongodb.consultation_records.find_one(
                    {"_id": ObjectId(consultation.mongo_document_id)}
                )
                if mongo_doc:
                    extracted_data = ExtractedConsultationData(**mongo_doc.get("extracted_data", {}))
                    ocr_confidence = mongo_doc.get("ocr_confidence")
            
            responses.append(ConsultationResponse(
                id=consultation.id,
                patient_id=consultation.patient_id,
                doctor_id=consultation.doctor_id,
                consultation_date=consultation.consultation_date,
                original_image_url=consultation.original_image_url,
                extracted_data=extracted_data,
                ocr_confidence=ocr_confidence,
                is_shared=consultation.is_shared,
                created_at=consultation.created_at
            ))
        
        return responses


consultation_service = ConsultationService()
```

### 7.4 Gemini AI Service

```python
# app/services/ai/gemini_service.py

import google.generativeai as genai
from google.generativeai.types import HarmCategory, HarmBlockThreshold
import json
import base64
from typing import Dict, Any

from app.core.config import settings
from app.services.ai.prompts import (
    CONSULTATION_OCR_PROMPT,
    PRESCRIPTION_OCR_PROMPT,
    LAB_RESULT_OCR_PROMPT
)

class GeminiOCRService:
    def __init__(self):
        genai.configure(api_key=settings.GOOGLE_API_KEY)
        self.model = genai.GenerativeModel(settings.GEMINI_MODEL)
        
        # Safety settings for medical content
        self.safety_settings = {
            HarmCategory.HARM_CATEGORY_HARASSMENT: HarmBlockThreshold.BLOCK_NONE,
            HarmCategory.HARM_CATEGORY_HATE_SPEECH: HarmBlockThreshold.BLOCK_NONE,
            HarmCategory.HARM_CATEGORY_SEXUALLY_EXPLICIT: HarmBlockThreshold.BLOCK_NONE,
            HarmCategory.HARM_CATEGORY_DANGEROUS_CONTENT: HarmBlockThreshold.BLOCK_NONE,
        }
        
        self.generation_config = {
            "temperature": 0.1,  # Low temperature for accurate extraction
            "top_p": 0.95,
            "top_k": 40,
            "max_output_tokens": 8192,
        }
    
    async def process_consultation_image(
        self, 
        image_data: bytes, 
        mime_type: str = "image/jpeg"
    ) -> Dict[str, Any]:
        """
        Process a handwritten consultation note and extract structured data.
        """
        try:
            image_part = {
                "mime_type": mime_type,
                "data": base64.b64encode(image_data).decode("utf-8")
            }
            
            response = await self.model.generate_content_async(
                [CONSULTATION_OCR_PROMPT, image_part],
                generation_config=self.generation_config,
                safety_settings=self.safety_settings
            )
            
            return self._parse_json_response(response.text)
            
        except Exception as e:
            return {
                "error": str(e),
                "raw_response": None,
                "confidence": 0.0
            }
    
    async def process_prescription_image(
        self, 
        image_data: bytes,
        mime_type: str = "image/jpeg"
    ) -> Dict[str, Any]:
        """
        Process a prescription image and extract medicine details.
        """
        try:
            image_part = {
                "mime_type": mime_type,
                "data": base64.b64encode(image_data).decode("utf-8")
            }
            
            response = await self.model.generate_content_async(
                [PRESCRIPTION_OCR_PROMPT, image_part],
                generation_config=self.generation_config,
                safety_settings=self.safety_settings
            )
            
            return self._parse_json_response(response.text)
            
        except Exception as e:
            return {
                "error": str(e),
                "raw_response": None,
                "confidence": 0.0
            }
    
    async def process_lab_result_image(
        self, 
        image_data: bytes,
        mime_type: str = "image/jpeg"
    ) -> Dict[str, Any]:
        """
        Process a lab result document with variable format.
        """
        try:
            image_part = {
                "mime_type": mime_type,
                "data": base64.b64encode(image_data).decode("utf-8")
            }
            
            response = await self.model.generate_content_async(
                [LAB_RESULT_OCR_PROMPT, image_part],
                generation_config=self.generation_config,
                safety_settings=self.safety_settings
            )
            
            return self._parse_json_response(response.text)
            
        except Exception as e:
            return {
                "error": str(e),
                "raw_response": None,
                "confidence": 0.0
            }
    
    def _parse_json_response(self, text: str) -> Dict[str, Any]:
        """Extract JSON from Gemini's response."""
        try:
            # Find JSON block in response
            start = text.find('{')
            end = text.rfind('}') + 1
            
            if start != -1 and end > start:
                json_str = text[start:end]
                return json.loads(json_str)
            
            return {"error": "No JSON found in response", "raw_text": text}
            
        except json.JSONDecodeError as e:
            return {"error": f"JSON parse error: {str(e)}", "raw_text": text}


# Singleton instance
gemini_service = GeminiOCRService()
```

### 7.5 AI Prompts

```python
# app/services/ai/prompts.py

CONSULTATION_OCR_PROMPT = """You are a medical document analyzer. Analyze this handwritten consultation note from a doctor and extract information into structured JSON format.

IMPORTANT INSTRUCTIONS:
1. Extract ALL readable information
2. If a field is not present or unreadable, use null
3. Be precise with medical terminology
4. Maintain original language where possible (transliterate if needed)
5. Estimate your confidence (0.0 to 1.0) based on handwriting clarity

OUTPUT FORMAT (JSON only, no other text):
{
    "raw_ocr_text": "Complete transcription of all text visible",
    "confidence": 0.85,
    "extracted_data": {
        "chief_complaint": "Main reason for visit",
        "history_of_present_illness": "Detailed history if written",
        "symptoms": [
            {
                "name": "symptom name",
                "duration": "how long",
                "severity": "mild/moderate/severe"
            }
        ],
        "vital_signs": {
            "temperature": {"value": 98.6, "unit": "F"},
            "blood_pressure": {"systolic": 120, "diastolic": 80, "unit": "mmHg"},
            "pulse": {"value": 72, "unit": "bpm"},
            "spo2": {"value": 98, "unit": "%"},
            "weight": {"value": null, "unit": "kg"},
            "height": {"value": null, "unit": "cm"}
        },
        "physical_examination": "Examination findings",
        "diagnosis": {
            "primary": "Main diagnosis",
            "secondary": ["Other diagnoses"],
            "differential": ["Possible alternatives"]
        },
        "clinical_notes": "Additional notes",
        "advice": "Non-medication advice given",
        "follow_up": {
            "required": true,
            "days": 5,
            "notes": "Condition for follow-up"
        }
    }
}"""

PRESCRIPTION_OCR_PROMPT = """You are a medical prescription analyzer. Extract medicine information from this prescription image into structured JSON format.

IMPORTANT INSTRUCTIONS:
1. Be VERY precise with medicine names and strengths
2. Common dosage formats: 1-0-1 (morning-afternoon-night), BD (twice daily), TDS (thrice daily), OD (once daily), SOS (as needed)
3. Include brand names if visible
4. Note timing: before food (AC), after food (PC), at bedtime (HS)
5. Calculate quantity if duration is given

OUTPUT FORMAT (JSON only):
{
    "raw_ocr_text": "Full transcription",
    "confidence": 0.85,
    "extracted_data": {
        "medicines": [
            {
                "name": "Generic name",
                "brand": "Brand name if visible",
                "strength": "500mg",
                "form": "tablet/capsule/syrup/injection",
                "dosage": {
                    "morning": 1,
                    "afternoon": 0,
                    "evening": 1,
                    "night": 0,
                    "frequency": "twice daily",
                    "timing": "after food"
                },
                "duration": {
                    "value": 5,
                    "unit": "days"
                },
                "quantity": 10,
                "instructions": "Special instructions if any"
            }
        ],
        "additional_instructions": "General instructions",
        "diet_advice": "Dietary recommendations",
        "tests_advised": ["List of tests to do"],
        "next_visit": "Follow-up date if mentioned",
        "emergency_instructions": "When to seek immediate care"
    }
}"""

LAB_RESULT_OCR_PROMPT = """You are a medical lab report analyzer. Extract all information from this lab result document into structured JSON format.

IMPORTANT INSTRUCTIONS:
1. Extract EVERY parameter with its value, unit, and reference range
2. Flag abnormal values: "high", "low", "critical_high", "critical_low", "normal"
3. Group related parameters together
4. Note the lab name and report details
5. Handle different lab report formats flexibly

OUTPUT FORMAT (JSON only):
{
    "raw_ocr_text": "Full transcription",
    "confidence": 0.90,
    "lab_info": {
        "name": "Laboratory name",
        "address": "Address if visible",
        "phone": "Phone if visible",
        "accreditation": "NABL/CAP if mentioned"
    },
    "patient_info_on_report": {
        "name": "Patient name on report",
        "age": "Age",
        "gender": "Gender",
        "sample_id": "Sample/Barcode number"
    },
    "test_info": {
        "name": "Test name (e.g., Complete Blood Count)",
        "category": "Hematology/Biochemistry/etc",
        "sample_type": "Blood/Urine/etc",
        "sample_collected_at": "Collection datetime",
        "report_generated_at": "Report datetime"
    },
    "parameters": [
        {
            "group": "Group name (e.g., Red Blood Cell)",
            "tests": [
                {
                    "name": "Parameter name",
                    "value": 14.5,
                    "unit": "g/dL",
                    "reference_range": {
                        "min": 13.0,
                        "max": 17.0,
                        "text": "13.0 - 17.0"
                    },
                    "flag": "normal/high/low/critical_high/critical_low"
                }
            ]
        }
    ],
    "summary": {
        "abnormal_count": 2,
        "critical_count": 0,
        "interpretation": "Brief interpretation if present"
    },
    "pathologist_remarks": "Doctor's comments if any",
    "pathologist_name": "Signing doctor's name"
}"""
```

---

## 8. Flutter App Structure

```
medconnect_app/
├── lib/
│   ├── main.dart
│   ├── app.dart
│   │
│   ├── config/
│   │   ├── app_config.dart
│   │   ├── routes.dart
│   │   └── theme.dart
│   │
│   ├── core/
│   │   ├── constants/
│   │   │   ├── api_constants.dart
│   │   │   ├── app_constants.dart
│   │   │   └── storage_keys.dart
│   │   ├── errors/
│   │   │   ├── exceptions.dart
│   │   │   └── failures.dart
│   │   ├── network/
│   │   │   ├── api_client.dart
│   │   │   ├── api_interceptor.dart
│   │   │   └── network_info.dart
│   │   └── utils/
│   │       ├── validators.dart
│   │       ├── formatters.dart
│   │       └── helpers.dart
│   │
│   ├── data/
│   │   ├── models/
│   │   │   ├── user_model.dart
│   │   │   ├── patient_model.dart
│   │   │   ├── consultation_model.dart
│   │   │   ├── prescription_model.dart
│   │   │   └── ...
│   │   ├── repositories/
│   │   │   ├── auth_repository.dart
│   │   │   ├── patient_repository.dart
│   │   │   ├── consultation_repository.dart
│   │   │   └── ...
│   │   └── datasources/
│   │       ├── remote/
│   │       │   ├── auth_remote_datasource.dart
│   │       │   └── ...
│   │       └── local/
│   │           ├── auth_local_datasource.dart
│   │           └── ...
│   │
│   ├── domain/
│   │   ├── entities/
│   │   │   ├── user.dart
│   │   │   ├── patient.dart
│   │   │   └── ...
│   │   ├── repositories/
│   │   │   └── (abstract repository interfaces)
│   │   └── usecases/
│   │       ├── auth/
│   │       ├── patient/
│   │       └── ...
│   │
│   ├── presentation/
│   │   ├── common/
│   │   │   ├── widgets/
│   │   │   │   ├── custom_button.dart
│   │   │   │   ├── loading_indicator.dart
│   │   │   │   ├── error_widget.dart
│   │   │   │   └── ...
│   │   │   └── dialogs/
│   │   │
│   │   ├── doctor/
│   │   │   ├── screens/
│   │   │   │   ├── dashboard_screen.dart
│   │   │   │   ├── patient_search_screen.dart
│   │   │   │   ├── patient_detail_screen.dart
│   │   │   │   ├── new_consultation_screen.dart
│   │   │   │   ├── prescription_screen.dart
│   │   │   │   └── settings_screen.dart
│   │   │   ├── widgets/
│   │   │   │   ├── patient_card.dart
│   │   │   │   ├── consultation_timeline.dart
│   │   │   │   ├── camera_capture_widget.dart
│   │   │   │   └── ...
│   │   │   └── bloc/
│   │   │       ├── patient_bloc.dart
│   │   │       ├── consultation_bloc.dart
│   │   │       └── ...
│   │   │
│   │   ├── pharmacy/
│   │   ├── lab/
│   │   └── delivery/
│   │
│   └── services/
│       ├── camera_service.dart
│       ├── location_service.dart
│       ├── notification_service.dart
│       └── websocket_service.dart
│
├── assets/
├── test/
├── pubspec.yaml
└── README.md
```

---

## 9. Flutter Key Models (with Integer IDs)

```dart
// lib/data/models/patient_model.dart

import 'package:json_annotation/json_annotation.dart';

part 'patient_model.g.dart';

@JsonSerializable()
class PatientModel {
  final int id;  // Integer ID from PostgreSQL
  final String phone;
  @JsonKey(name: 'full_name')
  final String fullName;
  @JsonKey(name: 'date_of_birth')
  final DateTime? dateOfBirth;
  final String? gender;
  @JsonKey(name: 'blood_group')
  final String? bloodGroup;
  final String? address;
  final String? city;
  final String? pincode;
  @JsonKey(name: 'emergency_contact_name')
  final String? emergencyContactName;
  @JsonKey(name: 'emergency_contact_phone')
  final String? emergencyContactPhone;
  @JsonKey(name: 'profile_photo_url')
  final String? profilePhotoUrl;
  @JsonKey(name: 'registered_by_doctor_id')
  final int? registeredByDoctorId;
  @JsonKey(name: 'created_at')
  final DateTime createdAt;
  @JsonKey(name: 'updated_at')
  final DateTime updatedAt;

  // Medical info (optional, from joined query)
  final List<String>? allergies;
  @JsonKey(name: 'chronic_conditions')
  final List<String>? chronicConditions;

  PatientModel({
    required this.id,
    required this.phone,
    required this.fullName,
    this.dateOfBirth,
    this.gender,
    this.bloodGroup,
    this.address,
    this.city,
    this.pincode,
    this.emergencyContactName,
    this.emergencyContactPhone,
    this.profilePhotoUrl,
    this.registeredByDoctorId,
    required this.createdAt,
    required this.updatedAt,
    this.allergies,
    this.chronicConditions,
  });

  factory PatientModel.fromJson(Map<String, dynamic> json) =>
      _$PatientModelFromJson(json);

  Map<String, dynamic> toJson() => _$PatientModelToJson(this);

  int get age {
    if (dateOfBirth == null) return 0;
    final now = DateTime.now();
    int age = now.year - dateOfBirth!.year;
    if (now.month < dateOfBirth!.month ||
        (now.month == dateOfBirth!.month && now.day < dateOfBirth!.day)) {
      age--;
    }
    return age;
  }
}
```

```dart
// lib/data/models/consultation_model.dart

import 'package:json_annotation/json_annotation.dart';

part 'consultation_model.g.dart';

@JsonSerializable()
class ConsultationModel {
  final int id;  // Integer ID
  @JsonKey(name: 'patient_id')
  final int patientId;
  @JsonKey(name: 'doctor_id')
  final int doctorId;
  @JsonKey(name: 'consultation_date')
  final DateTime consultationDate;
  @JsonKey(name: 'original_image_url')
  final String? originalImageUrl;
  @JsonKey(name: 'extracted_data')
  final ExtractedConsultationData? extractedData;
  @JsonKey(name: 'ocr_confidence')
  final double? ocrConfidence;
  @JsonKey(name: 'is_shared')
  final bool isShared;
  @JsonKey(name: 'created_at')
  final DateTime createdAt;

  ConsultationModel({
    required this.id,
    required this.patientId,
    required this.doctorId,
    required this.consultationDate,
    this.originalImageUrl,
    this.extractedData,
    this.ocrConfidence,
    this.isShared = true,
    required this.createdAt,
  });

  factory ConsultationModel.fromJson(Map<String, dynamic> json) =>
      _$ConsultationModelFromJson(json);

  Map<String, dynamic> toJson() => _$ConsultationModelToJson(this);
}

@JsonSerializable()
class ExtractedConsultationData {
  @JsonKey(name: 'chief_complaint')
  final String? chiefComplaint;
  final List<SymptomDetail>? symptoms;
  @JsonKey(name: 'vital_signs')
  final VitalSigns? vitalSigns;
  final DiagnosisDetail? diagnosis;
  @JsonKey(name: 'clinical_notes')
  final String? clinicalNotes;
  @JsonKey(name: 'follow_up')
  final Map<String, dynamic>? followUp;

  ExtractedConsultationData({
    this.chiefComplaint,
    this.symptoms,
    this.vitalSigns,
    this.diagnosis,
    this.clinicalNotes,
    this.followUp,
  });

  factory ExtractedConsultationData.fromJson(Map<String, dynamic> json) =>
      _$ExtractedConsultationDataFromJson(json);

  Map<String, dynamic> toJson() => _$ExtractedConsultationDataToJson(this);
}

@JsonSerializable()
class SymptomDetail {
  final String name;
  final String? duration;
  final String? severity;

  SymptomDetail({required this.name, this.duration, this.severity});

  factory SymptomDetail.fromJson(Map<String, dynamic> json) =>
      _$SymptomDetailFromJson(json);

  Map<String, dynamic> toJson() => _$SymptomDetailToJson(this);
}

@JsonSerializable()
class VitalSigns {
  final Map<String, dynamic>? temperature;
  @JsonKey(name: 'blood_pressure')
  final Map<String, dynamic>? bloodPressure;
  final Map<String, dynamic>? pulse;
  final Map<String, dynamic>? spo2;
  final Map<String, dynamic>? weight;

  VitalSigns({
    this.temperature,
    this.bloodPressure,
    this.pulse,
    this.spo2,
    this.weight,
  });

  factory VitalSigns.fromJson(Map<String, dynamic> json) =>
      _$VitalSignsFromJson(json);

  Map<String, dynamic> toJson() => _$VitalSignsToJson(this);
}

@JsonSerializable()
class DiagnosisDetail {
  final String? primary;
  final List<String>? secondary;
  @JsonKey(name: 'icd_codes')
  final List<String>? icdCodes;

  DiagnosisDetail({this.primary, this.secondary, this.icdCodes});

  factory DiagnosisDetail.fromJson(Map<String, dynamic> json) =>
      _$DiagnosisDetailFromJson(json);

  Map<String, dynamic> toJson() => _$DiagnosisDetailToJson(this);
}
```

---

## 10. Docker Compose Setup

```yaml
# docker-compose.yml

version: '3.8'

services:
  api:
    build:
      context: ./backend
      dockerfile: Dockerfile
    ports:
      - "8000:8000"
    environment:
      - POSTGRES_HOST=postgres
      - POSTGRES_PORT=5432
      - POSTGRES_USER=medconnect
      - POSTGRES_PASSWORD=${POSTGRES_PASSWORD}
      - POSTGRES_DB=medconnect
      - MONGODB_URL=mongodb://mongo:27017
      - MONGODB_DB_NAME=medconnect
      - REDIS_URL=redis://redis:6379
      - GOOGLE_API_KEY=${GOOGLE_API_KEY}
    volumes:
      - ./backend:/app
    depends_on:
      - postgres
      - mongo
      - redis
    networks:
      - medconnect-network

  postgres:
    image: postgis/postgis:15-3.3
    environment:
      - POSTGRES_USER=medconnect
      - POSTGRES_PASSWORD=${POSTGRES_PASSWORD}
      - POSTGRES_DB=medconnect
    volumes:
      - postgres_data:/var/lib/postgresql/data
      - ./backend/init.sql:/docker-entrypoint-initdb.d/init.sql
    ports:
      - "5432:5432"
    networks:
      - medconnect-network

  mongo:
    image: mongo:6.0
    volumes:
      - mongo_data:/data/db
    ports:
      - "27017:27017"
    networks:
      - medconnect-network

  redis:
    image: redis:7-alpine
    volumes:
      - redis_data:/data
    ports:
      - "6379:6379"
    networks:
      - medconnect-network

volumes:
  postgres_data:
  mongo_data:
  redis_data:

networks:
  medconnect-network:
    driver: bridge
```

---

## 11. Requirements

### Backend (requirements.txt)

```
# FastAPI & Server
fastapi==0.109.0
uvicorn[standard]==0.27.0
python-multipart==0.0.6
websockets==12.0

# Database
sqlalchemy[asyncio]==2.0.25
asyncpg==0.29.0
alembic==1.13.1
motor==3.3.2
redis==5.0.1
geoalchemy2==0.14.3

# Authentication
python-jose[cryptography]==3.3.0
passlib[bcrypt]==1.7.4
pydantic[email]==2.5.3
pydantic-settings==2.1.0

# Google Gemini
google-generativeai==0.3.2
google-cloud-storage==2.14.0

# AWS (if using S3)
boto3==1.34.25

# Image Processing
Pillow==10.2.0
opencv-python-headless==4.9.0.80

# Utils
httpx==0.26.0
python-dotenv==1.0.0
```

### Flutter (pubspec.yaml)

```yaml
dependencies:
  flutter:
    sdk: flutter
  
  # State Management
  flutter_bloc: ^8.1.3
  equatable: ^2.0.5
  
  # Network
  dio: ^5.4.0
  
  # Storage
  flutter_secure_storage: ^9.0.0
  shared_preferences: ^2.2.2
  
  # Camera & Image
  camera: ^0.10.5+7
  image_picker: ^1.0.7
  image: ^4.1.4
  
  # Location
  geolocator: ^10.1.0
  google_maps_flutter: ^2.5.3
  
  # Serialization
  json_annotation: ^4.8.1
  
  # UI
  flutter_svg: ^2.0.9
  cached_network_image: ^3.3.1
  shimmer: ^3.0.0
  
  # Utils
  intl: ^0.18.1
  url_launcher: ^6.2.4
  path_provider: ^2.1.2
  
  # WebSocket
  web_socket_channel: ^2.4.0

dev_dependencies:
  flutter_test:
    sdk: flutter
  build_runner: ^2.4.8
  json_serializable: ^6.7.1
```

---

## 12. Summary: Integer ID Benefits

| Benefit | Impact |
|---------|--------|
| **Smaller Index Size** | ~50% reduction in index storage |
| **Faster JOINs** | Integer comparison is CPU-native |
| **Better Cache Utilization** | More rows fit in memory |
| **Simpler Debugging** | `patient_id=1001` vs `patient_id=550e8400-e29b-41d4-a716-446655440000` |
| **Sequential Locality** | B-tree indexes more efficient |

### Trade-offs Addressed

| Concern | Solution |
|---------|----------|
| **Predictable IDs** | Use proper authentication; don't expose IDs in URLs without auth |
| **Distributed Systems** | MongoDB ObjectIds handle distributed writes; PostgreSQL sequences handle single-master |
| **Data Migration** | BIGINT supports up to 9.2 quintillion records |

---

*Document Version: 2.1*  
*Stack: Flutter + FastAPI + Gemini + PostgreSQL (BIGSERIAL) + MongoDB*  
*Last Updated: December 2024*
