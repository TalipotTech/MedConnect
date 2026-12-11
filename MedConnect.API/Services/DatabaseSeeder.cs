using MedConnect.API.Data;
using MedConnect.API.Models;
using Microsoft.EntityFrameworkCore;

namespace MedConnect.API.Services;

/// <summary>
/// Development seeder. Provider-neutral (EF model only, no raw SQL) and idempotent —
/// safe to run on every startup. Seeds the five test accounts from CLAUDE.md §5 with
/// the same BCrypt hashing the app's AuthController uses, plus one standalone sample
/// patient (no user account), matching what the old T-SQL seeder created.
/// The old T-SQL seeder is archived at Migrations_SqlServer_Archive/DatabaseSeeder_TSql.cs.archived.
/// </summary>
public class DatabaseSeeder
{
    private readonly MedConnectDbContext _context;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(MedConnectDbContext context, ILogger<DatabaseSeeder> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        try
        {
            _logger.LogInformation("Seeding database with initial data (EF, provider-neutral)...");

            var admin = await EnsureUserAsync("+919900000001", "admin@medconnect.test", "AdminTest@123", UserRole.Admin);
            var doctorUser = await EnsureUserAsync("9876543210", "doctor@medconnect.test", "Doctor@123", UserRole.Doctor);
            var patientUser = await EnsureUserAsync("9876543211", "patient@medconnect.test", "Patient@123", UserRole.Patient);
            var pharmacyUser = await EnsureUserAsync("9876543212", "pharmacy@medconnect.test", "Pharmacy@123", UserRole.Pharmacy);
            var labUser = await EnsureUserAsync("+918800000001", "lab@medconnect.test", "LabTest@123", UserRole.Lab);

            if (!await _context.Doctors.AnyAsync(d => d.UserId == doctorUser.Id))
            {
                _context.Doctors.Add(new Models.Doctor
                {
                    UserId = doctorUser.Id,
                    FullName = "Dr. Kumar",
                    Specialization = "General Physician",
                    LicenseNumber = "MCI-2024-12345",
                    ClinicName = "Kumar Medical Clinic",
                    ClinicAddress = "123 MG Road, Bangalore, Karnataka"
                });
            }

            if (!await _context.Patients.AnyAsync(p => p.Phone == "9876543211"))
            {
                _context.Patients.Add(new Patient
                {
                    UserId = patientUser.Id,
                    Phone = "9876543211",
                    FullName = "Amit Sharma",
                    DateOfBirth = new DateOnly(1990, 5, 15),
                    Gender = "Male",
                    EmergencyContact = "+91-9876543299"
                });
            }

            // Standalone sample patient (no user account), as in the original seeder
            if (!await _context.Patients.AnyAsync(p => p.Phone == "9876543213"))
            {
                _context.Patients.Add(new Patient
                {
                    Phone = "9876543213",
                    FullName = "Priya Singh",
                    DateOfBirth = new DateOnly(1985, 8, 22),
                    Gender = "Female",
                    EmergencyContact = "+91-9876543298"
                });
            }

            if (!await _context.Pharmacies.AnyAsync(p => p.UserId == pharmacyUser.Id))
            {
                _context.Pharmacies.Add(new Pharmacy
                {
                    UserId = pharmacyUser.Id,
                    Name = "MedPlus Pharmacy",
                    Address = "456 Brigade Road, Bangalore, Karnataka",
                    ServiceRadiusKm = 5,
                    DeliveryEnabled = true
                });
            }

            // The old seeder also exposed the pharmacy through the provider directory.
            // ProviderCode "provider-mvp" is what the Flutter provider-scan route sends by default
            // (router.dart); without it every pharmacy scan is a 400. Backfilled onto an existing
            // row too, unless some other provider already owns the code. DECISIONS #26.
            const string MvpProviderCode = "provider-mvp";
            var mvpCodeTaken = await _context.Providers.AnyAsync(p => p.ProviderCode == MvpProviderCode && p.UserId != pharmacyUser.Id);
            var pharmacyProvider = await _context.Providers.FirstOrDefaultAsync(p => p.UserId == pharmacyUser.Id);
            if (pharmacyProvider == null)
            {
                _context.Providers.Add(new Provider
                {
                    UserId = pharmacyUser.Id,
                    BusinessName = "MedPlus Pharmacy",
                    BusinessType = "Pharmacy",
                    ProviderCode = mvpCodeTaken ? null : MvpProviderCode,
                    Address = "456 Brigade Road, Bangalore, Karnataka",
                    ServiceRadiusKm = 5,
                    DeliveryEnabled = true,
                    IsActive = true
                });
            }
            else if (pharmacyProvider.ProviderCode == null && !mvpCodeTaken)
            {
                pharmacyProvider.ProviderCode = MvpProviderCode;
            }

            if (!await _context.Labs.AnyAsync(l => l.UserId == labUser.Id))
            {
                _context.Labs.Add(new Lab
                {
                    UserId = labUser.Id,
                    Name = "City Diagnostics Lab",
                    Address = "789 Residency Road, Bangalore, Karnataka",
                    ServicesOffered = new[] { "Blood Test", "X-Ray", "MRI" }
                });
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("✅ Database seeding completed successfully!");
            _logger.LogInformation("Test accounts (see CLAUDE.md §5): Admin +919900000001, Doctor 9876543210, Patient 9876543211, Pharmacy 9876543212, Lab +918800000001");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error seeding database");
            throw;
        }
    }

    private async Task<User> EnsureUserAsync(string phone, string email, string password, UserRole role)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Phone == phone);
        if (user != null) return user;

        user = new User
        {
            Phone = phone,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = role,
            IsVerified = true,
            IsActive = true
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return user;
    }
}
