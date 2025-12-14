using MedConnect.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace MedConnect.Api.Data;

public class MedConnectDbContext : DbContext
{
    public MedConnectDbContext(DbContextOptions<MedConnectDbContext> options) 
        : base(options)
    {
    }
    
    // ========================================================================
    // DB SETS
    // ========================================================================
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
    
    // ========================================================================
    // MODEL CONFIGURATION
    // ========================================================================
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Enable PostGIS extension
        modelBuilder.HasPostgresExtension("postgis");
        
        // ====================================================================
        // USER CONFIGURATION
        // ====================================================================
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).UseIdentityAlwaysColumn();
            
            entity.HasIndex(e => e.Phone).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
            
            entity.Property(e => e.Role)
                .HasConversion<string>()
                .HasMaxLength(20);
        });
        
        // ====================================================================
        // DOCTOR CONFIGURATION
        // ====================================================================
        modelBuilder.Entity<Doctor>(entity =>
        {
            entity.ToTable("doctors");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).UseIdentityAlwaysColumn();
            
            entity.HasIndex(e => e.LicenseNumber).IsUnique();
            
            entity.HasOne(e => e.User)
                .WithOne()
                .HasForeignKey<Doctor>(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            
            // PostGIS Point column
            entity.Property(e => e.ClinicLocation)
                .HasColumnType("geography(Point, 4326)");
        });
        
        // ====================================================================
        // PATIENT CONFIGURATION
        // ====================================================================
        modelBuilder.Entity<Patient>(entity =>
        {
            entity.ToTable("patients");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).UseIdentityAlwaysColumn();
            
            entity.HasIndex(e => e.Phone);
            
            entity.HasOne(e => e.User)
                .WithOne()
                .HasForeignKey<Patient>(e => e.UserId)
                .OnDelete(DeleteBehavior.SetNull);
            
            entity.Property(e => e.Location)
                .HasColumnType("geography(Point, 4326)");
        });
        
        // ====================================================================
        // CONSULTATION CONFIGURATION
        // ====================================================================
        modelBuilder.Entity<Consultation>(entity =>
        {
            entity.ToTable("consultations");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).UseIdentityAlwaysColumn();
            
            // Composite index for patient timeline queries
            entity.HasIndex(e => new { e.PatientId, e.CreatedAt })
                .IsDescending(false, true);
            
            // Composite index for doctor queries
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
            
            // PostgreSQL array column for tags
            entity.Property(e => e.SummaryTags)
                .HasColumnType("text[]");
        });
        
        // ====================================================================
        // PRESCRIPTION CONFIGURATION
        // ====================================================================
        modelBuilder.Entity<Prescription>(entity =>
        {
            entity.ToTable("prescriptions");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).UseIdentityAlwaysColumn();
            
            entity.HasIndex(e => e.Status);
            
            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(30);
            
            entity.HasOne(e => e.Consultation)
                .WithOne(c => c.Prescription)
                .HasForeignKey<Prescription>(e => e.ConsultationId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(e => e.SharedWithPharmacy)
                .WithMany()
                .HasForeignKey(e => e.SharedWithPharmacyId)
                .OnDelete(DeleteBehavior.SetNull);
        });
        
        // ====================================================================
        // PHARMACY CONFIGURATION
        // ====================================================================
        modelBuilder.Entity<Pharmacy>(entity =>
        {
            entity.ToTable("pharmacies");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).UseIdentityAlwaysColumn();
            
            entity.HasOne(e => e.User)
                .WithOne()
                .HasForeignKey<Pharmacy>(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.Property(e => e.Location)
                .HasColumnType("geography(Point, 4326)");
        });
        
        // ====================================================================
        // LAB CONFIGURATION
        // ====================================================================
        modelBuilder.Entity<Lab>(entity =>
        {
            entity.ToTable("labs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).UseIdentityAlwaysColumn();
            
            entity.HasOne(e => e.User)
                .WithOne()
                .HasForeignKey<Lab>(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.Property(e => e.Location)
                .HasColumnType("geography(Point, 4326)");
            
            entity.Property(e => e.ServicesOffered)
                .HasColumnType("text[]");
        });
        
        // ====================================================================
        // LAB RESULT CONFIGURATION
        // ====================================================================
        modelBuilder.Entity<LabResult>(entity =>
        {
            entity.ToTable("lab_results");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).UseIdentityAlwaysColumn();
            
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
        
        // ====================================================================
        // DATA ACCESS GRANT CONFIGURATION
        // ====================================================================
        modelBuilder.Entity<DataAccessGrant>(entity =>
        {
            entity.ToTable("data_access_grants");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).UseIdentityAlwaysColumn();
            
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
        
        // ====================================================================
        // DELIVERY AGENT CONFIGURATION
        // ====================================================================
        modelBuilder.Entity<DeliveryAgent>(entity =>
        {
            entity.ToTable("delivery_agents");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).UseIdentityAlwaysColumn();
            
            entity.HasOne(e => e.User)
                .WithOne()
                .HasForeignKey<DeliveryAgent>(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.Property(e => e.CurrentLocation)
                .HasColumnType("geography(Point, 4326)");
        });
        
        // ====================================================================
        // DELIVERY CONFIGURATION
        // ====================================================================
        modelBuilder.Entity<Delivery>(entity =>
        {
            entity.ToTable("deliveries");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).UseIdentityAlwaysColumn();
            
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
                .HasColumnType("geography(Point, 4326)");
        });
    }
    
    // ========================================================================
    // AUDIT TRACKING
    // ========================================================================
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
