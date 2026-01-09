using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using NetTopologySuite.Geometries;

namespace MedConnect.API.Models;

/// <summary>
/// Provider (Pharmacy, Lab, X-ray, Diagnostic Center, etc.)
/// Based on PRD-SuhamAI-v2.0 specifications
/// </summary>
public class Provider
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }
    
    [Required]
    public long UserId { get; set; }
    
    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;
    
    [Required]
    [MaxLength(255)]
    public required string BusinessName { get; set; }
    
    [Required]
    [MaxLength(50)]
    public required string BusinessType { get; set; } // 'Pharmacy', 'Lab', 'Diagnostic', 'Hospital', 'X-ray'
    
    [MaxLength(100)]
    public string? LicenseNumber { get; set; }
    
    [MaxLength(50)]
    public string? ProviderCode { get; set; } // Unique code like 'provider-mvp', 'pharmacy-123'
    
    [MaxLength(20)]
    public string? GSTNumber { get; set; }
    
    [MaxLength(500)]
    public string? Address { get; set; }
    
    [MaxLength(100)]
    public string? City { get; set; }
    
    [MaxLength(100)]
    public string? State { get; set; }
    
    [MaxLength(10)]
    public string? Pincode { get; set; }
    
    [Column(TypeName = "geography")]
    public Point? Location { get; set; }
    
    [MaxLength(20)]
    public string VerificationStatus { get; set; } = "Pending"; // 'Pending', 'Approved', 'Rejected'
    
    public DateTime? VerifiedAt { get; set; }
    
    public int? VerifiedBy { get; set; }
    
    /// <summary>
    /// Documents (license, certificates) stored in GCS
    /// Stored as JSON array of URLs
    /// </summary>
    [MaxLength(4000)]
    public string? DocumentUrls { get; set; }
    
    public bool IsActive { get; set; } = true;
    
    public int ServiceRadiusKm { get; set; } = 5;
    
    public bool DeliveryEnabled { get; set; } = false;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Provider-Patient Relationship Link
/// </summary>
public class ProviderPatientLink
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }
    
    [Required]
    public int ProviderId { get; set; }
    
    [ForeignKey(nameof(ProviderId))]
    public Provider Provider { get; set; } = null!;
    
    [Required]
    public long PatientId { get; set; }
    
    [ForeignKey(nameof(PatientId))]
    public Patient Patient { get; set; } = null!;
    
    public DateTime LinkedAt { get; set; } = DateTime.UtcNow;
    
    [Required]
    [MaxLength(20)]
    public required string LinkedBy { get; set; } // 'Provider', 'Patient'
}

/// <summary>
/// Prescription References linking to MongoDB documents
/// </summary>
public class PrescriptionRef
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }
    
    [Required]
    [MaxLength(50)]
    public required string MongoDocumentId { get; set; }
    
    [Required]
    public long PatientId { get; set; }
    
    [ForeignKey(nameof(PatientId))]
    public Patient Patient { get; set; } = null!;
    
    public int? ProviderId { get; set; }
    
    [ForeignKey(nameof(ProviderId))]
    public Provider? Provider { get; set; }
    
    public long? DoctorId { get; set; }
    
    [ForeignKey(nameof(DoctorId))]
    public Doctor? Doctor { get; set; }
    
    [Required]
    [MaxLength(20)]
    public required string ScannedBy { get; set; } // 'Provider', 'Patient', 'Doctor'
    
    public DateTime? SharedAt { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// OTP Verification records
/// </summary>
public class OtpVerification
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Required]
    [MaxLength(15)]
    public required string Phone { get; set; }
    
    [Required]
    [MaxLength(6)]
    public required string OtpCode { get; set; }
    
    [Required]
    [MaxLength(20)]
    public required string Purpose { get; set; } // 'Registration', 'Login', 'Verification'
    
    public bool IsUsed { get; set; } = false;
    
    public DateTime ExpiresAt { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Audit Log for HIPAA compliance
/// </summary>
public class AuditLog
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }
    
    public Guid? UserId { get; set; }
    
    [MaxLength(100)]
    public string? Action { get; set; }
    
    [MaxLength(50)]
    public string? EntityType { get; set; }
    
    [MaxLength(50)]
    public string? EntityId { get; set; }
    
    public string? Details { get; set; }
    
    [MaxLength(45)]
    public string? IPAddress { get; set; }
    
    [MaxLength(500)]
    public string? UserAgent { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
