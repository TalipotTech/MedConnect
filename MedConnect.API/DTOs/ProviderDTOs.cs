using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MedConnect.API.DTOs;

// ============================================================================
// PROVIDER REGISTRATION & MANAGEMENT DTOs
// ============================================================================

/// <summary>
/// Provider registration request
/// </summary>
public class ProviderRegisterRequest
{
    [Required]
    [Phone]
    [StringLength(15, MinimumLength = 10)]
    public required string Phone { get; set; }
    
    [Required]
    [StringLength(100, MinimumLength = 6)]
    public required string Password { get; set; }
    
    [EmailAddress]
    public string? Email { get; set; }
    
    [Required]
    [StringLength(255, MinimumLength = 3)]
    public required string BusinessName { get; set; }
    
    [Required]
    [RegularExpression("^(Pharmacy|Lab|Diagnostic|Hospital|X-ray)$")]
    public required string BusinessType { get; set; }
    
    [StringLength(100)]
    public string? LicenseNumber { get; set; }
    
    [StringLength(20)]
    [RegularExpression(@"^\d{2}[A-Z]{5}\d{4}[A-Z]{1}[A-Z\d]{1}[Z]{1}[A-Z\d]{1}$")]
    public string? GSTNumber { get; set; }
    
    [StringLength(500)]
    public string? Address { get; set; }
    
    [StringLength(100)]
    public string? City { get; set; }
    
    [StringLength(100)]
    public string? State { get; set; }
    
    [StringLength(10)]
    [RegularExpression(@"^\d{6}$")]
    public string? Pincode { get; set; }
    
    [Range(-90.0, 90.0)]
    public double? Latitude { get; set; }
    
    [Range(-180.0, 180.0)]
    public double? Longitude { get; set; }
    
    [Range(1, 50)]
    public int ServiceRadiusKm { get; set; } = 5;
    
    public bool DeliveryEnabled { get; set; } = false;
}

/// <summary>
/// Provider profile update request
/// </summary>
public class UpdateProviderRequest
{
    [StringLength(255)]
    public string? BusinessName { get; set; }
    
    [StringLength(500)]
    public string? Address { get; set; }
    
    [StringLength(100)]
    public string? City { get; set; }
    
    [StringLength(100)]
    public string? State { get; set; }
    
    [StringLength(10)]
    [RegularExpression(@"^\d{6}$")]
    public string? Pincode { get; set; }
    
    [Range(-90.0, 90.0)]
    public double? Latitude { get; set; }
    
    [Range(-180.0, 180.0)]
    public double? Longitude { get; set; }
    
    [Range(1, 50)]
    public int? ServiceRadiusKm { get; set; }
    
    public bool? DeliveryEnabled { get; set; }
    
    [EmailAddress]
    public string? Email { get; set; }
}

/// <summary>
/// Provider document upload request
/// </summary>
public class UploadProviderDocumentRequest
{
    [Required]
    public required IFormFile Document { get; set; }
    
    [Required]
    [StringLength(50)]
    public required string DocumentType { get; set; } // 'License', 'GST_Certificate', 'Identity_Proof'
}

/// <summary>
/// Provider response DTO
/// </summary>
public class ProviderResponse
{
    public int Id { get; set; }
    public long UserId { get; set; }
    public required string BusinessName { get; set; }
    public required string BusinessType { get; set; }
    public string? LicenseNumber { get; set; }
    public string? GSTNumber { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Pincode { get; set; }
    public LocationDto? Location { get; set; }
    public required string VerificationStatus { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public bool IsActive { get; set; }
    public int ServiceRadiusKm { get; set; }
    public bool DeliveryEnabled { get; set; }
    public List<string>? DocumentUrls { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Provider dashboard stats
/// </summary>
public class ProviderDashboardResponse
{
    public required ProviderResponse Provider { get; set; }
    public int TodayScans { get; set; }
    public int TotalPatients { get; set; }
    public int PendingShares { get; set; }
    public List<RecentScanDto> RecentScans { get; set; } = new();
}

public class RecentScanDto
{
    public int Id { get; set; }
    public string? PatientName { get; set; }
    public string? PatientPhone { get; set; }
    public DateTime ScannedAt { get; set; }
    public int MedicineCount { get; set; }
}

/// <summary>
/// OTP Request DTO
/// </summary>
public class SendOtpRequest
{
    [Required]
    [Phone]
    public required string Phone { get; set; }
    
    [Required]
    [RegularExpression("^(Registration|Login|Verification)$")]
    public required string Purpose { get; set; }
}

/// <summary>
/// OTP Verification DTO
/// </summary>
public class VerifyOtpRequest
{
    [Required]
    [Phone]
    public required string Phone { get; set; }
    
    [Required]
    [StringLength(6, MinimumLength = 6)]
    [RegularExpression(@"^\d{6}$")]
    public required string OtpCode { get; set; }
    
    [Required]
    public required string Purpose { get; set; }
}

public class OtpResponse
{
    public required string Message { get; set; }
    public DateTime ExpiresAt { get; set; }
}

/// <summary>
/// Provider verification (Admin)
/// </summary>
public class VerifyProviderRequest
{
    [Required]
    public Guid ProviderId { get; set; }
    
    [Required]
    [RegularExpression("^(Approved|Rejected)$")]
    public required string Status { get; set; }
    
    [StringLength(500)]
    public string? Comments { get; set; }
}

// ============================================================================
// PRESCRIPTION SCANNING DTOs (Provider Flow)
// ============================================================================

/// <summary>
/// Scan prescription request from Provider
/// </summary>
public class ProviderScanPrescriptionRequest
{
    [Required]
    public required IFormFile Image { get; set; }
    
    [Required]
    [Phone]
    public required string PatientPhone { get; set; }
    
    public string? PatientName { get; set; }
}

/// <summary>
/// Prescription scan response with medicine info
/// </summary>
public class PrescriptionScanResponse
{
    public Guid PrescriptionRefId { get; set; }
    public required string MongoDocumentId { get; set; }
    public required string Status { get; set; }
    public long? PatientId { get; set; }
    public string? PatientName { get; set; }
    public required ExtractedPrescriptionData ExtractedData { get; set; }
    public List<MedicineEnrichedInfo>? MedicineDetails { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Extracted prescription data from Gemini OCR
/// </summary>
public class ExtractedPrescriptionData
{
    public required string DocumentType { get; set; }
    public PatientInfoDto? PatientInfo { get; set; }
    public DoctorInfoDto? DoctorInfo { get; set; }
    public VitalsDto? Vitals { get; set; }
    public List<string>? Diagnosis { get; set; }
    public List<MedicationDto> Medications { get; set; } = new();
    public List<string>? LabTestsRequested { get; set; }
    public string? FollowUp { get; set; }
    public double ConfidenceScore { get; set; }
}

public class PatientInfoDto
{
    public string? Name { get; set; }
    public string? Age { get; set; }
    public string? Gender { get; set; }
    
    [JsonPropertyName("date_of_visit")]
    public string? DateOfVisit { get; set; }
}

public class DoctorInfoDto
{
    public string? Name { get; set; }
    public string? Specialty { get; set; }
    
    [JsonPropertyName("hospital_name")]
    public string? HospitalName { get; set; }
    
    public string? Department { get; set; }
    
    [JsonPropertyName("clinic_name")]
    public string? ClinicName { get; set; }
    
    [JsonPropertyName("clinic_address")]
    public string? ClinicAddress { get; set; }
    
    [JsonPropertyName("signature_legible")]
    public bool? SignatureLegible { get; set; }
}

public class VitalsDto
{
    public string? BloodPressure { get; set; }
    public string? Weight { get; set; }
    public string? Temperature { get; set; }
    public string? HeartRate { get; set; }
}

public class MedicationDto
{
    public string? DrugName { get; set; }
    public string? Dosage { get; set; }
    public string? Frequency { get; set; }
    public string? Duration { get; set; }
    public string? Instructions { get; set; }
}

/// <summary>
/// Medicine enriched information from Claude AI
/// </summary>
public class MedicineEnrichedInfo
{
    public required string MedicineName { get; set; }
    public string? GenericName { get; set; }
    public List<string>? BrandNames { get; set; }
    public string? Category { get; set; }
    public required string Description { get; set; }
    public List<string>? UsedFor { get; set; }
    public DosageByAgeDto? DosageByAge { get; set; }
    public SideEffectsDto? SideEffects { get; set; }
    public List<string>? Warnings { get; set; }
    public List<string>? Contraindications { get; set; }
    public List<string>? Interactions { get; set; }
    public string? StorageInstructions { get; set; }
}

public class DosageByAgeDto
{
    public string? Adults { get; set; }
    public string? Children6To12 { get; set; }
    public string? Children2To6 { get; set; }
    public string? Infants { get; set; }
    public string? MaxDaily { get; set; }
}

public class SideEffectsDto
{
    public List<string>? Common { get; set; }
    public List<string>? Rare { get; set; }
    public List<string>? Serious { get; set; }
}

// ============================================================================
// AI CHATBOT DTOs
// ============================================================================

/// <summary>
/// Chat request for prescription-specific queries
/// </summary>
public class PrescriptionChatRequest
{
    [Required]
    public Guid PrescriptionRefId { get; set; }
    
    [Required]
    [StringLength(1000, MinimumLength = 3)]
    public required string Message { get; set; }
    
    public string? SessionId { get; set; }
}

/// <summary>
/// Chat response
/// </summary>
public class PrescriptionChatResponse
{
    public required string SessionId { get; set; }
    public required string Message { get; set; }
    public required string Response { get; set; }
    public DateTime Timestamp { get; set; }
}

/// <summary>
/// Share prescription with patient
/// </summary>
public class SharePrescriptionWithPatientRequest
{
    [Required]
    public Guid PrescriptionRefId { get; set; }
    
    [Required]
    [Phone]
    public required string PatientPhone { get; set; }
    
    [RegularExpression("^(SMS|WhatsApp|InApp)$")]
    public string Method { get; set; } = "SMS";
}

public class SharePrescriptionResponse
{
    public required string Status { get; set; }
    public required string Message { get; set; }
    public DateTime SharedAt { get; set; }
}

/// <summary>
/// Chat message DTO
/// </summary>
public class ChatMessageDto
{
    public string Role { get; set; } = "user";
    public string Content { get; set; } = "";
}
