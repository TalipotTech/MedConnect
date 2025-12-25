# MedConnect: AI-Powered Medical Practice Manager

## Technical Reference Documentation

**Version:** 1.0  
**Status:** MVP Phase

---

## Executive Summary

Help with developing an app for private practicing doctors. Normally doctors write on paper while consulting. The app should allow taking a photo of the paper and reading the handwritten contents. The app should capture patient details like patient name, phone number, date, etc., for the first time and save the data digitally. Next time the patient visits, the doctor can input the phone number and read all the diagnosis/prescription written on the paper.

### Key Features

- **Lab Results Integration:** Take photos of lab results from outside labs, read contents, and save (handles different formats from different labs)
- **Centralized Data Storage:** All data saved in a centralized location
- **Doctor-to-Doctor Sharing:** Another doctor can read previous consultations if data sharing is enabled
- **Prescription Sharing:** Doctor can share prescription as image; content is read and saved
- **Pharmacy Integration:** Nearby pharmacy shops can view the image or read shared content
- **Registration System:** Pharmacies and labs can register in the app
- **Delivery Integration:** Delivery agents (like food delivery) can collect medicine from pharmacies and deliver to patients with a charge

---

## I. PostgreSQL Schema (The "Skeleton")

*Purpose: Data integrity, Authentication, and Access Control.*

We use a **Single-Table Inheritance** strategy for users to make login easy, then separate tables for role-specific data.

### 1. Core Users & Profiles

```sql
-- The Master User Table (Authentication)
CREATE TABLE users (
    user_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    phone_number VARCHAR(15) UNIQUE NOT NULL,  -- Primary Identifier
    email VARCHAR(255),
    password_hash VARCHAR(255) NOT NULL,
    role VARCHAR(20) NOT NULL CHECK (role IN ('DOCTOR', 'PATIENT', 'PHARMACY', 'LAB')),
    created_at TIMESTAMP DEFAULT NOW(),
    is_active BOOLEAN DEFAULT TRUE
);

-- Doctor Profile
CREATE TABLE doctors (
    doctor_id UUID REFERENCES users(user_id) PRIMARY KEY,
    full_name VARCHAR(100) NOT NULL,
    specialization VARCHAR(100),  -- e.g., "Cardiologist"
    license_number VARCHAR(50) UNIQUE NOT NULL,
    clinic_name VARCHAR(100),
    clinic_address TEXT
);

-- Patient Profile
CREATE TABLE patients (
    patient_id UUID REFERENCES users(user_id) PRIMARY KEY,
    full_name VARCHAR(100),
    dob DATE,
    gender VARCHAR(10),
    blood_group VARCHAR(5),
    emergency_contact VARCHAR(15)
);

-- Pharmacy/Lab Profile (Service Providers)
CREATE TABLE providers (
    provider_id UUID REFERENCES users(user_id) PRIMARY KEY,
    business_name VARCHAR(100),
    type VARCHAR(20) CHECK (type IN ('PHARMACY', 'LAB')),
    location_lat DECIMAL(9,6),
    location_lng DECIMAL(9,6),
    service_radius_km INT DEFAULT 5
);
```

### 2. The "Event" Ledger (The Bridge)

This is the most important table. It links a Doctor, a Patient, and the MongoDB document.

```sql
CREATE TABLE medical_events (
    event_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    doctor_id UUID REFERENCES doctors(doctor_id),
    patient_id UUID REFERENCES patients(patient_id),
    -- The link to MongoDB
    mongo_record_id VARCHAR(50) NOT NULL,
    event_type VARCHAR(20) CHECK (event_type IN ('PRESCRIPTION', 'LAB_REPORT')),
    event_date TIMESTAMP DEFAULT NOW(),
    -- Search Optimization (Tags extracted from Gemini)
    summary_tags TEXT[],  -- e.g., ['Fever', 'Dengue', 'Paracetamol']
    created_at TIMESTAMP DEFAULT NOW()
);
```

### 3. Data Sharing (The "Handshake")

This table manages the privacy logic: "Doctor A can see Patient X's records from Doctor B."

```sql
CREATE TABLE data_access_grants (
    grant_id SERIAL PRIMARY KEY,
    patient_id UUID REFERENCES patients(patient_id),  -- Owner of data
    requester_id UUID REFERENCES users(user_id),      -- Doctor/Pharmacy asking for access
    resource_type VARCHAR(20) DEFAULT 'ALL_HISTORY',  -- or specific 'event_id'
    status VARCHAR(20) DEFAULT 'PENDING',             -- PENDING, APPROVED, REJECTED
    expires_at TIMESTAMP,  -- Access usually expires after 24 hours
    created_at TIMESTAMP DEFAULT NOW()
);
```

---

## II. MongoDB Schema (The "Flesh")

*Purpose: Storing the Gemini JSON output without forcing it into rigid rows and columns.*

You will have one main collection: `medical_records`.

### Document Structure for a Prescription

Notice how this mirrors the Gemini JSON output we designed earlier.

```json
{
    "_id": "ObjectId('65a1b2c3d4e5f6...')",
    "metadata": {
        "source": "camera_scan",
        "upload_timestamp": "2025-10-25T10:00:00Z",
        "confidence_score": 0.92
    },
    "original_images": [
        "s3://bucket/prescriptions/user_123/scan_001.jpg"
    ],
    "extracted_data": {
        "document_type": "Prescription",
        "diagnosis": ["Acute Bronchitis", "Fever"],
        "vitals": {
            "bp": "120/80",
            "temp": "101 F"
        },
        "medicines": [
            {
                "name": "Amoxicillin",
                "dosage": "500mg",
                "freq": "1-1-1",
                "duration": "5 days"
            },
            {
                "name": "Dolo",
                "dosage": "650mg",
                "freq": "SOS",
                "duration": "3 days"
            }
        ]
    }
}
```

### Document Structure for a Lab Report

Different schema, same collection. This flexibility is why we chose MongoDB.

```json
{
    "_id": "ObjectId('65a1b2c3d4e5f7...')",
    "extracted_data": {
        "document_type": "Lab Report",
        "lab_name": "City Path Labs",
        "test_date": "2025-10-24",
        "results": [
            {
                "test": "Hemoglobin",
                "value": "13.5",
                "unit": "g/dL",
                "flag": "Normal"
            },
            {
                "test": "Random Blood Sugar",
                "value": "160",
                "unit": "mg/dL",
                "flag": "High"
            }
        ]
    }
}
```

---

## III. The Data Flow Logic

Here is how the backend (Python) orchestrates this when a Doctor snaps a photo:

1. **Receive Image:** Python receives image from Flutter
2. **Process:** Send to **Gemini Pro** → Get JSON
3. **Save to MongoDB:**
   - Create a new document in MongoDB with the JSON
   - Get the returned `_id` (e.g., `507f1f77bcf86cd799439011`)
4. **Save to PostgreSQL:**
   - Insert a row into `medical_events`
   - `doctor_id` = Current User
   - `patient_id` = Looked up via Phone Number
   - `mongo_record_id` = `507f1f77bcf86cd799439011`
   - `summary_tags` = Extract keywords from JSON (e.g., `['Bronchitis']`) for fast SQL searching

---

## IV. Handling the "New Patient" Scenario

The first time a patient visits, they won't be in your SQL database.

**Logic:**

1. Doctor enters Patient Phone Number
2. App checks `users` table
3. **If exists:** Fetch Name/Age
4. **If not exists:**
   - Ask Gemini to extract Patient Name/Age/Gender from the paper image
   - **Auto-create** a "Shadow Account" in `patients` table using the phone number
   - Send an SMS to the patient: *"Dr. Smith created a digital record for you. Download [App Name] to view it."*

---

## V. Technology Stack

| Layer | Technology | Rationale |
|-------|------------|-----------|
| **Mobile App** | Flutter (Dart) | Single codebase for iOS/Android; excellent camera control libraries |
| **Backend API** | Python (FastAPI) | Native AI support, high performance (async), auto-documentation (Swagger) |
| **AI Model** | Gemini 1.5 Pro (Vertex AI) | Multimodal reasoning (Image-to-JSON); HIPAA compliant (via BAA) |
| **Relational DB** | PostgreSQL | User management, auth, complex relationship queries |
| **Document DB** | MongoDB | Storing variable schema medical records (Lab reports/Prescriptions) |
| **Storage** | AWS S3 / Google Cloud Storage | Encrypted storage for original raw images |

---

## VI. Backend Implementation (Python/FastAPI)

### Prerequisites

```bash
pip install fastapi uvicorn python-multipart sqlalchemy asyncpg motor google-cloud-aiplatform pydantic-settings
```

### The main.py Code

```python
import os
import json
import asyncio
from datetime import datetime
from typing import List, Optional
from uuid import uuid4

from fastapi import FastAPI, UploadFile, File, Form, HTTPException, Depends
from pydantic import BaseModel, Field
from sqlalchemy.ext.asyncio import create_async_engine, AsyncSession
from sqlalchemy.orm import sessionmaker, declarative_base
from sqlalchemy import Column, String, Boolean, DateTime, ARRAY
from sqlalchemy.dialects.postgresql import UUID
from motor.motor_asyncio import AsyncIOMotorClient
import vertexai
from vertexai.generative_models import GenerativeModel, Part

# --- CONFIGURATION ---
POSTGRES_URL = "postgresql+asyncpg://user:password@localhost/medical_db"
MONGO_URL = "mongodb://localhost:27017"
GCP_PROJECT_ID = "your-gcp-project-id"
GCP_LOCATION = "us-central1"

# --- 1. DATABASE SETUP (Async) ---

# PostgreSQL (Relational)
Base = declarative_base()
pg_engine = create_async_engine(POSTGRES_URL, echo=True)
AsyncSessionLocal = sessionmaker(pg_engine, class_=AsyncSession, expire_on_commit=False)

# MongoDB (Document)
mongo_client = AsyncIOMotorClient(MONGO_URL)
mongo_db = mongo_client.medical_records_db
mongo_collection = mongo_db.get_collection("clinical_notes")

# Vertex AI (Gemini)
vertexai.init(project=GCP_PROJECT_ID, location=GCP_LOCATION)
gemini_model = GenerativeModel("gemini-1.5-pro-001")


# --- 2. SQL MODELS (Postgres) ---
class MedicalEvent(Base):
    __tablename__ = "medical_events"
    
    event_id = Column(UUID(as_uuid=True), primary_key=True, default=uuid4)
    doctor_id = Column(UUID(as_uuid=True), nullable=False)
    patient_id = Column(UUID(as_uuid=True), nullable=True)
    patient_phone = Column(String, index=True)
    mongo_record_id = Column(String, nullable=False)
    event_type = Column(String)
    summary_tags = Column(ARRAY(String))
    created_at = Column(DateTime, default=datetime.utcnow)


# --- 3. PYDANTIC MODELS (Validation) ---
class ScanResponse(BaseModel):
    status: str
    event_id: str
    patient_name: Optional[str]
    extracted_data: dict


# --- 4. HELPER FUNCTIONS ---
async def get_pg_session():
    async with AsyncSessionLocal() as session:
        yield session


def clean_json_string(json_str: str) -> str:
    """Removes potential markdown formatting from Gemini output"""
    return json_str.replace("```json", "").replace("```", "").strip()


# --- 5. THE API ENDPOINT ---
app = FastAPI()


@app.on_event("startup")
async def startup():
    async with pg_engine.begin() as conn:
        await conn.run_sync(Base.metadata.create_all)


@app.post("/scan-and-save", response_model=ScanResponse)
async def scan_document(
    file: UploadFile = File(...),
    doctor_id: str = Form(...),
    patient_phone: str = Form(None),
    db: AsyncSession = Depends(get_pg_session)
):
    # A. READ IMAGE
    content = await file.read()
    image_part = Part.from_data(data=content, mime_type=file.content_type)
    
    # B. CALL GEMINI (THE BRAIN)
    prompt = """
    Analyze this medical image. Extract data into this strict JSON schema:
    {
        "document_type": "Prescription" or "Lab Report",
        "patient_info": {"name": "str", "age": "str", "gender": "str"},
        "diagnosis": ["str"],
        "medicines": [{"drug_name": "str", "dosage": "str", "frequency": "str", "duration": "str"}],
        "lab_results": [{"test": "str", "value": "str", "unit": "str"}]
    }
    If text is illegible, use null.
    """
    
    try:
        response = gemini_model.generate_content(
            [image_part, prompt],
            generation_config={"response_mime_type": "application/json"}
        )
        extracted_json = json.loads(clean_json_string(response.text))
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"AI Processing Failed: {str(e)}")
    
    # C. SAVE TO MONGODB (THE FLESH)
    mongo_doc = {
        "metadata": {
            "doctor_id": doctor_id,
            "upload_time": datetime.utcnow(),
            "original_filename": file.filename
        },
        "extracted_data": extracted_json
    }
    result = await mongo_collection.insert_one(mongo_doc)
    mongo_id = str(result.inserted_id)
    
    # D. SAVE TO POSTGRES (THE SKELETON)
    tags = extracted_json.get("diagnosis", [])
    for med in extracted_json.get("medicines", []):
        if med.get("drug_name"):
            tags.append(med["drug_name"])
    
    patient_name = extracted_json.get("patient_info", {}).get("name")
    
    new_event = MedicalEvent(
        doctor_id=doctor_id,
        patient_phone=patient_phone,
        mongo_record_id=mongo_id,
        event_type=extracted_json.get("document_type", "UNKNOWN"),
        summary_tags=tags
    )
    db.add(new_event)
    await db.commit()
    await db.refresh(new_event)
    
    # E. RETURN TO FLUTTER
    return {
        "status": "success",
        "event_id": str(new_event.event_id),
        "patient_name": patient_name,
        "extracted_data": extracted_json
    }


if __name__ == "__main__":
    import uvicorn
    uvicorn.run(app, host="0.0.0.0", port=8000)
```

### How to Run

1. **Start Databases:** Ensure your PostgreSQL and MongoDB services are running locally
2. **Start the API:**
   ```bash
   python main.py
   ```
3. **Connect Flutter:**
   - Update the URL to: `http://10.0.2.2:8000/scan-and-save`
   - Include the `doctor_id` field in the MultipartRequest

---

## VII. Frontend Implementation (Flutter)

### 1. Dependencies (pubspec.yaml)

```yaml
dependencies:
  flutter:
    sdk: flutter
  image_picker: ^1.0.7    # For accessing the camera easily
  http: ^1.2.0            # For sending the image to Python
  image: ^4.1.7           # (Optional) For resizing/compressing
```

### 2. The Flutter Screen Code (scan_screen.dart)

```dart
import 'dart:io';
import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:http/http.dart' as http;
import 'dart:convert';

class PrescriptionScannerScreen extends StatefulWidget {
  @override
  _PrescriptionScannerScreenState createState() => _PrescriptionScannerScreenState();
}

class _PrescriptionScannerScreenState extends State<PrescriptionScannerScreen> {
  File? _image;
  final ImagePicker _picker = ImagePicker();
  bool _isLoading = false;
  Map<String, dynamic>? _extractedData;

  // 1. Capture Image Function
  Future<void> _captureImage() async {
    final XFile? photo = await _picker.pickImage(
      source: ImageSource.camera,
      imageQuality: 85,
    );
    
    if (photo != null) {
      setState(() {
        _image = File(photo.path);
        _extractedData = null;
      });
    }
  }

  // 2. Upload to Python Backend
  Future<void> _uploadAndAnalyze() async {
    if (_image == null) return;
    
    setState(() {
      _isLoading = true;
    });
    
    // Note: If using Android Emulator, use '10.0.2.2' instead of 'localhost'
    final uri = Uri.parse('http://10.0.2.2:8000/analyze-prescription');
    
    try {
      var request = http.MultipartRequest('POST', uri);
      request.files.add(await http.MultipartFile.fromPath(
        'file',
        _image!.path,
      ));
      
      var streamedResponse = await request.send();
      var response = await http.Response.fromStream(streamedResponse);
      
      if (response.statusCode == 200) {
        final data = jsonDecode(response.body);
        setState(() {
          _extractedData = data;
        });
      } else {
        _showError("Server Error: ${response.statusCode}");
      }
    } catch (e) {
      _showError("Connection Failed: $e");
    } finally {
      setState(() {
        _isLoading = false;
      });
    }
  }

  void _showError(String message) {
    ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(message)));
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: Text("Smart Rx Scanner")),
      body: SingleChildScrollView(
        child: Padding(
          padding: const EdgeInsets.all(16.0),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              // Image Preview Area
              Container(
                height: 300,
                decoration: BoxDecoration(
                  color: Colors.grey[200],
                  border: Border.all(color: Colors.grey),
                  borderRadius: BorderRadius.circular(12),
                ),
                child: _image == null
                    ? Center(child: Text("No image captured", style: TextStyle(color: Colors.grey)))
                    : Image.file(_image!, fit: BoxFit.cover),
              ),
              SizedBox(height: 20),
              
              // Action Buttons
              Row(
                children: [
                  Expanded(
                    child: ElevatedButton.icon(
                      icon: Icon(Icons.camera_alt),
                      label: Text("Take Photo"),
                      onPressed: _captureImage,
                      style: ElevatedButton.styleFrom(padding: EdgeInsets.symmetric(vertical: 16)),
                    ),
                  ),
                  SizedBox(width: 10),
                  Expanded(
                    child: ElevatedButton.icon(
                      icon: _isLoading
                          ? SizedBox(width: 20, height: 20, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                          : Icon(Icons.analytics),
                      label: Text(_isLoading ? "Processing..." : "Analyze"),
                      onPressed: (_image != null && !_isLoading) ? _uploadAndAnalyze : null,
                      style: ElevatedButton.styleFrom(
                        backgroundColor: Colors.indigo,
                        foregroundColor: Colors.white,
                        padding: EdgeInsets.symmetric(vertical: 16)
                      ),
                    ),
                  ),
                ],
              ),
              SizedBox(height: 30),
              
              // Results Display
              if (_extractedData != null) ...[
                Text("Extracted Data:", style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold)),
                Divider(),
                _buildResultRow("Patient", _extractedData!['patient_info']['name']),
                _buildResultRow("Date", _extractedData!['patient_info']['date_of_visit']),
                SizedBox(height: 10),
                Text("Medicines Found:", style: TextStyle(fontWeight: FontWeight.bold)),
                ...(_extractedData!['medicines'] as List).map((med) => Card(
                  child: ListTile(
                    leading: Icon(Icons.medication, color: Colors.blue),
                    title: Text(med['drug_name'] ?? "Unknown"),
                    subtitle: Text("${med['dosage']} - ${med['frequency']}"),
                  ),
                )).toList()
              ]
            ],
          ),
        ),
      ),
    );
  }

  Widget _buildResultRow(String label, String? value) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 4.0),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          Text(label, style: TextStyle(color: Colors.grey[600])),
          Text(value ?? "N/A", style: TextStyle(fontWeight: FontWeight.bold)),
        ],
      ),
    );
  }
}
```

### 3. Pro-Tip for Medical Apps

For a production app, replace `image_picker` with a **Document Scanner** package like `camerawesome` or `flutter_document_scanner`. These provide:

- **Edge Detection:** Automatically finds the corners of the paper
- **Perspective Correction:** Flattens the image if taken at an angle
- **Filter:** Converts to "Black & White Document" mode (removes shadows), which **significantly improves Gemini's accuracy**

---

## VIII. The AI System Prompt

This prompt uses "Chain of Thought" by asking the model to act as an expert before outputting JSON.

```plaintext
You are an expert AI Medical Scribe and OCR specialist. Your task is to analyze the provided image of a doctor's handwritten prescription or a medical lab report and extract the data into a strict JSON format.

RULES:
1. ACCURACY IS PARAMOUNT. If a word is illegible, return "null" for that field. Do not hallucinate or guess.
2. CONTEXT AWARENESS. Distinguish between the "Patient Name" and "Doctor Name" based on layout.
3. MEDICINE PARSING. For every medication, extract:
   - Name: The drug name
   - Dosage: Strength (e.g., 500mg)
   - Frequency: The intake schedule (e.g., "1-0-1", "BD", "Once a day")
   - Duration: How long to take it (e.g., "5 days")
4. LAB VALUES. If the image is a lab report, extract the test name, result value, and units.
5. ABBREVIATIONS. If the doctor writes "1-0-1", keep it as "1-0-1" in the 'frequency' field.

OUTPUT FORMAT:
Return ONLY the raw JSON object. Do not include markdown formatting.

{
    "document_type": "Prescription" or "Lab Report",
    "doctor_info": {
        "name": "string or null",
        "clinic_name": "string or null"
    },
    "patient_info": {
        "name": "string or null",
        "age": "string or null",
        "gender": "string or null",
        "date_of_visit": "YYYY-MM-DD or null"
    },
    "vitals": {
        "blood_pressure": "string or null",
        "weight": "string or null",
        "temperature": "string or null"
    },
    "diagnosis": ["string", "string"],
    "medicines": [
        {
            "drug_name": "string",
            "dosage": "string or null",
            "frequency": "string or null",
            "duration": "string or null",
            "instructions": "string or null (e.g., 'after food')"
        }
    ],
    "lab_tests_requested": ["string", "string"],
    "lab_results_found": [
        {
            "test_name": "string",
            "value": "string",
            "unit": "string",
            "reference_range": "string or null"
        }
    ]
}
```

---

## IX. Security & Compliance (HIPAA)

1. **Vertex AI BAA:** Ensure the Google Cloud project has a signed **Business Associate Agreement (BAA)**. This prevents Google from using your data for model training.

2. **Encryption at Rest:** Enable **CMEK (Customer-Managed Encryption Keys)** for MongoDB and PostgreSQL volumes.

3. **Data Access:** Implement strictly scoped **Role-Based Access Control (RBAC)**. A pharmacy user must only access the medicines array of a specific `event_id`, never the full patient history.

### Critical: HIPAA/Privacy Issue

**Do NOT use the API key from "Google AI Studio" (aistudio.google.com).**
- **Why:** That is the consumer/developer preview version. Google may retain data sent there for training their models.

**You MUST use "Vertex AI" on Google Cloud Platform (GCP).**
- **Why:** Vertex AI is the enterprise version. It supports HIPAA compliance. When you sign a BAA with Google, they contractually agree not to use your data to train their models.

---

## X. Cost Optimization Strategy (Model Routing)

Gemini 1.5 Pro is powerful but more expensive. Gemini 1.5 **Flash** is faster and much cheaper.

- **Use Gemini Flash for:** Printed lab reports, typed letters, and clear handwriting
- **Use Gemini Pro for:** Complex, messy, cursive doctor handwriting
- **System Logic:** Try processing with Flash first. If the output confidence is low or fields are missing, automatically retry with Pro.

---

## XI. Development Roadmap

| Phase | Feature | Tech Implementation |
|-------|---------|---------------------|
| **Phase 1: Validation** | "The Magic Camera" | Build a Flutter prototype that takes a photo and sends it to Gemini Vertex AI. Display the extracted JSON back to the user to edit/verify. **Do not save data yet.** Focus on refining your Prompt. |
| **Phase 2: Core Data** | Digital Filing Cabinet | Set up the PostgreSQL database. Create the schema to store the JSON data. Build the logic: *If Phone Number exists → Append data. If new → Create Patient.* |
| **Phase 3: The Graph** | Doctor-Doctor Sharing | Build the "Share" feature. When Doctor A shares a file, they share the access token to that row. Doctor B's app fetches and renders it. |
| **Phase 4: Marketplace** | Pharmacy Connect | Onboard pharmacies. They get the digital text (extracted by your app), making their billing instant. |

---

## XII. Pricing Strategy (SaaS)

Since you are using a powerful LLM (Gemini), your per-request cost is higher than a simple database app.

**The "Usage-Based" Model for Doctors:**

- **Free:** 50 scans/month (Loss leader to get them addicted to the convenience)
- **Pro ($25/month):** 500 scans/month + "Smart Analytics" (e.g., "Show me how many patients I diagnosed with Flu this month")

**Why this works:** Doctors won't pay for "storage." They **will** pay for "saving time" (not having to type).

---

## XIII. Pro-Tips for Better Accuracy

### 1. Image Pre-processing (In Flutter)

Before sending the image to Gemini, use a library in Flutter to **increase contrast** and **convert to grayscale**. Doctors often write with blue ink on white paper; high contrast makes the ink "pop" for the AI.

### 2. The "Human-in-the-Loop" UI

Never save the JSON directly to the database. Your App UI should display the extracted data in editable text fields.

**User Flow:** Take Photo → Loading Spinner → **Form Pre-filled with JSON data** → Doctor verifies/edits → Save

### 3. Handling "1-0-1" vs "TID"

Doctors use different shorthand for the same thing. Don't ask the AI to standardize it (it might make a mistake). Ask the AI to extract exactly what is written. Then, in your Python Backend code, write a simple mapping function:

```python
def map_frequency(freq_text):
    freq_text = freq_text.lower().replace(" ", "")
    if freq_text in ["1-0-1", "bd", "bid"]:
        return "Twice Daily"
    if freq_text in ["1-0-0", "od"]:
        return "Once Daily"
    return freq_text  # Default to original if unknown
```

---

## XIV. Critical Challenges to Watch

### 1. Accuracy Risk

If the app misreads "10mg" as "100mg" due to bad handwriting, it is a liability.

**Solution:** Always display the **original image** alongside the transcribed text. Add a disclaimer: *"AI transcription may contain errors. Please verify with the original image."* The Pharmacist must always verify the image.

### 2. Data Privacy

Medical data is sensitive.

**Solution:** Use end-to-end encryption. Store data in a centralized cloud but ensure strictly role-based access control (RBAC). A pharmacy should only see the *current* prescription, not the patient's entire medical history.

---

## Why Gemini Pro is a "Super Weapon" for this App

1. **Multimodal Reasoning:** It doesn't just extract text; it extracts *meaning*. It can distinguish between a "Date of Birth" and a "Date of Consultation" even if they are written next to each other, which standard OCR fails at.

2. **Structured Output (JSON):** You can ask Gemini to output the handwritten prescription directly as a JSON object (schema), which solves your database storage problem immediately.

3. **Schema Agnostic:** Since your lab reports come in different formats, Gemini is perfect. You don't need to write 100 different templates for 100 different labs. You just tell Gemini: *"Extract the Glucose, Cholesterol, and Thyroid levels from this image,"* and it figures out the layout itself.

---

*Document Version: 1.0*  
*Last Updated: December 2024*
