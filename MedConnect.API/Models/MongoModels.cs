using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Text.Json.Serialization;

namespace MedConnect.API.Models;

/// <summary>
/// MongoDB document for consultation detailed records
/// </summary>
public class ConsultationRecord
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    [JsonPropertyName("_id")]
    public string? Id { get; set; }
    
    [BsonElement("consultation_id")]
    [JsonPropertyName("consultation_id")]
    public long ConsultationId { get; set; }
    
    [BsonElement("patient_id")]
    [JsonPropertyName("patient_id")]
    public long PatientId { get; set; }
    
    [BsonElement("doctor_id")]
    [JsonPropertyName("doctor_id")]
    public long DoctorId { get; set; }
    
    [BsonElement("raw_ocr_text")]
    [JsonPropertyName("raw_ocr_text")]
    public string? RawOcrText { get; set; }
    
    [BsonElement("ocr_confidence")]
    [JsonPropertyName("ocr_confidence")]
    public double OcrConfidence { get; set; }
    
    [BsonElement("processing_model")]
    [JsonPropertyName("processing_model")]
    public string ProcessingModel { get; set; } = "unknown";
    
    [BsonElement("processed_at")]
    [JsonPropertyName("processed_at")]
    public DateTime ProcessedAt { get; set; }
    
    [BsonElement("extracted_data")]
    [JsonPropertyName("extracted_data")]
    public ExtractedConsultationData ExtractedData { get; set; } = new();

    /// <summary>Every page photo of the consultation, in order (the first is also OriginalImageUrl).</summary>
    [BsonElement("page_image_urls")]
    [BsonIgnoreIfNull]
    [JsonPropertyName("page_image_urls")]
    public List<string>? PageImageUrls { get; set; }
    
    [BsonElement("created_at")]
    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Structured data extracted from consultation image
/// </summary>
public class ExtractedConsultationData
{
    /// <summary>What the document is: consultation, lab_report, imaging_report, discharge_summary, prescription or other.</summary>
    [BsonElement("document_type")]
    [BsonIgnoreIfNull]
    [JsonPropertyName("document_type")]
    public string? DocumentType { get; set; }

    [BsonElement("chief_complaint")]
    [JsonPropertyName("chief_complaint")]
    public string? ChiefComplaint { get; set; }
    
    [BsonElement("history_of_present_illness")]
    [JsonPropertyName("history_of_present_illness")]
    public string? HistoryOfPresentIllness { get; set; }
    
    [BsonElement("symptoms")]
    [JsonPropertyName("symptoms")]
    public List<SymptomDetail> Symptoms { get; set; } = new();
    
    [BsonElement("vital_signs")]
    [JsonPropertyName("vital_signs")]
    public VitalSigns? VitalSigns { get; set; }
    
    [BsonElement("physical_examination")]
    [JsonPropertyName("physical_examination")]
    public string? PhysicalExamination { get; set; }
    
    [BsonElement("diagnosis")]
    [JsonPropertyName("diagnosis")]
    public DiagnosisDetail? Diagnosis { get; set; }
    
    [BsonElement("clinical_notes")]
    [JsonPropertyName("clinical_notes")]
    public string? ClinicalNotes { get; set; }
    
    [BsonElement("follow_up")]
    [JsonPropertyName("follow_up")]
    public FollowUpDetail? FollowUp { get; set; }

    /// <summary>The patient as printed on the document (may differ from the registered patient).</summary>
    [BsonElement("patient_info")]
    [BsonIgnoreIfNull]
    [JsonPropertyName("patient_info")]
    public DocumentPatientInfo? PatientInfo { get; set; }

    /// <summary>The facility, IDs and doctors on the document.</summary>
    [BsonElement("source_document")]
    [BsonIgnoreIfNull]
    [JsonPropertyName("source_document")]
    public SourceDocumentInfo? SourceDocument { get; set; }
}

public class DocumentPatientInfo
{
    [BsonElement("name")] [JsonPropertyName("name")] public string? Name { get; set; }
    [BsonElement("age")] [JsonPropertyName("age")] public string? Age { get; set; }
    [BsonElement("gender")] [JsonPropertyName("gender")] public string? Gender { get; set; }
    [BsonElement("date_of_visit")] [JsonPropertyName("date_of_visit")] public string? DateOfVisit { get; set; }
}

public class SourceDocumentInfo
{
    [BsonElement("facility_name")] [JsonPropertyName("facility_name")] public string? FacilityName { get; set; }
    [BsonElement("facility_address")] [JsonPropertyName("facility_address")] public string? FacilityAddress { get; set; }
    [BsonElement("facility_patient_id")] [JsonPropertyName("facility_patient_id")] public string? FacilityPatientId { get; set; }
    [BsonElement("document_title")] [JsonPropertyName("document_title")] public string? DocumentTitle { get; set; }
    [BsonElement("document_date")] [JsonPropertyName("document_date")] public string? DocumentDate { get; set; }
    [BsonElement("referring_doctor")] [JsonPropertyName("referring_doctor")] public string? ReferringDoctor { get; set; }
    [BsonElement("reporting_doctor")] [JsonPropertyName("reporting_doctor")] public string? ReportingDoctor { get; set; }
}

public class SymptomDetail
{
    [BsonElement("name")]
    [JsonPropertyName("name")]
    public required string Name { get; set; }
    
    [BsonElement("duration")]
    [JsonPropertyName("duration")]
    public string? Duration { get; set; }
    
    [BsonElement("severity")]
    [JsonPropertyName("severity")]
    public string? Severity { get; set; }
}

public class VitalSigns
{
    [BsonElement("temperature")]
    [JsonPropertyName("temperature")]
    public MeasurementValue? Temperature { get; set; }
    
    [BsonElement("blood_pressure")]
    [JsonPropertyName("blood_pressure")]
    public BloodPressureValue? BloodPressure { get; set; }
    
    [BsonElement("pulse")]
    [JsonPropertyName("pulse")]
    public MeasurementValue? Pulse { get; set; }
    
    [BsonElement("spo2")]
    [JsonPropertyName("spo2")]
    public MeasurementValue? SpO2 { get; set; }
    
    [BsonElement("weight")]
    [JsonPropertyName("weight")]
    public MeasurementValue? Weight { get; set; }
    
    [BsonElement("height")]
    [JsonPropertyName("height")]
    public MeasurementValue? Height { get; set; }
}

public class MeasurementValue
{
    [BsonElement("value")]
    [JsonPropertyName("value")]
    public double? Value { get; set; }
    
    [BsonElement("unit")]
    [JsonPropertyName("unit")]
    public string? Unit { get; set; }
}

public class BloodPressureValue
{
    [BsonElement("systolic")]
    [JsonPropertyName("systolic")]
    public int? Systolic { get; set; }
    
    [BsonElement("diastolic")]
    [JsonPropertyName("diastolic")]
    public int? Diastolic { get; set; }
    
    [BsonElement("unit")]
    [JsonPropertyName("unit")]
    public string Unit { get; set; } = "mmHg";
}

public class DiagnosisDetail
{
    [BsonElement("primary")]
    [JsonPropertyName("primary")]
    public string? Primary { get; set; }
    
    [BsonElement("secondary")]
    [JsonPropertyName("secondary")]
    public List<string> Secondary { get; set; } = new();
    
    [BsonElement("icd_codes")]
    [JsonPropertyName("icd_codes")]
    public List<string> IcdCodes { get; set; } = new();
    
    [BsonElement("differential")]
    [JsonPropertyName("differential")]
    public List<string> Differential { get; set; } = new();
}

public class FollowUpDetail
{
    [BsonElement("required")]
    [JsonPropertyName("required")]
    public bool Required { get; set; }
    
    [BsonElement("days")]
    [JsonPropertyName("days")]
    public int? Days { get; set; }
    
    [BsonElement("notes")]
    [JsonPropertyName("notes")]
    public string? Notes { get; set; }
}

/// <summary>
/// MongoDB document for prescription records
/// </summary>
public class PrescriptionRecord
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    [JsonPropertyName("_id")]
    public string? Id { get; set; }
    
    [BsonElement("prescription_id")]
    [JsonPropertyName("prescription_id")]
    public long PrescriptionId { get; set; }
    
    [BsonElement("consultation_id")]
    [JsonPropertyName("consultation_id")]
    public long? ConsultationId { get; set; }
    
    [BsonElement("patient_id")]
    [JsonPropertyName("patient_id")]
    public long PatientId { get; set; }
    
    [BsonElement("doctor_id")]
    [JsonPropertyName("doctor_id")]
    public long DoctorId { get; set; }
    
    [BsonElement("raw_ocr_text")]
    [JsonPropertyName("raw_ocr_text")]
    public string? RawOcrText { get; set; }
    
    [BsonElement("ocr_confidence")]
    [JsonPropertyName("ocr_confidence")]
    public double OcrConfidence { get; set; }
    
    [BsonElement("extracted_data")]
    [JsonPropertyName("extracted_data")]
    public ExtractedPrescriptionData ExtractedData { get; set; } = new();
    
    [BsonElement("created_at")]
    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; }
}

public class ExtractedPrescriptionData
{
    [BsonElement("medicines")]
    [JsonPropertyName("medicines")]
    public List<MedicineDetail> Medicines { get; set; } = new();
    
    [BsonElement("additional_instructions")]
    [JsonPropertyName("additional_instructions")]
    public string? AdditionalInstructions { get; set; }
    
    [BsonElement("diet_advice")]
    [JsonPropertyName("diet_advice")]
    public string? DietAdvice { get; set; }
    
    [BsonElement("tests_advised")]
    [JsonPropertyName("tests_advised")]
    public List<string> TestsAdvised { get; set; } = new();
    
    [BsonElement("emergency_instructions")]
    [JsonPropertyName("emergency_instructions")]
    public string? EmergencyInstructions { get; set; }
}

public class MedicineDetail
{
    [BsonElement("name")]
    [JsonPropertyName("name")]
    public required string Name { get; set; }
    
    [BsonElement("generic_name")]
    [JsonPropertyName("generic_name")]
    public string? GenericName { get; set; }
    
    [BsonElement("strength")]
    [JsonPropertyName("strength")]
    public string? Strength { get; set; }
    
    [BsonElement("dosage_form")]
    [JsonPropertyName("dosage_form")]
    public string? DosageForm { get; set; }
    
    [BsonElement("dosage")]
    [JsonPropertyName("dosage")]
    public DosageDetail? Dosage { get; set; }
    
    [BsonElement("duration")]
    [JsonPropertyName("duration")]
    public string? Duration { get; set; }
    
    [BsonElement("quantity")]
    [JsonPropertyName("quantity")]
    public int? Quantity { get; set; }
    
    [BsonElement("instructions")]
    [JsonPropertyName("instructions")]
    public string? Instructions { get; set; }
}

public class DosageDetail
{
    [BsonElement("morning")]
    [JsonPropertyName("morning")]
    public double Morning { get; set; }
    
    [BsonElement("afternoon")]
    [JsonPropertyName("afternoon")]
    public double Afternoon { get; set; }
    
    [BsonElement("evening")]
    [JsonPropertyName("evening")]
    public double Evening { get; set; }
    
    [BsonElement("timing")]
    [JsonPropertyName("timing")]
    public string? Timing { get; set; } // "before_food", "after_food", "with_food", "anytime"
}
