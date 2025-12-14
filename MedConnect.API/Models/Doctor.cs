using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace MedConnect.API.Models;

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
    
    [MaxLength(100)]
    public string? FullName { get; set; }
    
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
