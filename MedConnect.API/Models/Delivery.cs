using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace MedConnect.API.Models;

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
