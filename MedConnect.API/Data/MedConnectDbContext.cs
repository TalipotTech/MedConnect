using MedConnect.API.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace MedConnect.API.Data;

public class MedConnectDbContext : DbContext
{
    public MedConnectDbContext(DbContextOptions<MedConnectDbContext> options) 
        : base(options)
    {
    }
    
    // DbSets
    public DbSet<User> Users => Set<User>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Consultation> Consultations => Set<Consultation>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<Pharmacy> Pharmacies => Set<Pharmacy>();
    public DbSet<Lab> Labs => Set<Lab>();
    public DbSet<LabResult> LabResults => Set<LabResult>();
    public DbSet<DataAccessGrant> DataAccessGrants => Set<DataAccessGrant>();
    public DbSet<DeliveryAgent> DeliveryAgents => Set<DeliveryAgent>();
    public DbSet<Delivery> Deliveries => Set<Delivery>();
    
    // New Provider-related DbSets (PRD-SuhamAI-v2.0)
    public DbSet<Provider> Providers => Set<Provider>();
    public DbSet<ProviderPatientLink> ProviderPatientLinks => Set<ProviderPatientLink>();
    public DbSet<DoctorPatientLink> DoctorPatientLinks => Set<DoctorPatientLink>();
    public DbSet<PrescriptionRef> PrescriptionRefs => Set<PrescriptionRef>();
    public DbSet<OtpVerification> OtpVerifications => Set<OtpVerification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    
    // Provider Prescription Scanning DbSets
    public DbSet<ProviderPrescription> ProviderPrescriptions => Set<ProviderPrescription>();
    public DbSet<OcrJsonDocument> JsonDocuments => Set<OcrJsonDocument>();
    
    // AI Diagnosis Session DbSets
    public DbSet<DiagnosisSession> DiagnosisSessions => Set<DiagnosisSession>();
    public DbSet<DiagnosisVersion> DiagnosisVersions => Set<DiagnosisVersion>();
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Both providers store spatial columns as "geography" (SQL Server native /
        // PostGIS geography type); the JSON-string columns differ (nvarchar(max) vs text).
        var isPostgres = Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL";
        var jsonStringColumnType = isPostgres ? "text" : "nvarchar(max)";

        if (isPostgres)
        {
            modelBuilder.HasPostgresExtension("postgis");
        }

        // User Configuration
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            
            entity.HasIndex(e => e.Phone).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
            
            entity.Property(e => e.Role)
                .HasConversion<string>()
                .HasMaxLength(20);
        });
        
        // Doctor Configuration
        modelBuilder.Entity<Doctor>(entity =>
        {
            entity.ToTable("doctors");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            
            entity.HasIndex(e => e.LicenseNumber).IsUnique();
            
            entity.HasOne(e => e.User)
                .WithOne()
                .HasForeignKey<Doctor>(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.Property(e => e.ClinicLocation)
                .HasColumnType("geography");
        });
        
        // Patient Configuration
        modelBuilder.Entity<Patient>(entity =>
        {
            entity.ToTable("patients");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            
            entity.HasIndex(e => e.Phone);
            
            entity.HasOne(e => e.User)
                .WithOne()
                .HasForeignKey<Patient>(e => e.UserId)
                .OnDelete(DeleteBehavior.SetNull);
            
            entity.Property(e => e.Location)
                .HasColumnType("geography");
        });
        
        // Consultation Configuration
        modelBuilder.Entity<Consultation>(entity =>
        {
            entity.ToTable("consultations");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            
            entity.HasIndex(e => new { e.PatientId, e.CreatedAt })
                .IsDescending(false, true);
            
            entity.HasIndex(e => new { e.DoctorId, e.CreatedAt })
                .IsDescending(false, true);
            
            entity.HasOne(e => e.Doctor)
                .WithMany(d => d.Consultations)
                .HasForeignKey(e => e.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.Patient)
                .WithMany(p => p.Consultations)
                .HasForeignKey(e => e.PatientId)
                .OnDelete(DeleteBehavior.Restrict);
            
            // SQL Server doesn't have native array types, store as JSON string with value converter
            entity.Property(e => e.SummaryTags)
                .HasColumnType(jsonStringColumnType)
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions)null),
                    v => JsonSerializer.Deserialize<string[]>(v, (JsonSerializerOptions)null) ?? Array.Empty<string>()
                );
        });
        
        // Prescription Configuration
        modelBuilder.Entity<Prescription>(entity =>
        {
            entity.ToTable("prescriptions");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.ConsultationId); // Non-unique index
            
            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(30);
            
            entity.HasOne(e => e.Consultation)
                .WithMany(c => c.Prescriptions) // Changed from WithOne to WithMany
                .HasForeignKey(e => e.ConsultationId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(e => e.SharedWithPharmacy)
                .WithMany()
                .HasForeignKey(e => e.SharedWithPharmacyId)
                .OnDelete(DeleteBehavior.SetNull);
        });
        
        // Pharmacy Configuration
        modelBuilder.Entity<Pharmacy>(entity =>
        {
            entity.ToTable("pharmacies");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            
            entity.HasOne(e => e.User)
                .WithOne()
                .HasForeignKey<Pharmacy>(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.Property(e => e.Location)
                .HasColumnType("geography");
        });
        
        // Lab Configuration
        modelBuilder.Entity<Lab>(entity =>
        {
            entity.ToTable("labs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            
            entity.HasOne(e => e.User)
                .WithOne()
                .HasForeignKey<Lab>(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.Property(e => e.Location)
                .HasColumnType("geography");
            
            // SQL Server doesn't have native array types, store as JSON string with value converter
            entity.Property(e => e.ServicesOffered)
                .HasColumnType(jsonStringColumnType)
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions)null),
                    v => JsonSerializer.Deserialize<string[]>(v, (JsonSerializerOptions)null) ?? Array.Empty<string>()
                );
        });
        
        // Lab Result Configuration
        modelBuilder.Entity<LabResult>(entity =>
        {
            entity.ToTable("lab_results");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            
            entity.HasIndex(e => new { e.PatientId, e.CreatedAt })
                .IsDescending(false, true);
            
            entity.HasOne(e => e.Patient)
                .WithMany()
                .HasForeignKey(e => e.PatientId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.Lab)
                .WithMany()
                .HasForeignKey(e => e.LabId)
                .OnDelete(DeleteBehavior.SetNull);
        });
        
        // Data Access Grant Configuration
        modelBuilder.Entity<DataAccessGrant>(entity =>
        {
            entity.ToTable("data_access_grants");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            
            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(20);
            
            entity.HasOne(e => e.Patient)
                .WithMany()
                .HasForeignKey(e => e.PatientId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(e => e.Requester)
                .WithMany()
                .HasForeignKey(e => e.RequesterId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        
        // Delivery Agent Configuration
        modelBuilder.Entity<DeliveryAgent>(entity =>
        {
            entity.ToTable("delivery_agents");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            
            entity.HasOne(e => e.User)
                .WithOne()
                .HasForeignKey<DeliveryAgent>(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.Property(e => e.CurrentLocation)
                .HasColumnType("geography");
        });
        
        // Delivery Configuration
        modelBuilder.Entity<Delivery>(entity =>
        {
            entity.ToTable("deliveries");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            
            entity.HasIndex(e => e.Status);
            
            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(20);
            
            entity.Property(e => e.PaymentStatus)
                .HasConversion<string>()
                .HasMaxLength(20);
            
            entity.Property(e => e.DeliveryFee)
                .HasPrecision(10, 2);
            
            entity.HasOne(e => e.Prescription)
                .WithMany()
                .HasForeignKey(e => e.PrescriptionId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.Pharmacy)
                .WithMany()
                .HasForeignKey(e => e.PharmacyId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.Agent)
                .WithMany()
                .HasForeignKey(e => e.AgentId)
                .OnDelete(DeleteBehavior.SetNull);
            
            entity.Property(e => e.DeliveryLocation)
                .HasColumnType("geography");
        });
        
        // Provider Configuration (PRD-SuhamAI-v2.0)
        modelBuilder.Entity<Provider>(entity =>
        {
            entity.ToTable("providers");
            entity.HasKey(e => e.Id);
            
            entity.HasOne(e => e.User)
                .WithOne()
                .HasForeignKey<Provider>(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.Property(e => e.Location)
                .HasColumnType("geography");
            
            entity.HasIndex(e => e.BusinessType);
            entity.HasIndex(e => e.VerificationStatus);
            entity.HasIndex(e => new { e.City, e.BusinessType });
        });
        
        // Provider-Patient Link Configuration
        modelBuilder.Entity<ProviderPatientLink>(entity =>
        {
            entity.ToTable("provider_patient_links");
            entity.HasKey(e => e.Id);
            
            entity.HasOne(e => e.Provider)
                .WithMany()
                .HasForeignKey(e => e.ProviderId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(e => e.Patient)
                .WithMany()
                .HasForeignKey(e => e.PatientId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasIndex(e => new { e.ProviderId, e.PatientId }).IsUnique();
        });
        
        // Doctor-Patient Link Configuration (patients a doctor registered or saved → "My Patients")
        modelBuilder.Entity<DoctorPatientLink>(entity =>
        {
            entity.ToTable("doctor_patient_links");
            entity.HasKey(e => e.Id);

            entity.HasOne(e => e.Doctor)
                .WithMany()
                .HasForeignKey(e => e.DoctorId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Patient)
                .WithMany()
                .HasForeignKey(e => e.PatientId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.DoctorId, e.PatientId }).IsUnique();
        });

        // Prescription Reference Configuration
        modelBuilder.Entity<PrescriptionRef>(entity =>
        {
            entity.ToTable("prescription_refs");
            entity.HasKey(e => e.Id);
            
            entity.HasOne(e => e.Patient)
                .WithMany()
                .HasForeignKey(e => e.PatientId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(e => e.Provider)
                .WithMany()
                .HasForeignKey(e => e.ProviderId)
                .OnDelete(DeleteBehavior.SetNull);
            
            entity.HasOne(e => e.Doctor)
                .WithMany()
                .HasForeignKey(e => e.DoctorId)
                .OnDelete(DeleteBehavior.SetNull);
            
            entity.HasIndex(e => e.PatientId);
            entity.HasIndex(e => e.ProviderId);
            entity.HasIndex(e => e.MongoDocumentId);
            entity.HasIndex(e => e.CreatedAt).IsDescending();
        });
        
        // OTP Verification Configuration
        modelBuilder.Entity<OtpVerification>(entity =>
        {
            entity.ToTable("otp_verifications");
            entity.HasKey(e => e.Id);
            
            entity.HasIndex(e => new { e.Phone, e.Purpose, e.IsUsed });
            entity.HasIndex(e => e.ExpiresAt);
        });
        
        // Audit Log Configuration
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("audit_logs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => new { e.EntityType, e.EntityId });
            entity.HasIndex(e => e.CreatedAt).IsDescending();
        });
    }
    
    // Audit tracking
    public override int SaveChanges()
    {
        UpdateTimestamps();
        return base.SaveChanges();
    }
    
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }
    
    private string ToSnakeCase(string name)
    {
        if (string.IsNullOrEmpty(name)) return name;
        
        var builder = new System.Text.StringBuilder();
        builder.Append(char.ToLower(name[0]));
        
        for (int i = 1; i < name.Length; i++)
        {
            if (char.IsUpper(name[i]))
            {
                builder.Append('_');
                builder.Append(char.ToLower(name[i]));
            }
            else
            {
                builder.Append(name[i]);
            }
        }
        
        return builder.ToString();
    }
    
    private void UpdateTimestamps()
    {
        var entries = ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Modified);
        
        foreach (var entry in entries)
        {
            if (entry.Entity is User user)
            {
                user.UpdatedAt = DateTime.UtcNow;
            }
        }
    }
}
