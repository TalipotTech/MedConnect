using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MedConnect.API.Models;

/// <summary>
/// A patient a doctor has registered or saved, so the patient appears in that doctor's
/// "My Patients" even before any consultation.
/// </summary>
public class DoctorPatientLink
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

    public DateTime LinkedAt { get; set; } = DateTime.UtcNow;

    /// <summary>How the link was made: "Created" (doctor registered the patient) or "Updated" (doctor saved their details).</summary>
    [Required]
    [MaxLength(20)]
    public required string LinkedBy { get; set; }
}
