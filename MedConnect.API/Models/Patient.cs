using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace MedConnect.API.Models;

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
