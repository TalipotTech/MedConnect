using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Text.Json.Serialization;

namespace MedConnect.API.Models.MongoDB;

/// <summary>
/// MongoDB document storing detailed diagnosis session data with HIPAA compliance
/// </summary>
public class DiagnosisSessionDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }
    
    [BsonElement("consultation_id")]
    public long ConsultationId { get; set; }
    
    [BsonElement("patient_id")]
    public long PatientId { get; set; }
    
    [BsonElement("doctor_id")]
    public long DoctorId { get; set; }
    
    [BsonElement("current_version")]
    public int CurrentVersion { get; set; } = 1;
    
    [BsonElement("status")]
    public string Status { get; set; } = "Active";
    
    [BsonElement("hipaa_audit")]
    public HipaaAuditInfo HipaaAudit { get; set; } = new();
    
    [BsonElement("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [BsonElement("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// MongoDB document storing version-specific diagnosis data
/// </summary>
public class DiagnosisVersionDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }
    
    [BsonElement("diagnosis_session_id")]
    public long DiagnosisSessionId { get; set; }
    
    [BsonElement("version_number")]
    public int VersionNumber { get; set; }
    
    [BsonElement("captured_images")]
    public List<CapturedImageData> CapturedImages { get; set; } = new();
    
    [BsonElement("extracted_data")]
    public ExtractedDiagnosisData ExtractedData { get; set; } = new();
    
    [BsonElement("ai_suggestions")]
    public AiDiagnosisSuggestions? AiSuggestions { get; set; }
    
    [BsonElement("doctor_notes")]
    public string? DoctorNotes { get; set; }
    
    [BsonElement("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Information about captured images in the diagnosis
/// </summary>
public class CapturedImageData
{
    [BsonElement("image_url")]
    public string ImageUrl { get; set; } = "";
    
    [BsonElement("image_type")]
    public string ImageType { get; set; } = "consultation_note"; // consultation_note, lab_result, scan, photo
    
    [BsonElement("ocr_result")]
    public OcrExtractionResult? OcrResult { get; set; }
    
    [BsonElement("captured_at")]
    public DateTime CapturedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// OCR extraction result for an image
/// </summary>
public class OcrExtractionResult
{
    [BsonElement("raw_text")]
    public string? RawText { get; set; }
    
    [BsonElement("confidence")]
    public double Confidence { get; set; }
    
    [BsonElement("model_used")]
    public string ModelUsed { get; set; } = "";
    
    [BsonElement("extracted_fields")]
    public Dictionary<string, object> ExtractedFields { get; set; } = new();
}

/// <summary>
/// Extracted diagnosis data from all images
/// </summary>
public class ExtractedDiagnosisData
{
    [BsonElement("symptoms")]
    public List<string> Symptoms { get; set; } = new();
    
    [BsonElement("observations")]
    public List<string> Observations { get; set; } = new();
    
    [BsonElement("chief_complaints")]
    public List<string> ChiefComplaints { get; set; } = new();
    
    [BsonElement("physical_examination")]
    public Dictionary<string, string> PhysicalExamination { get; set; } = new();
    
    [BsonElement("vitals")]
    public Dictionary<string, string> Vitals { get; set; } = new();
    
    [BsonElement("preliminary_diagnosis")]
    public List<string> PreliminaryDiagnosis { get; set; } = new();
}

/// <summary>
/// AI-generated diagnosis suggestions
/// </summary>
public class AiDiagnosisSuggestions
{
    [BsonElement("model_used")]
    [JsonPropertyName("model_used")]
    public string ModelUsed { get; set; } = "";
    
    [BsonElement("confidence_score")]
    [JsonPropertyName("confidence_score")]
    public double ConfidenceScore { get; set; }
    
    [BsonElement("suggested_diagnoses")]
    [JsonPropertyName("suggested_diagnoses")]
    public List<SuggestedDiagnosis> SuggestedDiagnoses { get; set; } = new();
    
    [BsonElement("recommended_medicines")]
    [JsonPropertyName("recommended_medicines")]
    public List<RecommendedMedicine> RecommendedMedicines { get; set; } = new();
    
    [BsonElement("recommended_lab_tests")]
    [JsonPropertyName("recommended_lab_tests")]
    public List<RecommendedLabTest> RecommendedLabTests { get; set; } = new();
    
    [BsonElement("recommended_procedures")]
    [JsonPropertyName("recommended_procedures")]
    public List<RecommendedProcedure> RecommendedProcedures { get; set; } = new();
    
    [BsonElement("clinical_reasoning")]
    [JsonPropertyName("clinical_reasoning")]
    public string? ClinicalReasoning { get; set; }
    
    [BsonElement("red_flags")]
    [JsonPropertyName("red_flags")]
    public List<string> RedFlags { get; set; } = new();
    
    [BsonElement("follow_up_recommendations")]
    [JsonPropertyName("follow_up_recommendations")]
    public string? FollowUpRecommendations { get; set; }
    
    [BsonElement("generated_at")]
    [JsonPropertyName("generated_at")]
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Suggested diagnosis with confidence and reasoning
/// </summary>
public class SuggestedDiagnosis
{
    [BsonElement("diagnosis_name")]
    [JsonPropertyName("diagnosis_name")]
    public string DiagnosisName { get; set; } = "";
    
    [BsonElement("icd_10_code")]
    [JsonPropertyName("icd_10_code")]
    public string? Icd10Code { get; set; }
    
    [BsonElement("confidence")]
    [JsonPropertyName("confidence")]
    public double Confidence { get; set; }
    
    [BsonElement("reasoning")]
    [JsonPropertyName("reasoning")]
    public string? Reasoning { get; set; }
    
    [BsonElement("differential_diagnoses")]
    [JsonPropertyName("differential_diagnoses")]
    public List<string> DifferentialDiagnoses { get; set; } = new();
}

/// <summary>
/// Recommended medicine with dosage and rationale
/// </summary>
public class RecommendedMedicine
{
    [BsonElement("medicine_name")]
    [JsonPropertyName("medicine_name")]
    public string MedicineName { get; set; } = "";
    
    [BsonElement("generic_name")]
    [JsonPropertyName("generic_name")]
    public string? GenericName { get; set; }
    
    [BsonElement("dosage")]
    [JsonPropertyName("dosage")]
    public string? Dosage { get; set; }
    
    [BsonElement("frequency")]
    [JsonPropertyName("frequency")]
    public string? Frequency { get; set; }
    
    [BsonElement("duration")]
    [JsonPropertyName("duration")]
    public string? Duration { get; set; }
    
    [BsonElement("route")]
    [JsonPropertyName("route")]
    public string? Route { get; set; }
    
    [BsonElement("rationale")]
    [JsonPropertyName("rationale")]
    public string? Rationale { get; set; }
    
    [BsonElement("precautions")]
    [JsonPropertyName("precautions")]
    public List<string> Precautions { get; set; } = new();
    
    [BsonElement("contraindications")]
    [JsonPropertyName("contraindications")]
    public List<string> Contraindications { get; set; } = new();
}

/// <summary>
/// Recommended lab test with priority and reason
/// </summary>
public class RecommendedLabTest
{
    [BsonElement("test_name")]
    [JsonPropertyName("test_name")]
    public string TestName { get; set; } = "";
    
    [BsonElement("test_type")]
    [JsonPropertyName("test_type")]
    public string? TestType { get; set; }
    
    [BsonElement("priority")]
    [JsonPropertyName("priority")]
    public string Priority { get; set; } = "Routine"; // Urgent, High, Routine
    
    [BsonElement("reason")]
    [JsonPropertyName("reason")]
    public string? Reason { get; set; }
    
    [BsonElement("expected_turnaround")]
    [JsonPropertyName("expected_turnaround")]
    public string? ExpectedTurnaround { get; set; }
}

/// <summary>
/// Recommended procedure or referral
/// </summary>
public class RecommendedProcedure
{
    [BsonElement("procedure_name")]
    [JsonPropertyName("procedure_name")]
    public string ProcedureName { get; set; } = "";
    
    [BsonElement("procedure_type")]
    [JsonPropertyName("procedure_type")]
    public string? ProcedureType { get; set; }
    
    [BsonElement("priority")]
    [JsonPropertyName("priority")]
    public string Priority { get; set; } = "Routine";
    
    [BsonElement("reason")]
    [JsonPropertyName("reason")]
    public string? Reason { get; set; }
    
    [BsonElement("specialist_referral")]
    [JsonPropertyName("specialist_referral")]
    public string? SpecialistReferral { get; set; }
}

/// <summary>
/// HIPAA compliance audit information
/// </summary>
public class HipaaAuditInfo
{
    [BsonElement("data_encrypted")]
    public bool DataEncrypted { get; set; } = true;
    
    [BsonElement("access_log")]
    public List<AccessLogEntry> AccessLog { get; set; } = new();
    
    [BsonElement("phi_handling_compliant")]
    public bool PhiHandlingCompliant { get; set; } = true;
    
    [BsonElement("consent_obtained")]
    public bool ConsentObtained { get; set; } = true;
    
    [BsonElement("data_retention_policy")]
    public string DataRetentionPolicy { get; set; } = "7_years";
}

/// <summary>
/// Access log entry for HIPAA audit trail
/// </summary>
public class AccessLogEntry
{
    [BsonElement("user_id")]
    public long UserId { get; set; }
    
    [BsonElement("user_role")]
    public string UserRole { get; set; } = "";
    
    [BsonElement("action")]
    public string Action { get; set; } = "";
    
    [BsonElement("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    
    [BsonElement("ip_address")]
    public string? IpAddress { get; set; }
}
