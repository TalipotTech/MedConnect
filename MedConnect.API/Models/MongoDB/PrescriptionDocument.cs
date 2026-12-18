using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MedConnect.API.Models.MongoDB;

/// <summary>
/// MongoDB document for prescription scans with AI-extracted data
/// </summary>
public class PrescriptionDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("prescriptionId")]
    public long? PrescriptionId { get; set; } // SQL Server prescription ID (optional)

    [BsonElement("patientId")]
    public long PatientId { get; set; }

    [BsonElement("doctorId")]
    public long? DoctorId { get; set; }

    [BsonElement("consultationId")]
    public long? ConsultationId { get; set; }

    [BsonElement("providerId")]
    [BsonSerializer(typeof(FlexibleProviderIdSerializer))]
    public int? ProviderId { get; set; } // Provider who scanned (pharmacy/lab)

    [BsonElement("scanType")]
    public string ScanType { get; set; } = "patient"; // "patient" or "provider"

    [BsonElement("imageUrl")]
    public string? ImageUrl { get; set; }

    [BsonElement("imageStoragePath")]
    public string? ImageStoragePath { get; set; }

    [BsonElement("ocrData")]
    public OcrDataDocument OcrData { get; set; } = new();

    [BsonElement("medicines")]
    public List<MedicineDocument> Medicines { get; set; } = new();

    [BsonElement("status")]
    public string Status { get; set; } = "pending"; // pending, fulfilled, cancelled

    [BsonElement("sharedWith")]
    public List<SharedProviderDocument> SharedWith { get; set; } = new();

    [BsonElement("ocrRawJson")]
    public string? OcrRawJson { get; set; } // Raw Gemini OCR JSON response

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// OCR extracted data from prescription image
/// </summary>
public class OcrDataDocument
{
    [BsonElement("rawText")]
    public string? RawText { get; set; }

    [BsonElement("doctorName")]
    public string? DoctorName { get; set; }

    [BsonElement("doctorLicense")]
    public string? DoctorLicense { get; set; }

    [BsonElement("patientName")]
    public string? PatientName { get; set; }

    [BsonElement("patientAge")]
    public string? PatientAge { get; set; }
    
    [BsonElement("patientGender")]
    public string? PatientGender { get; set; }

    [BsonElement("prescriptionDate")]
    public string? PrescriptionDate { get; set; }

    [BsonElement("diagnosis")]
    public string? Diagnosis { get; set; }

    [BsonElement("notes")]
    public string? Notes { get; set; }

    [BsonElement("confidence")]
    public double Confidence { get; set; } = 0.0;
    
    // Enhanced OCR fields
    [BsonElement("document_type")]
    public string? DocumentType { get; set; }
    
    [BsonElement("doctor_info")]
    public DoctorInfoDocument? DoctorInfo { get; set; }
    
    [BsonElement("patient_info")]
    public PatientInfoDocument? PatientInfo { get; set; }
    
    [BsonElement("vitals")]
    public PrescriptionVitalsDocument? Vitals { get; set; }
    
    [BsonElement("diagnosis_list")]
    public List<string>? DiagnosisList { get; set; }
    
    [BsonElement("lab_tests_requested")]
    public List<string>? LabTestsRequested { get; set; }
    
    [BsonElement("confidence_notes")]
    public string? ConfidenceNotes { get; set; }
    
    [BsonElement("ocr_quality")]
    public string? OcrQuality { get; set; }
    
    [BsonElement("hospital_name")]
    public string? HospitalName { get; set; }
    
    [BsonElement("department")]
    public string? Department { get; set; }

    [BsonElement("refinement_history")]
    public List<Dictionary<string, object>>? RefinementHistory { get; set; }
}

public class DoctorInfoDocument
{
    [BsonElement("name")]
    public string? Name { get; set; }
    
    [BsonElement("hospital_name")]
    public string? HospitalName { get; set; }
    
    [BsonElement("department")]
    public string? Department { get; set; }
    
    [BsonElement("signature_legible")]
    public bool? SignatureLegible { get; set; }
}

/// <summary>Vitals written on the prescription (e.g. "BP-140/90"), as plain values without units.</summary>
public class PrescriptionVitalsDocument
{
    [BsonElement("blood_pressure")]
    public string? BloodPressure { get; set; }

    [BsonElement("pulse")]
    public string? Pulse { get; set; }

    [BsonElement("temperature")]
    public string? Temperature { get; set; }

    [BsonElement("weight")]
    public string? Weight { get; set; }

    [BsonElement("spo2")]
    public string? SpO2 { get; set; }
}

public class PatientInfoDocument
{
    [BsonElement("name")]
    public string? Name { get; set; }
    
    [BsonElement("age")]
    public string? Age { get; set; }
    
    [BsonElement("gender")]
    public string? Gender { get; set; }
    
    [BsonElement("date_of_visit")]
    public string? DateOfVisit { get; set; }
}

/// <summary>
/// Medicine information with AI enrichment
/// </summary>
public class MedicineDocument
{
    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;

    [BsonElement("genericName")]
    public string? GenericName { get; set; }

    [BsonElement("dosage")]
    public string? Dosage { get; set; }

    [BsonElement("frequency")]
    public string? Frequency { get; set; }

    [BsonElement("duration")]
    public string? Duration { get; set; }

    [BsonElement("instructions")]
    public string? Instructions { get; set; }

    [BsonElement("timing")]
    public string? Timing { get; set; } // "before_food", "after_food", "anytime"

    [BsonElement("dosageByAge")]
    public DosageByAgeDocument? DosageByAge { get; set; }

    [BsonElement("sideEffects")]
    public List<string> SideEffects { get; set; } = new();

    [BsonElement("warnings")]
    public List<string> Warnings { get; set; } = new();

    [BsonElement("interactions")]
    public List<string> Interactions { get; set; } = new();

    [BsonElement("aiEnriched")]
    public bool AiEnriched { get; set; } = false;

    [BsonElement("enrichedAt")]
    public DateTime? EnrichedAt { get; set; }
}

/// <summary>
/// Age-appropriate dosage information
/// </summary>
public class DosageByAgeDocument
{
    [BsonElement("infant")]
    public string? Infant { get; set; } // 0-2 years

    [BsonElement("child")]
    public string? Child { get; set; } // 2-12 years

    [BsonElement("teen")]
    public string? Teen { get; set; } // 12-18 years

    [BsonElement("adult")]
    public string? Adult { get; set; } // 18-65 years

    [BsonElement("elderly")]
    public string? Elderly { get; set; } // 65+ years

    [BsonElement("pregnant")]
    public string? Pregnant { get; set; }

    [BsonElement("breastfeeding")]
    public string? Breastfeeding { get; set; }
}

/// <summary>
/// Provider sharing information
/// </summary>
public class SharedProviderDocument
{
    [BsonElement("providerId")]
    [BsonSerializer(typeof(FlexibleProviderIdSerializer))]
    public int ProviderId { get; set; }

    [BsonElement("providerName")]
    public string ProviderName { get; set; } = string.Empty;

    [BsonElement("providerType")]
    public string ProviderType { get; set; } = string.Empty; // Pharmacy, Lab, etc.

    [BsonElement("sharedAt")]
    public DateTime SharedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("status")]
    public string Status { get; set; } = "pending"; // pending, accepted, fulfilled

    [BsonElement("notes")]
    public string? Notes { get; set; }
}

/// <summary>
/// Chat history for AI medicine chatbot
/// </summary>
public class ChatHistoryDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("userId")]
    public long UserId { get; set; }

    [BsonElement("prescriptionId")]
    public string? PrescriptionId { get; set; }

    [BsonElement("messages")]
    public List<ChatMessageDocument> Messages { get; set; } = new();

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Individual chat message
/// </summary>
public class ChatMessageDocument
{
    [BsonElement("role")]
    public string Role { get; set; } = string.Empty; // "user" or "assistant"

    [BsonElement("content")]
    public string Content { get; set; } = string.Empty;

    [BsonElement("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
