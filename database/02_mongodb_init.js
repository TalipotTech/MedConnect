-- =============================================
-- MONGODB INITIALIZATION SCRIPT
-- Collections and Indexes for MedConnect v2.1
-- =============================================

-- This file contains MongoDB collection schemas and index creation commands
-- Run these commands in MongoDB shell or via Python motor driver

-- =============================================
-- COLLECTION: consultation_records
-- =============================================

db.consultation_records.createIndex({ "consultation_id": 1 }, { unique: true });
db.consultation_records.createIndex({ "patient_id": 1, "created_at": -1 });
db.consultation_records.createIndex({ "doctor_id": 1 });
db.consultation_records.createIndex({ "extracted_data.diagnosis.condition": "text" });
db.consultation_records.createIndex({ "extracted_data.symptoms": 1 });

-- Sample document structure:
-- {
--     "_id": ObjectId("..."),
--     "consultation_id": 12345,  // BIGINT reference to PostgreSQL
--     "patient_id": 67890,
--     "doctor_id": 11,
--     "image_url": "gs://medconnect-images/consultations/consultation_12345.jpg",
--     "raw_ocr_text": "Patient complaining of fever...",
--     "confidence_score": 0.87,
--     "extracted_data": {
--         "patient_name": "John Doe",
--         "date": "2024-01-15",
--         "chief_complaint": "Fever and cough",
--         "symptoms": ["Fever", "Cough", "Body ache"],
--         "vitals": {
--             "temperature": "101°F",
--             "bp": "120/80",
--             "pulse": "85"
--         },
--         "diagnosis": {
--             "condition": "Acute Bronchitis",
--             "icd_code": "J20.9"
--         },
--         "medications": [
--             {
--                 "name": "Azithromycin",
--                 "dosage": "500mg",
--                 "frequency": "1-0-0",
--                 "duration": "5 days",
--                 "instructions": "After meals"
--             }
--         ],
--         "follow_up": "After 5 days",
--         "notes": "Rest advised"
--     },
--     "created_at": ISODate("2024-01-15T10:30:00Z"),
--     "updated_at": ISODate("2024-01-15T10:30:00Z")
-- }

-- =============================================
-- COLLECTION: prescription_records
-- =============================================

db.prescription_records.createIndex({ "prescription_id": 1 }, { unique: true });
db.prescription_records.createIndex({ "patient_id": 1, "created_at": -1 });
db.prescription_records.createIndex({ "doctor_id": 1 });
db.prescription_records.createIndex({ "pharmacy_id": 1 });
db.prescription_records.createIndex({ "medications.name": "text" });

-- Sample document structure:
-- {
--     "_id": ObjectId("..."),
--     "prescription_id": 54321,  // BIGINT reference
--     "consultation_id": 12345,
--     "patient_id": 67890,
--     "doctor_id": 11,
--     "pharmacy_id": 22,
--     "image_url": "gs://medconnect-images/prescriptions/prescription_54321.jpg",
--     "raw_ocr_text": "Rx...",
--     "confidence_score": 0.92,
--     "extracted_data": {
--         "patient_name": "John Doe",
--         "patient_age": 35,
--         "date": "2024-01-15",
--         "medications": [
--             {
--                 "name": "Azithromycin",
--                 "dosage": "500mg",
--                 "frequency": "1-0-0",
--                 "duration": "5 days",
--                 "quantity": 5,
--                 "instructions": "After meals"
--             },
--             {
--                 "name": "Paracetamol",
--                 "dosage": "650mg",
--                 "frequency": "1-1-1",
--                 "duration": "3 days",
--                 "quantity": 9,
--                 "instructions": "If fever"
--             }
--         ],
--         "doctor_notes": "Continue for full course"
--     },
--     "total_estimated_cost": 250.00,
--     "status_history": [
--         {
--             "status": "shared",
--             "timestamp": ISODate("2024-01-15T10:35:00Z"),
--             "user_id": 11
--         }
--     ],
--     "created_at": ISODate("2024-01-15T10:35:00Z"),
--     "updated_at": ISODate("2024-01-15T10:35:00Z")
-- }

-- =============================================
-- COLLECTION: lab_result_records
-- =============================================

db.lab_result_records.createIndex({ "lab_result_id": 1 }, { unique: true });
db.lab_result_records.createIndex({ "patient_id": 1, "test_date": -1 });
db.lab_result_records.createIndex({ "lab_id": 1 });
db.lab_result_records.createIndex({ "test_results.test_name": "text" });
db.lab_result_records.createIndex({ "test_results.category": 1 });

-- Sample document structure (flexible schema for different lab formats):
-- {
--     "_id": ObjectId("..."),
--     "lab_result_id": 98765,  // BIGINT reference
--     "patient_id": 67890,
--     "doctor_id": 11,
--     "lab_id": 33,
--     "image_url": "gs://medconnect-images/lab_results/lab_98765.jpg",
--     "raw_ocr_text": "Complete Blood Count...",
--     "confidence_score": 0.89,
--     "extracted_data": {
--         "patient_name": "John Doe",
--         "test_date": "2024-01-14",
--         "lab_name": "City Diagnostics",
--         "report_number": "LAB-2024-001234",
--         "test_results": [
--             {
--                 "category": "Hematology",
--                 "test_name": "Hemoglobin",
--                 "result": "14.5",
--                 "unit": "g/dL",
--                 "reference_range": "13.0-17.0",
--                 "status": "normal"
--             },
--             {
--                 "category": "Hematology",
--                 "test_name": "WBC Count",
--                 "result": "8500",
--                 "unit": "/cumm",
--                 "reference_range": "4000-11000",
--                 "status": "normal"
--             },
--             {
--                 "category": "Biochemistry",
--                 "test_name": "Blood Glucose (Fasting)",
--                 "result": "95",
--                 "unit": "mg/dL",
--                 "reference_range": "70-100",
--                 "status": "normal"
--             }
--         ],
--         "summary": "All parameters within normal limits",
--         "doctor_notes": "Results reviewed"
--     },
--     "test_date": ISODate("2024-01-14T00:00:00Z"),
--     "uploaded_at": ISODate("2024-01-15T09:00:00Z")
-- }

-- =============================================
-- COLLECTION: ai_processing_logs
-- =============================================

db.ai_processing_logs.createIndex({ "created_at": -1 });
db.ai_processing_logs.createIndex({ "entity_type": 1, "entity_id": 1 });
db.ai_processing_logs.createIndex({ "model_used": 1 });
db.ai_processing_logs.createIndex({ "success": 1 });

-- Sample document structure:
-- {
--     "_id": ObjectId("..."),
--     "entity_type": "consultation",  // or "prescription", "lab_result"
--     "entity_id": 12345,
--     "image_url": "gs://...",
--     "model_used": "gemini-1.5-pro-001",
--     "prompt_tokens": 1024,
--     "completion_tokens": 512,
--     "total_cost": 0.0052,
--     "processing_time_ms": 2340,
--     "confidence_score": 0.87,
--     "success": true,
--     "error_message": null,
--     "retry_count": 0,
--     "created_at": ISODate("2024-01-15T10:30:00Z")
-- }

-- =============================================
-- VALIDATION RULES (MongoDB Schema Validation)
-- =============================================

db.createCollection("consultation_records", {
   validator: {
      $jsonSchema: {
         bsonType: "object",
         required: ["consultation_id", "patient_id", "doctor_id", "image_url", "created_at"],
         properties: {
            consultation_id: {
               bsonType: "long",
               description: "must be a long integer and is required"
            },
            patient_id: {
               bsonType: "long",
               description: "must be a long integer and is required"
            },
            doctor_id: {
               bsonType: "long",
               description: "must be a long integer and is required"
            },
            confidence_score: {
               bsonType: "double",
               minimum: 0,
               maximum: 1
            }
         }
      }
   }
});

db.createCollection("prescription_records", {
   validator: {
      $jsonSchema: {
         bsonType: "object",
         required: ["prescription_id", "patient_id", "doctor_id", "created_at"],
         properties: {
            prescription_id: {
               bsonType: "long"
            },
            patient_id: {
               bsonType: "long"
            },
            doctor_id: {
               bsonType: "long"
            }
         }
      }
   }
});

db.createCollection("lab_result_records", {
   validator: {
      $jsonSchema: {
         bsonType: "object",
         required: ["lab_result_id", "patient_id", "uploaded_at"],
         properties: {
            lab_result_id: {
               bsonType: "long"
            },
            patient_id: {
               bsonType: "long"
            }
         }
      }
   }
});
