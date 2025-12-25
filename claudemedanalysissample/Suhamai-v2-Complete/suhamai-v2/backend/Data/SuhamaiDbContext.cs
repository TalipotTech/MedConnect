using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Suhamai.Api.Data;

/// <summary>
/// MS SQL Server DbContext for relational data
/// </summary>
public class SuhamaiDbContext : DbContext
{
    public SuhamaiDbContext(DbContextOptions<SuhamaiDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Provider> Providers => Set<Provider>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<ProviderPatientLink> ProviderPatientLinks => Set<ProviderPatientLink>();
    public DbSet<PrescriptionRef> PrescriptionRefs => Set<PrescriptionRef>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<OtpVerification> OtpVerifications => Set<OtpVerification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.Phone).IsUnique();
            entity.HasIndex(e => e.Email);
            entity.Property(e => e.UserType).HasMaxLength(20);
        });

        // Provider
        modelBuilder.Entity<Provider>(entity =>
        {
            entity.HasOne(p => p.User)
                  .WithOne()
                  .HasForeignKey<Provider>(p => p.UserId);
            entity.HasIndex(e => e.BusinessType);
            entity.HasIndex(e => e.City);
            entity.HasIndex(e => e.VerificationStatus);
        });

        // Patient
        modelBuilder.Entity<Patient>(entity =>
        {
            entity.HasOne(p => p.User)
                  .WithOne()
                  .HasForeignKey<Patient>(p => p.UserId);
        });

        // ProviderPatientLink
        modelBuilder.Entity<ProviderPatientLink>(entity =>
        {
            entity.HasOne(l => l.Provider)
                  .WithMany(p => p.PatientLinks)
                  .HasForeignKey(l => l.ProviderId)
                  .OnDelete(DeleteBehavior.Restrict);
                  
            entity.HasOne(l => l.Patient)
                  .WithMany(p => p.ProviderLinks)
                  .HasForeignKey(l => l.PatientId)
                  .OnDelete(DeleteBehavior.Restrict);
                  
            entity.HasIndex(e => new { e.ProviderId, e.PatientId }).IsUnique();
        });

        // PrescriptionRef
        modelBuilder.Entity<PrescriptionRef>(entity =>
        {
            entity.HasIndex(e => e.MongoDocumentId);
            entity.HasIndex(e => e.PatientId);
            entity.HasIndex(e => e.ProviderId);
        });

        // AuditLog
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.CreatedAt);
        });
    }
}

// ============================================
// ENTITY MODELS
// ============================================

public class User
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Required, MaxLength(15)]
    public string Phone { get; set; } = string.Empty;
    
    [MaxLength(255)]
    public string? Email { get; set; }
    
    [MaxLength(255)]
    public string? PasswordHash { get; set; }
    
    [Required, MaxLength(20)]
    public string UserType { get; set; } = "Patient"; // Provider, Patient, Admin
    
    public bool IsActive { get; set; } = true;
    public bool IsVerified { get; set; } = false;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public class Provider
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    
    [Required, MaxLength(255)]
    public string BusinessName { get; set; } = string.Empty;
    
    [Required, MaxLength(50)]
    public string BusinessType { get; set; } = "Pharmacy"; // Pharmacy, Lab, Diagnostic, Hospital
    
    [MaxLength(100)]
    public string? LicenseNumber { get; set; }
    
    [MaxLength(20)]
    public string? GSTNumber { get; set; }
    
    [MaxLength(500)]
    public string? Address { get; set; }
    
    [MaxLength(100)]
    public string? City { get; set; }
    
    [MaxLength(100)]
    public string? State { get; set; }
    
    [MaxLength(10)]
    public string? Pincode { get; set; }
    
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    
    [MaxLength(500)]
    public string? LogoUrl { get; set; }
    
    [MaxLength(500)]
    public string? LicenseDocumentUrl { get; set; }
    
    [MaxLength(20)]
    public string VerificationStatus { get; set; } = "Pending"; // Pending, Approved, Rejected
    
    public DateTime? VerifiedAt { get; set; }
    public Guid? VerifiedBy { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public ICollection<ProviderPatientLink> PatientLinks { get; set; } = new List<ProviderPatientLink>();
}

public class Patient
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    
    [MaxLength(255)]
    public string? FullName { get; set; }
    
    public DateTime? DateOfBirth { get; set; }
    
    [MaxLength(10)]
    public string? Gender { get; set; }
    
    [MaxLength(5)]
    public string? BloodGroup { get; set; }
    
    public string? Allergies { get; set; } // JSON array
    public string? ChronicConditions { get; set; } // JSON array
    
    [MaxLength(15)]
    public string? EmergencyContact { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public ICollection<ProviderPatientLink> ProviderLinks { get; set; } = new List<ProviderPatientLink>();
}

public class ProviderPatientLink
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    
    public Guid ProviderId { get; set; }
    public Provider Provider { get; set; } = null!;
    
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    public DateTime LinkedAt { get; set; } = DateTime.UtcNow;
    
    [MaxLength(20)]
    public string LinkedBy { get; set; } = "Provider"; // Provider, Patient
}

public class PrescriptionRef
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Required, MaxLength(50)]
    public string MongoDocumentId { get; set; } = string.Empty; // MongoDB ObjectId
    
    public Guid? PatientId { get; set; }
    public Patient? Patient { get; set; }
    
    public Guid? ProviderId { get; set; }
    public Provider? Provider { get; set; }
    
    [Required, MaxLength(20)]
    public string ScannedBy { get; set; } = "Patient"; // Provider, Patient
    
    public DateTime? SharedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class AuditLog
{
    [Key]
    public long Id { get; set; }
    
    public Guid? UserId { get; set; }
    
    [MaxLength(100)]
    public string? Action { get; set; }
    
    [MaxLength(50)]
    public string? EntityType { get; set; }
    
    [MaxLength(50)]
    public string? EntityId { get; set; }
    
    public string? Details { get; set; }
    
    [MaxLength(45)]
    public string? IPAddress { get; set; }
    
    [MaxLength(500)]
    public string? UserAgent { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class OtpVerification
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Required, MaxLength(15)]
    public string Phone { get; set; } = string.Empty;
    
    [Required, MaxLength(6)]
    public string Otp { get; set; } = string.Empty;
    
    [MaxLength(20)]
    public string Purpose { get; set; } = "Registration"; // Registration, Login, Reset
    
    public DateTime ExpiresAt { get; set; }
    public bool IsUsed { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
