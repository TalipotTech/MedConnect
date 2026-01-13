using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MedConnect.API.Models;

/// <summary>
/// Base user entity for authentication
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
    Admin,
    Doctor,
    Patient,
    Pharmacy,
    Lab,
    DeliveryAgent
}
