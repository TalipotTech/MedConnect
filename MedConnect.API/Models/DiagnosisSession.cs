using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MedConnect.API.Models;

/// <summary>
/// Represents a diagnosis session with multiple images and AI-assisted suggestions
/// </summary>
[Index(nameof(ConsultationId))]
[Index(nameof(CreatedAt))]
public class DiagnosisSession
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }
    
    [Required]
    public long ConsultationId { get; set; }
    
    [ForeignKey(nameof(ConsultationId))]
    public Consultation Consultation { get; set; } = null!;
    
    /// <summary>
    /// MongoDB ObjectId linking to detailed diagnosis data
    /// </summary>
    [Required]
    [MaxLength(50)]
    public required string MongoDocumentId { get; set; }
    
    /// <summary>
    /// Current version number of the diagnosis (starts at 1, increments for each modification)
    /// </summary>
    public int CurrentVersion { get; set; } = 1;
    
    /// <summary>
    /// Current status of the diagnosis session
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = "Active"; // Active, Completed, Reviewed
    
    /// <summary>
    /// HIPAA compliance flag - indicates if PHI has been properly handled
    /// </summary>
    public bool IsHipaaCompliant { get; set; } = true;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation
    public ICollection<DiagnosisVersion> Versions { get; set; } = new List<DiagnosisVersion>();
}

/// <summary>
/// Represents a version of a diagnosis with captured images and AI suggestions
/// </summary>
[Index(nameof(DiagnosisSessionId), nameof(VersionNumber))]
public class DiagnosisVersion
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }
    
    [Required]
    public long DiagnosisSessionId { get; set; }
    
    [ForeignKey(nameof(DiagnosisSessionId))]
    public DiagnosisSession DiagnosisSession { get; set; } = null!;
    
    /// <summary>
    /// Version number (1, 2, 3, etc.)
    /// </summary>
    public int VersionNumber { get; set; }
    
    /// <summary>
    /// MongoDB ObjectId linking to version-specific data
    /// </summary>
    [Required]
    [MaxLength(50)]
    public required string MongoDocumentId { get; set; }
    
    /// <summary>
    /// Doctor's notes for this version
    /// </summary>
    [MaxLength(2000)]
    public string? DoctorNotes { get; set; }
    
    /// <summary>
    /// Number of images captured in this version
    /// </summary>
    public int ImageCount { get; set; } = 0;
    
    /// <summary>
    /// AI Model used for diagnosis suggestions (claude-3-5-sonnet-20241022, etc.)
    /// </summary>
    [MaxLength(100)]
    public string? AiModelUsed { get; set; }
    
    /// <summary>
    /// Confidence score from AI suggestions (0.0 - 1.0)
    /// </summary>
    public double? AiConfidence { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
