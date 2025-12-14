-- =============================================
-- MEDCONNECT POSTGRESQL SCHEMA v2.1
-- Using BIGSERIAL for better indexing performance
-- =============================================

-- Enable extensions
CREATE EXTENSION IF NOT EXISTS "postgis";
CREATE EXTENSION IF NOT EXISTS "pg_trgm";  -- For fuzzy text search

-- =============================================
-- ENUM TYPES
-- =============================================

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
    full_name VARCHAR(100),
    is_active BOOLEAN DEFAULT TRUE,
    is_verified BOOLEAN DEFAULT FALSE,
    last_login TIMESTAMP,
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

CREATE TABLE refresh_tokens (
    id BIGSERIAL PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    token VARCHAR(500) NOT NULL UNIQUE,
    expires_at TIMESTAMP NOT NULL,
    created_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- DOCTORS
-- =============================================

CREATE TABLE doctors (
    id BIGSERIAL PRIMARY KEY,
    user_id BIGINT NOT NULL UNIQUE REFERENCES users(id) ON DELETE CASCADE,
    specialization VARCHAR(100),
    license_number VARCHAR(50) UNIQUE NOT NULL,
    qualification VARCHAR(200),
    experience_years INT,
    clinic_name VARCHAR(100),
    clinic_address TEXT,
    clinic_location GEOGRAPHY(POINT),
    consultation_fee DECIMAL(10, 2),
    average_rating DECIMAL(2, 1) DEFAULT 0.0,
    total_consultations INT DEFAULT 0,
    is_available BOOLEAN DEFAULT TRUE,
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- PATIENTS
-- =============================================

CREATE TABLE patients (
    id BIGSERIAL PRIMARY KEY,
    phone VARCHAR(15) UNIQUE NOT NULL,
    full_name VARCHAR(100) NOT NULL,
    date_of_birth DATE,
    gender gender_type,
    email VARCHAR(255),
    address TEXT,
    emergency_contact VARCHAR(15),
    registered_by_doctor_id BIGINT REFERENCES doctors(id),
    profile_image_url VARCHAR(500),
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

-- Patient medical info (structured, rarely changes)
CREATE TABLE patient_medical_info (
    patient_id BIGINT PRIMARY KEY REFERENCES patients(id) ON DELETE CASCADE,
    blood_group VARCHAR(5),
    allergies TEXT[],
    chronic_conditions TEXT[],
    current_medications TEXT[],
    notes TEXT,
    updated_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- PHARMACIES
-- =============================================

CREATE TABLE pharmacies (
    id BIGSERIAL PRIMARY KEY,
    user_id BIGINT NOT NULL UNIQUE REFERENCES users(id) ON DELETE CASCADE,
    pharmacy_name VARCHAR(100) NOT NULL,
    license_number VARCHAR(50) UNIQUE NOT NULL,
    phone VARCHAR(15) NOT NULL,
    email VARCHAR(255),
    address TEXT NOT NULL,
    location GEOGRAPHY(POINT),
    operating_hours JSONB,  -- {"monday": {"open": "09:00", "close": "21:00"}, ...}
    delivery_available BOOLEAN DEFAULT TRUE,
    average_rating DECIMAL(2, 1) DEFAULT 0.0,
    is_verified BOOLEAN DEFAULT FALSE,
    is_active BOOLEAN DEFAULT TRUE,
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- LABS
-- =============================================

CREATE TABLE labs (
    id BIGSERIAL PRIMARY KEY,
    user_id BIGINT NOT NULL UNIQUE REFERENCES users(id) ON DELETE CASCADE,
    lab_name VARCHAR(100) NOT NULL,
    license_number VARCHAR(50) UNIQUE NOT NULL,
    phone VARCHAR(15) NOT NULL,
    email VARCHAR(255),
    address TEXT NOT NULL,
    location GEOGRAPHY(POINT),
    operating_hours JSONB,
    test_types TEXT[],  -- e.g., ["Blood Test", "X-Ray", "MRI"]
    average_rating DECIMAL(2, 1) DEFAULT 0.0,
    is_verified BOOLEAN DEFAULT FALSE,
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- DELIVERY AGENTS
-- =============================================

CREATE TABLE delivery_agents (
    id BIGSERIAL PRIMARY KEY,
    user_id BIGINT NOT NULL UNIQUE REFERENCES users(id) ON DELETE CASCADE,
    vehicle_type VARCHAR(50),  -- "bike", "car", "bicycle"
    vehicle_number VARCHAR(20),
    license_number VARCHAR(50),
    current_location GEOGRAPHY(POINT),
    is_available BOOLEAN DEFAULT TRUE,
    total_deliveries INT DEFAULT 0,
    average_rating DECIMAL(2, 1) DEFAULT 0.0,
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
    image_url VARCHAR(500),  -- Cloud storage URL
    mongo_document_id VARCHAR(100),  -- Reference to MongoDB document
    summary_tags TEXT[],  -- For quick SQL search: ["Bronchitis", "Fever"]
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
    status prescription_status DEFAULT 'draft',
    shared_with_pharmacy_id BIGINT REFERENCES pharmacies(id),
    image_url VARCHAR(500),
    mongo_document_id VARCHAR(100),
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
    test_date DATE,
    image_url VARCHAR(500),
    mongo_document_id VARCHAR(100),
    uploaded_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- DELIVERIES
-- =============================================

CREATE TABLE deliveries (
    id BIGSERIAL PRIMARY KEY,
    prescription_id BIGINT NOT NULL REFERENCES prescriptions(id),
    patient_id BIGINT NOT NULL REFERENCES patients(id),
    pharmacy_id BIGINT NOT NULL REFERENCES pharmacies(id),
    agent_id BIGINT REFERENCES delivery_agents(id),
    status delivery_status DEFAULT 'pending',
    
    -- Addresses
    pickup_address TEXT NOT NULL,
    pickup_location GEOGRAPHY(POINT),
    delivery_address TEXT NOT NULL,
    delivery_location GEOGRAPHY(POINT),
    
    -- Pricing
    medicine_cost DECIMAL(10, 2),
    delivery_fee DECIMAL(10, 2),
    total_amount DECIMAL(10, 2),
    payment_status payment_status DEFAULT 'pending',
    
    -- Timestamps
    assigned_at TIMESTAMP,
    picked_up_at TIMESTAMP,
    delivered_at TIMESTAMP,
    cancelled_at TIMESTAMP,
    
    -- Tracking
    estimated_delivery_time TIMESTAMP,
    tracking_notes TEXT,
    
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
    added_at TIMESTAMP DEFAULT NOW(),
    UNIQUE(doctor_id, pharmacy_id)
);

CREATE TABLE doctor_lab_favorites (
    id BIGSERIAL PRIMARY KEY,
    doctor_id BIGINT NOT NULL REFERENCES doctors(id) ON DELETE CASCADE,
    lab_id BIGINT NOT NULL REFERENCES labs(id) ON DELETE CASCADE,
    added_at TIMESTAMP DEFAULT NOW(),
    UNIQUE(doctor_id, lab_id)
);

-- Doctor-to-Doctor sharing permissions
CREATE TABLE doctor_sharing_permissions (
    id BIGSERIAL PRIMARY KEY,
    patient_id BIGINT NOT NULL REFERENCES patients(id),
    owner_doctor_id BIGINT NOT NULL REFERENCES doctors(id),
    shared_with_doctor_id BIGINT NOT NULL REFERENCES doctors(id),
    can_view BOOLEAN DEFAULT TRUE,
    can_edit BOOLEAN DEFAULT FALSE,
    granted_at TIMESTAMP DEFAULT NOW(),
    revoked_at TIMESTAMP,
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
    consultation_id BIGINT REFERENCES consultations(id),
    tests_requested TEXT[],
    notes TEXT,
    created_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- NOTIFICATIONS
-- =============================================

CREATE TABLE notifications (
    id BIGSERIAL PRIMARY KEY,
    user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    title VARCHAR(200) NOT NULL,
    message TEXT NOT NULL,
    notification_type VARCHAR(50),  -- "prescription_shared", "delivery_assigned", etc.
    related_entity_type VARCHAR(50),  -- "prescription", "delivery", etc.
    related_entity_id BIGINT,
    is_read BOOLEAN DEFAULT FALSE,
    created_at TIMESTAMP DEFAULT NOW()
);

-- =============================================
-- AUDIT LOG (For compliance)
-- =============================================

CREATE TABLE audit_logs (
    id BIGSERIAL PRIMARY KEY,
    user_id BIGINT REFERENCES users(id),
    action VARCHAR(100) NOT NULL,  -- "view_patient_record", "share_prescription", etc.
    table_name VARCHAR(50),
    record_id BIGINT,
    old_values JSONB,
    new_values JSONB,
    ip_address VARCHAR(45),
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
CREATE INDEX idx_patients_name ON patients USING gin(full_name gin_trgm_ops);
CREATE INDEX idx_patients_registered_by ON patients(registered_by_doctor_id);

-- Consultations
CREATE INDEX idx_consultations_patient ON consultations(patient_id);
CREATE INDEX idx_consultations_doctor ON consultations(doctor_id);
CREATE INDEX idx_consultations_date ON consultations(consultation_date DESC);
CREATE INDEX idx_consultations_patient_date ON consultations(patient_id, consultation_date DESC);
CREATE INDEX idx_consultations_tags ON consultations USING gin(summary_tags);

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

CREATE TRIGGER update_labs_updated_at 
    BEFORE UPDATE ON labs
    FOR EACH ROW EXECUTE FUNCTION update_updated_at();

CREATE TRIGGER update_deliveries_updated_at 
    BEFORE UPDATE ON deliveries
    FOR EACH ROW EXECUTE FUNCTION update_updated_at();

CREATE TRIGGER update_delivery_agents_updated_at 
    BEFORE UPDATE ON delivery_agents
    FOR EACH ROW EXECUTE FUNCTION update_updated_at();

-- =============================================
-- VIEWS (Common queries optimized)
-- =============================================

-- Patient timeline view
CREATE VIEW patient_timeline AS
SELECT 
    p.id AS patient_id,
    'consultation' AS record_type,
    c.id AS record_id,
    c.consultation_date AS record_date,
    d.user_id AS provider_user_id,
    u.full_name AS provider_name,
    'Dr. ' || u.full_name AS provider_display_name,
    c.mongo_document_id
FROM patients p
JOIN consultations c ON p.id = c.patient_id
JOIN doctors d ON c.doctor_id = d.id
JOIN users u ON d.user_id = u.id

UNION ALL

SELECT 
    p.id AS patient_id,
    'lab_result' AS record_type,
    lr.id AS record_id,
    lr.test_date AS record_date,
    COALESCE(l.user_id, d.user_id) AS provider_user_id,
    COALESCE(u_lab.full_name, u_doc.full_name) AS provider_name,
    COALESCE(u_lab.full_name, 'Dr. ' || u_doc.full_name) AS provider_display_name,
    lr.mongo_document_id
FROM patients p
JOIN lab_results lr ON p.id = lr.patient_id
LEFT JOIN labs l ON lr.lab_id = l.id
LEFT JOIN users u_lab ON l.user_id = u_lab.id
LEFT JOIN doctors d ON lr.referred_by_doctor_id = d.id
LEFT JOIN users u_doc ON d.user_id = u_doc.id

ORDER BY record_date DESC;

-- Active deliveries view
CREATE VIEW active_deliveries AS
SELECT 
    d.id AS delivery_id,
    d.status,
    p.full_name AS patient_name,
    p.phone AS patient_phone,
    ph.pharmacy_name,
    ph.phone AS pharmacy_phone,
    da.user_id AS agent_user_id,
    u.full_name AS agent_name,
    u.phone AS agent_phone,
    d.delivery_address,
    d.total_amount,
    d.payment_status
FROM deliveries d
JOIN patients p ON d.patient_id = p.id
JOIN pharmacies ph ON d.pharmacy_id = ph.id
LEFT JOIN delivery_agents da ON d.agent_id = da.id
LEFT JOIN users u ON da.user_id = u.id
WHERE d.status NOT IN ('delivered', 'cancelled');
