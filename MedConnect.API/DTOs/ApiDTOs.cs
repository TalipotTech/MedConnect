using System.ComponentModel.DataAnnotations;

namespace MedConnect.API.DTOs;

// ============================================================================
// AUTHENTICATION DTOs
// ============================================================================

public class RegisterRequest
{
    [Required]
    [Phone]
    [StringLength(15, MinimumLength = 10)]
    public required string Phone { get; set; }
    
    [Required]
    [StringLength(100, MinimumLength = 6)]
    public required string Password { get; set; }
    
    [Required]
    [EnumDataType(typeof(UserRole))]
    public required string Role { get; set; }
    
    [EmailAddress]
    public string? Email { get; set; }
    
    // Role-specific fields
    public string? FullName { get; set; }
    public string? LicenseNumber { get; set; } // For Doctor
    public string? Specialization { get; set; } // For Doctor
    public string? PharmacyName { get; set; } // For Pharmacy
}

public class LoginRequest
{
    [Required]
    public required string Phone { get; set; }
    
    [Required]
    public required string Password { get; set; }
}

public class AuthResponse
{
    public required string AccessToken { get; set; }
    public required string RefreshToken { get; set; }
    public required UserInfo User { get; set; }
}

public class UserInfo
{
    public long Id { get; set; }
    public required string Phone { get; set; }
    public string? Email { get; set; }
    public required string Role { get; set; }
    public bool IsVerified { get; set; }
    public long? ProfileId { get; set; } // Doctor/Patient/Pharmacy ID
}

public enum UserRole
{
    Admin,
    Doctor,
    Patient,
    Pharmacy,
    Lab,
    DeliveryAgent
}

// ============================================================================
// PATIENT DTOs
// ============================================================================

public class CreatePatientRequest
{
    [Required]
    [Phone]
    public required string Phone { get; set; }
    
    [StringLength(100)]
    public string? FullName { get; set; }
    
    public DateOnly? DateOfBirth { get; set; }
    
    [RegularExpression("^(Male|Female|Other)$")]
    public string? Gender { get; set; }
    
    [RegularExpression("^(A\\+|A-|B\\+|B-|AB\\+|AB-|O\\+|O-)$")]
    public string? BloodGroup { get; set; }
    
    [Phone]
    public string? EmergencyContact { get; set; }
    
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}

public class UpdatePatientRequest
{
    [StringLength(100)]
    public string? FullName { get; set; }
    
    public DateOnly? DateOfBirth { get; set; }
    
    [RegularExpression("^(Male|Female|Other)$")]
    public string? Gender { get; set; }
    
    [RegularExpression("^(A\\+|A-|B\\+|B-|AB\\+|AB-|O\\+|O-)$")]
    public string? BloodGroup { get; set; }
    
    [Phone]
    public string? EmergencyContact { get; set; }
    
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}

public class PatientResponse
{
    public long Id { get; set; }
    /// <summary>Readable patient ID shown to staff, e.g. "SUH-000012" (derived from <see cref="Id"/>).</summary>
    public string PatientCode => FormatPatientCode(Id);
    public long? UserId { get; set; }
    public required string Phone { get; set; }
    public string? FullName { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public int? Age { get; set; }
    public string? Gender { get; set; }
    public string? BloodGroup { get; set; }
    public string? EmergencyContact { get; set; }
    public LocationDto? Location { get; set; }
    public DateTime CreatedAt { get; set; }

    public static string FormatPatientCode(long id) => $"SUH-{id:D6}";

    public static PatientResponse FromEntity(MedConnect.API.Models.Patient patient)
    {
        int? age = null;
        if (patient.DateOfBirth.HasValue)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            age = today.Year - patient.DateOfBirth.Value.Year;
            if (patient.DateOfBirth.Value > today.AddYears(-age.Value))
                age--;
        }

        return new PatientResponse
        {
            Id = patient.Id,
            UserId = patient.UserId,
            Phone = patient.Phone,
            FullName = patient.FullName,
            DateOfBirth = patient.DateOfBirth,
            Age = age,
            Gender = patient.Gender,
            BloodGroup = patient.BloodGroup,
            EmergencyContact = patient.EmergencyContact,
            Location = patient.Location == null
                ? null
                : new LocationDto { Latitude = patient.Location.Y, Longitude = patient.Location.X },
            CreatedAt = patient.CreatedAt
        };
    }
}

public class LocationDto
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}

// ============================================================================
// CONSULTATION DTOs
// ============================================================================

public class CreateConsultationRequest
{
    [Required]
    public long PatientId { get; set; }
    
    [Required]
    public required string OriginalImageUrl { get; set; }
    
    [Required]
    public required string MongoDocumentId { get; set; }
    
    public string[]? SummaryTags { get; set; }
    
    [Range(0.0, 1.0)]
    public double? ConfidenceScore { get; set; }
}

public class ConsultationResponse
{
    public long Id { get; set; }
    public long DoctorId { get; set; }
    public string? DoctorName { get; set; }
    public long PatientId { get; set; }
    public string? PatientName { get; set; }
    public required string OriginalImageUrl { get; set; }
    public required string MongoDocumentId { get; set; }
    public string[] SummaryTags { get; set; } = Array.Empty<string>();
    public double? ConfidenceScore { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ConsultationListResponse
{
    public int TotalCount { get; set; }
    public int PageSize { get; set; }
    public int CurrentPage { get; set; }
    public List<ConsultationResponse> Consultations { get; set; } = new();
}

public class ConsultationDetailResponse
{
    public long Id { get; set; }
    public long DoctorId { get; set; }
    public string? DoctorName { get; set; }
    public long PatientId { get; set; }
    public string? PatientName { get; set; }
    public required string OriginalImageUrl { get; set; }
    public required string MongoDocumentId { get; set; }
    public string[] SummaryTags { get; set; } = Array.Empty<string>();
    public double? ConfidenceScore { get; set; }
    public DateTime CreatedAt { get; set; }
    public MedConnect.API.Models.ExtractedConsultationData? ExtractedData { get; set; }
    /// <summary>Every page photo, in order; empty for older single-photo consultations.</summary>
    public List<string> PageImageUrls { get; set; } = new();
}

// ============================================================================
// PRESCRIPTION DTOs
// ============================================================================

public class CreatePrescriptionRequest
{
    [Required]
    public long ConsultationId { get; set; }
    
    [Required]
    public long PatientId { get; set; }
    
    [Required]
    public required string MongoDocumentId { get; set; }
}

public class SharePrescriptionRequest
{
    [Required]
    public long PharmacyId { get; set; }
}

public class PrescriptionResponse
{
    public long Id { get; set; }
    public long ConsultationId { get; set; }
    public long PatientId { get; set; }
    public string? PatientName { get; set; }
    public long DoctorId { get; set; }
    public string? DoctorName { get; set; }
    public required string MongoDocumentId { get; set; }
    public required string Status { get; set; }
    public long? SharedWithPharmacyId { get; set; }
    public string? SharedWithPharmacyName { get; set; }
    public DateTime? SharedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PrescriptionListResponse
{
    public int TotalCount { get; set; }
    public int PageSize { get; set; }
    public int CurrentPage { get; set; }
    public List<PrescriptionResponse> Prescriptions { get; set; } = new();
}
