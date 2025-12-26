using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MedConnect.API.Models;

/// <summary>
/// Provider-scanned prescriptions table
/// </summary>
[Table("provider_prescriptions")]
public class ProviderPrescription
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }
    
    public long? ConsultationId { get; set; }
    
    public long? PatientId { get; set; }
    
    public long? DoctorId { get; set; }
    
    [MaxLength(100)]
    public string? DoctorName { get; set; }
    
    [MaxLength(100)]
    public string? PatientName { get; set; }
    
    [MaxLength(20)]
    public string? PatientPhoneNo { get; set; }
    
    public int? ClinicId { get; set; }
    
    [MaxLength(200)]
    public string? ClinicName { get; set; }
    
    [MaxLength(6)]
    public string MedicineForWhom { get; set; } = "self"; // "self" or "others"
    
    [Required]
    [MaxLength(50)]
    public required string MongoDocumentId { get; set; }
    
    public long? JsonDocsId { get; set; }
    
    [Required]
    [MaxLength(30)]
    public required string Status { get; set; }
    
    public long? SharedWithPharmacyId { get; set; }
    
    public DateTime? SharedAt { get; set; }
    
    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
     public int? ProviderId { get; set; }
}

/// <summary>
/// JSON documents table for storing OCR extracted data
/// </summary>
[Table("JsonDocs")]
public class OcrJsonDocument
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }
    
    [Column("Log")]
    public string? Log { get; set; }
    
    [MaxLength(50)]
    public string? JsonDocumentId { get; set; } // MongoDB document ID
    
    [MaxLength(10)]
    public string? DocFor { get; set; } // diag|consult|presc|lab
    
    public long? ConsultationId { get; set; }
    
    [MaxLength(100)]
    public string? PatientName { get; set; }
    
    [MaxLength(20)]
    public string? PhoneNo { get; set; }
    
    public DateTime CreatedTime { get; set; } = DateTime.UtcNow;
}
