using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MedConnect.API.Models;

/// <summary>
/// Prescription linked to a consultation
/// </summary>
[Index(nameof(Status))]
public class Prescription
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }
    
    /// <summary>
    /// Consultation ID - nullable for provider scans without consultation
    /// </summary>
    public long? ConsultationId { get; set; }
    
    [ForeignKey(nameof(ConsultationId))]
    public Consultation? Consultation { get; set; }
    
    [Required]
    public long PatientId { get; set; }
    
    /// <summary>
    /// Doctor ID - nullable for provider scans without doctor information initially
    /// </summary>
    public long? DoctorId { get; set; }
    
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
