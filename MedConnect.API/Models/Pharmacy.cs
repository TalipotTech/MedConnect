using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using NetTopologySuite.Geometries;

namespace MedConnect.API.Models;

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
