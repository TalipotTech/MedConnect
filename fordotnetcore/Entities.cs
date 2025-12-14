using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace MedConnect.Api.Models;

// ============================================================================
// POSTGRESQL ENTITIES (Entity Framework Core)
// ============================================================================

/// <summary>
/// Base user entity for authentication (Single Table Inheritance)
/// </summary>
[Index(nameof(Phone), IsUnique = true)]
[Index(nameof(Email), IsUnique = true)]
public class User
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }
    
    [Required]
    [MaxLength(15)]
    public required string Phone { get; set; }
    
    [MaxLength(255)]
    public string? Email { get; set; }
    
    [Required]
    [MaxLength(255)]
    public required string PasswordHash { get; set; }
    
    [Required]
    public UserRole Role { get; set; }
    
    public bool IsVerified { get; set; } = false;
    public bool IsActive { get; set; } = true;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public enum UserRole
{
    Doctor,
    Patient,
    Pharmacy,
    Lab,
    DeliveryAgent
}

/// <summary>
/// Doctor profile with specialization and clinic details
/// </summary>
[Index(nameof(LicenseNumber), IsUnique = true)]
public class Doctor
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }
    
    [Required]
    public long UserId { get; set; }
    
    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;
    
    [Required]
    [MaxLength(100)]
    public required string FullName { get; set; }
    
    [MaxLength(100)]
    public string? Specialization { get; set; }
    
    [Required]
    [MaxLength(50)]
    public required string LicenseNumber { get; set; }
    
    [MaxLength(200)]
    public string? ClinicName { get; set; }
    
    [MaxLength(500)]
    public string? ClinicAddress { get; set; }
    
    /// <summary>
    /// PostGIS Point for geolocation queries
    /// </summary>
    [Column(TypeName = "geography(Point, 4326)")]
    public Point? ClinicLocation { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation
    public ICollection<Consultation> Consultations { get; set; } = new List<Consultation>();
}

/// <summary>
/// Patient profile with medical details
/// </summary>
[Index(nameof(Phone))]
public class Patient
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }
    
    /// <summary>
    /// Nullable for "shadow accounts" created by doctors
    /// </summary>
    public long? UserId { get; set; }
    
    [ForeignKey(nameof(UserId))]
    public User? User { get; set; }
    
    [Required]
    [MaxLength(15)]
    public required string Phone { get; set; }
    
    [MaxLength(100)]
    public string? FullName { get; set; }
    
    public DateOnly? DateOfBirth { get; set; }
    
    [MaxLength(10)]
    public string? Gender { get; set; }
    
    [MaxLength(5)]
    public string? BloodGroup { get; set; }
    
    [MaxLength(15)]
    public string? EmergencyContact { get; set; }
    
    [Column(TypeName = "geography(Point, 4326)")]
    public Point? Location { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation
    public ICollection<Consultation> Consultations { get; set; } = new List<Consultation>();
}

/// <summary>
/// Core consultation event linking Doctor, Patient, and MongoDB document
/// </summary>
[Index(nameof(PatientId), nameof(CreatedAt))]
[Index(nameof(DoctorId), nameof(CreatedAt))]
public class Consultation
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }
    
    [Required]
    public long DoctorId { get; set; }
    
    [ForeignKey(nameof(DoctorId))]
    public Doctor Doctor { get; set; } = null!;
    
    [Required]
    public long PatientId { get; set; }
    
    [ForeignKey(nameof(PatientId))]
    public Patient Patient { get; set; } = null!;
    
    /// <summary>
    /// URL to original scanned image in cloud storage
    /// </summary>
    [Required]
    [MaxLength(500)]
    public required string OriginalImageUrl { get; set; }
    
    /// <summary>
    /// MongoDB ObjectId linking to detailed extracted data
    /// </summary>
    [Required]
    [MaxLength(50)]
    public required string MongoDocumentId { get; set; }
    
    /// <summary>
    /// Searchable tags extracted from Gemini (for SQL queries)
    /// </summary>
    public string[] SummaryTags { get; set; } = Array.Empty<string>();
    
    /// <summary>
    /// Gemini confidence score (0.0 - 1.0)
    /// </summary>
    public double? OcrConfidence { get; set; }
    
    public DateTime ConsultationDate { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation
    public Prescription? Prescription { get; set; }
}

/// <summary>
/// Prescription linked to a consultation
/// </summary>
[Index(nameof(Status))]
public class Prescription
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }
    
    [Required]
    public long ConsultationId { get; set; }
    
    [ForeignKey(nameof(ConsultationId))]
    public Consultation Consultation { get; set; } = null!;
    
    [Required]
    public long PatientId { get; set; }
    
    [Required]
    public long DoctorId { get; set; }
    
    /// <summary>
    /// MongoDB ObjectId for detailed prescription data
    /// </summary>
    [Required]
    [MaxLength(50)]
    public required string MongoDocumentId { get; set; }
    
    public PrescriptionStatus Status { get; set; } = PrescriptionStatus.Created;
    
    /// <summary>
    /// Pharmacy this prescription was shared with
    /// </summary>
    public long? SharedWithPharmacyId { get; set; }
    
    [ForeignKey(nameof(SharedWithPharmacyId))]
    public Pharmacy? SharedWithPharmacy { get; set; }
    
    public DateTime? SharedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum PrescriptionStatus
{
    Created,
    SharedWithPharmacy,
    Processing,
    Ready,
    OutForDelivery,
    Delivered,
    Cancelled
}

/// <summary>
/// Pharmacy profile
/// </summary>
public class Pharmacy
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }
    
    [Required]
    public long UserId { get; set; }
    
    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;
    
    [Required]
    [MaxLength(100)]
    public required string Name { get; set; }
    
    [MaxLength(500)]
    public string? Address { get; set; }
    
    [Column(TypeName = "geography(Point, 4326)")]
    public Point? Location { get; set; }
    
    public int ServiceRadiusKm { get; set; } = 5;
    public bool DeliveryEnabled { get; set; } = true;
    public bool IsActive { get; set; } = true;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Lab profile
/// </summary>
public class Lab
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }
    
    [Required]
    public long UserId { get; set; }
    
    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;
    
    [Required]
    [MaxLength(100)]
    public required string Name { get; set; }
    
    [MaxLength(500)]
    public string? Address { get; set; }
    
    [Column(TypeName = "geography(Point, 4326)")]
    public Point? Location { get; set; }
    
    /// <summary>
    /// Services offered (e.g., ["Blood Test", "X-Ray", "MRI"])
    /// </summary>
    public string[] ServicesOffered { get; set; } = Array.Empty<string>();
    
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Lab result reference
/// </summary>
[Index(nameof(PatientId), nameof(CreatedAt))]
public class LabResult
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }
    
    [Required]
    public long PatientId { get; set; }
    
    [ForeignKey(nameof(PatientId))]
    public Patient Patient { get; set; } = null!;
    
    public long? LabId { get; set; }
    
    [ForeignKey(nameof(LabId))]
    public Lab? Lab { get; set; }
    
    [Required]
    [MaxLength(100)]
    public required string ResultType { get; set; }
    
    [Required]
    [MaxLength(500)]
    public required string OriginalImageUrl { get; set; }
    
    [Required]
    [MaxLength(50)]
    public required string MongoDocumentId { get; set; }
    
    public double? OcrConfidence { get; set; }
    public DateTime TestDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Data access grant for sharing medical records
/// </summary>
public class DataAccessGrant
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }
    
    /// <summary>
    /// Patient who owns the data
    /// </summary>
    [Required]
    public long PatientId { get; set; }
    
    [ForeignKey(nameof(PatientId))]
    public Patient Patient { get; set; } = null!;
    
    /// <summary>
    /// Doctor/Pharmacy/Lab requesting access
    /// </summary>
    [Required]
    public long RequesterId { get; set; }
    
    [ForeignKey(nameof(RequesterId))]
    public User Requester { get; set; } = null!;
    
    [MaxLength(50)]
    public string ResourceType { get; set; } = "ALL_HISTORY";
    
    /// <summary>
    /// Specific resource ID if not all history
    /// </summary>
    public long? ResourceId { get; set; }
    
    public AccessGrantStatus Status { get; set; } = AccessGrantStatus.Pending;
    
    /// <summary>
    /// Access typically expires after 24-72 hours
    /// </summary>
    public DateTime? ExpiresAt { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RespondedAt { get; set; }
}

public enum AccessGrantStatus
{
    Pending,
    Approved,
    Rejected,
    Expired,
    Revoked
}

/// <summary>
/// Delivery agent profile
/// </summary>
public class DeliveryAgent
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }
    
    [Required]
    public long UserId { get; set; }
    
    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;
    
    [Required]
    [MaxLength(100)]
    public required string FullName { get; set; }
    
    [MaxLength(20)]
    public string? VehicleType { get; set; }
    
    [MaxLength(20)]
    public string? VehicleNumber { get; set; }
    
    [Column(TypeName = "geography(Point, 4326)")]
    public Point? CurrentLocation { get; set; }
    
    public bool IsAvailable { get; set; } = true;
    public bool IsActive { get; set; } = true;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Delivery tracking
/// </summary>
[Index(nameof(Status))]
public class Delivery
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }
    
    [Required]
    public long PrescriptionId { get; set; }
    
    [ForeignKey(nameof(PrescriptionId))]
    public Prescription Prescription { get; set; } = null!;
    
    [Required]
    public long PharmacyId { get; set; }
    
    [ForeignKey(nameof(PharmacyId))]
    public Pharmacy Pharmacy { get; set; } = null!;
    
    public long? AgentId { get; set; }
    
    [ForeignKey(nameof(AgentId))]
    public DeliveryAgent? Agent { get; set; }
    
    public DeliveryStatus Status { get; set; } = DeliveryStatus.Pending;
    
    [Column(TypeName = "geography(Point, 4326)")]
    public Point? DeliveryLocation { get; set; }
    
    [MaxLength(500)]
    public string? DeliveryAddress { get; set; }
    
    public decimal? DeliveryFee { get; set; }
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;
    
    public DateTime? PickedUpAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum DeliveryStatus
{
    Pending,
    Assigned,
    PickedUp,
    InTransit,
    Delivered,
    Failed,
    Cancelled
}

public enum PaymentStatus
{
    Pending,
    Paid,
    Refunded,
    Failed
}
