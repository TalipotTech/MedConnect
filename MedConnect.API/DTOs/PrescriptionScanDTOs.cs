using System.Text.Json.Serialization;

namespace MedConnect.API.DTOs;

// ============================================================================
// PRESCRIPTION SCAN DTOs
// ============================================================================

public class ProviderScanRequest
{
    public required int ProviderId { get; set; }
    public required string PatientPhone { get; set; }
    public string? PatientName { get; set; }
    // Image will be uploaded via form data
}

public class PatientScanRequest
{
    public long PatientId { get; set; }
    public long? DoctorId { get; set; }
    public long? ConsultationId { get; set; }
    // Image will be uploaded via form data
}

public class ScannedPrescriptionResponse
{
    public string Id { get; set; } = string.Empty; // MongoDB ObjectId
    public long? PrescriptionId { get; set; } // SQL prescription ID
    public string ImageUrl { get; set; } = string.Empty;
    public OcrDataDto OcrData { get; set; } = new();
    public List<MedicineDto> Medicines { get; set; } = new();
    public string Status { get; set; } = "pending";
    public DateTime CreatedAt { get; set; }
    /// <summary>Provider scans only: what the provider_prescriptions row holds — typed values, else read from the image.</summary>
    public ProviderPrescriptionDetailsDto? ProviderDetails { get; set; }
    /// <summary>Patients.Id the prescription belongs to; used to decide vitals access, never serialized.</summary>
    [JsonIgnore]
    public long PatientId { get; set; }
}

/// <summary>Patient/doctor/clinic details of a provider (pharmacy) scan, as stored in provider_prescriptions.</summary>
public class ProviderPrescriptionDetailsDto
{
    public long ProviderPrescriptionId { get; set; }
    public string? PatientPhone { get; set; }
    public string? PatientName { get; set; }
    public string? DoctorName { get; set; }
    public string? ClinicName { get; set; }
    public string MedicineForWhom { get; set; } = "self";
    public string Status { get; set; } = "Created"; // "Created" after scan, "Saved" once the pharmacist confirms
}

/// <summary>Pharmacist confirms (and may correct) the details after reviewing a scan.</summary>
public class SaveProviderPrescriptionDetailsRequest
{
    public required string ProviderId { get; set; } // numeric id or provider code, as in provider-scan
    public string? PatientName { get; set; }
    public string? DoctorName { get; set; }
    public string? ClinicName { get; set; }
    public string? MedicineForWhom { get; set; }
}

public class RefineRegionRequest
{
    public RegionCoordinates? Region { get; set; }
    public bool UseGeminiPro { get; set; } = true;
}

public class RegionCoordinates
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
}

public class OcrDataDto
{
    public string? DoctorName { get; set; }
    public string? PatientName { get; set; }
    public string? PatientAge { get; set; }
    public string? PatientGender { get; set; }
    public string? PrescriptionDate { get; set; }
    public string? Diagnosis { get; set; }
    public double Confidence { get; set; }
    
    // Enhanced OCR fields
    [JsonPropertyName("document_type")]
    public string? DocumentType { get; set; }
    
    [JsonPropertyName("doctor_info")]
    public DoctorInfoDto? DoctorInfo { get; set; }
    
    [JsonPropertyName("patient_info")]
    public PatientInfoDto? PatientInfo { get; set; }
    
    [JsonPropertyName("vitals")]
    public PrescriptionVitalsDto? Vitals { get; set; }
    
    [JsonPropertyName("diagnosis_list")]
    public List<string>? DiagnosisList { get; set; }
    
    [JsonPropertyName("lab_tests_requested")]
    public List<string>? LabTestsRequested { get; set; }
    
    [JsonPropertyName("confidence_notes")]
    public string? ConfidenceNotes { get; set; }
    
    [JsonPropertyName("ocr_quality")]
    public string? OcrQuality { get; set; }
    
    [JsonPropertyName("hospital_name")]
    public string? HospitalName { get; set; }
    
    [JsonPropertyName("department")]
    public string? Department { get; set; }

    [JsonPropertyName("refinement_history")]
    public List<Dictionary<string, object>>? RefinementHistory { get; set; }
}

/// <summary>Vitals written on the prescription, as plain values without units.</summary>
public class PrescriptionVitalsDto
{
    [JsonPropertyName("blood_pressure")]
    public string? BloodPressure { get; set; }

    [JsonPropertyName("pulse")]
    public string? Pulse { get; set; }

    [JsonPropertyName("temperature")]
    public string? Temperature { get; set; }

    [JsonPropertyName("weight")]
    public string? Weight { get; set; }

    [JsonPropertyName("spo2")]
    public string? SpO2 { get; set; }
}

public class MedicineDto
{
    public string Name { get; set; } = string.Empty;
    public string? GenericName { get; set; }
    public string? Dosage { get; set; }
    public string? Frequency { get; set; }
    public string? Duration { get; set; }
    public string? Instructions { get; set; }
    public string? Timing { get; set; }
    public bool AiEnriched { get; set; }
}

// ============================================================================
// MEDICINE INFORMATION DTOs
// ============================================================================

public class MedicineInfoRequest
{
    public required string MedicineName { get; set; }
    public int? PatientAge { get; set; }
}

public class MedicineInfoResponse
{
    public string Name { get; set; } = string.Empty;
    
    [JsonPropertyName("genericName")]
    public string? GenericName { get; set; }
    
    [JsonPropertyName("description")]
    public string? Description { get; set; }
    
    [JsonPropertyName("dosageByAge")]
    public MedicineDosageByAgeDto? DosageByAge { get; set; }
    
    [JsonPropertyName("sideEffects")]
    public List<string> SideEffects { get; set; } = new();
    
    [JsonPropertyName("warnings")]
    public List<string> Warnings { get; set; } = new();
    
    [JsonPropertyName("interactions")]
    public List<string> Interactions { get; set; } = new();
    
    [JsonPropertyName("storageInstructions")]
    public string? StorageInstructions { get; set; }
}

public class MedicineDosageByAgeDto
{
    [JsonPropertyName("infant")]
    public string? Infant { get; set; }
    
    [JsonPropertyName("child")]
    public string? Child { get; set; }
    
    [JsonPropertyName("teen")]
    public string? Teen { get; set; }
    
    [JsonPropertyName("adult")]
    public string? Adult { get; set; }
    
    [JsonPropertyName("elderly")]
    public string? Elderly { get; set; }
    
    [JsonPropertyName("pregnant")]
    public string? Pregnant { get; set; }
    
    [JsonPropertyName("breastfeeding")]
    public string? Breastfeeding { get; set; }
}

// ============================================================================
// AI CHATBOT DTOs
// ============================================================================

public class ChatRequest
{
    public long UserId { get; set; }
    public required string Message { get; set; }
    public string? PrescriptionId { get; set; }
    public List<string>? MedicineNames { get; set; }
}

public class ChatResponse
{
    public string Reply { get; set; } = string.Empty;
    public string ChatId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

// ============================================================================
// PRESCRIPTION SHARING DTOs
// ============================================================================

public class ShareScannedPrescriptionRequest
{
    public required string PrescriptionId { get; set; }
    public required List<int> ProviderIds { get; set; }
    public string? Notes { get; set; }
}

public class ShareScannedPrescriptionResponse
{
    public string PrescriptionId { get; set; } = string.Empty;
    public int SharedWithCount { get; set; }
    public List<SharedProviderDto> SharedWith { get; set; } = new();
}

public class SharedProviderDto
{
    public int ProviderId { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public string ProviderType { get; set; } = string.Empty;
    public string Status { get; set; } = "pending";
    public DateTime SharedAt { get; set; }
}

// ============================================================================
// PRESCRIPTION LIST DTOs
// ============================================================================

public class ScannedPrescriptionListItemDto
{
    public string Id { get; set; } = string.Empty;
    public string? DoctorName { get; set; }
    public string? PrescriptionDate { get; set; }
    public int MedicineCount { get; set; }
    public string Status { get; set; } = "pending";
    public string ImageUrl { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

// ============================================================================
// PROVIDER PRESCRIPTION DTOs
// ============================================================================

public class ProviderPrescriptionListDto
{
    public string Id { get; set; } = string.Empty;
    public long? SqlPrescriptionId { get; set; } // SQL Server prescription ID
    public string PatientName { get; set; } = string.Empty;
    public string? PatientPhone { get; set; }
    public string? DoctorName { get; set; }
    public string? ClinicName { get; set; }
    public string? PrescriptionDate { get; set; }
    public int MedicineCount { get; set; }
    public string Status { get; set; } = "pending";
    public DateTime ReceivedAt { get; set; }
    /// <summary>Gemini's own read-quality label ("High", "Good", "Fair", "Poor").</summary>
    public string? OcrQuality { get; set; }
    /// <summary>Medicines + diagnoses + lab tests read from this scan.</summary>
    public int DetailsFound { get; set; }
    /// <summary>How many scans of this same prescription the provider has (1 = only this one).</summary>
    public int ScanCount { get; set; } = 1;
}

/// <summary>One scan of a prescription, with markers of how well it was read (for comparing rescans).</summary>
public class ScanQualitySummaryDto
{
    public string Id { get; set; } = string.Empty;
    public DateTime ScannedAt { get; set; }
    public string Status { get; set; } = "Created";
    /// <summary>Gemini's own read-quality label ("High", "Good", "Fair", "Poor").</summary>
    public string? OcrQuality { get; set; }
    public int MedicineCount { get; set; }
    public int DiagnosisCount { get; set; }
    public int LabTestCount { get; set; }
    /// <summary>Medicines + diagnoses + lab tests read from this scan.</summary>
    public int DetailsFound { get; set; }
    /// <summary>True on the scan(s) that read the most details, when the scans differ.</summary>
    public bool MostDetails { get; set; }
}

public class UpdatePrescriptionStatusRequest
{
    public required string PrescriptionId { get; set; }
    public required string Status { get; set; } // "fulfilled", "cancelled"
    public string? Notes { get; set; }
}
