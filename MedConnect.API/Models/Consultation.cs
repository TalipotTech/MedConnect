using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MedConnect.API.Models;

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
    
    // Navigation - A consultation can have multiple prescriptions (e.g., initial, follow-up)
    public ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();
}
