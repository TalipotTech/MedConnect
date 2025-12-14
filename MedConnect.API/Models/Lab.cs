using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace MedConnect.API.Models;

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
