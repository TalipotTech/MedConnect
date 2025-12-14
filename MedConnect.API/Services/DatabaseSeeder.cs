using MedConnect.API.Data;
using MedConnect.API.Models;
using Microsoft.EntityFrameworkCore;
using BCrypt.Net;

namespace MedConnect.API.Services;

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
            _logger.LogInformation("Seeding database with initial data using raw SQL...");

            // Insert users with ON CONFLICT to avoid duplicate errors
            await _context.Database.ExecuteSqlRawAsync(@"
                INSERT INTO users (""Phone"", ""Email"", ""PasswordHash"", ""Role"", ""IsVerified"", ""IsActive"", ""CreatedAt"")
                VALUES 
                    ('9876543210', 'doctor@medconnect.test', {0}, 'Doctor', true, true, NOW()),
                    ('9876543212', 'pharmacy@medconnect.test', {1}, 'Pharmacy', true, true, NOW())
                ON CONFLICT (""Phone"") DO NOTHING",
                BCrypt.Net.BCrypt.HashPassword("Doctor@123"),
                BCrypt.Net.BCrypt.HashPassword("Pharmacy@123")
            );

            _logger.LogInformation("✅ Users created/verified");

            // Insert doctor profile
            await _context.Database.ExecuteSqlRawAsync(@"
                INSERT INTO doctors (""UserId"", ""FullName"", ""Specialization"", ""LicenseNumber"", ""ClinicName"", ""ClinicAddress"", ""CreatedAt"")
                SELECT ""Id"", 'Dr. Kumar', 'General Physician', 'MCI-2024-12345', 'Kumar Medical Clinic', '123 MG Road, Bangalore, Karnataka', NOW()
                FROM users WHERE ""Phone"" = '9876543210'
                ON CONFLICT (""UserId"") DO NOTHING");

            _logger.LogInformation("✅ Doctor profile created");

            // Insert patient profiles (check if they exist first)
            var patientCount = await _context.Database.ExecuteSqlRawAsync(@"
                INSERT INTO patients (""Phone"", ""FullName"", ""DateOfBirth"", ""Gender"", ""EmergencyContact"", ""CreatedAt"")
                SELECT '9876543211', 'Amit Sharma', '1990-05-15'::date, 'Male', '+91-9876543299', NOW()
                WHERE NOT EXISTS (SELECT 1 FROM patients WHERE ""Phone"" = '9876543211')
                UNION ALL
                SELECT '9876543213', 'Priya Singh', '1985-08-22'::date, 'Female', '+91-9876543298', NOW()
                WHERE NOT EXISTS (SELECT 1 FROM patients WHERE ""Phone"" = '9876543213')");

            _logger.LogInformation("✅ Patient profiles created");

            // Insert pharmacy profile (check if exists first)
            await _context.Database.ExecuteSqlRawAsync(@"
                INSERT INTO pharmacies (""UserId"", ""Name"", ""Address"", ""ServiceRadiusKm"", ""DeliveryEnabled"", ""IsActive"", ""CreatedAt"")
                SELECT u.""Id"", 'MedPlus Pharmacy', '456 Brigade Road, Bangalore, Karnataka', 5, true, true, NOW()
                FROM users u 
                WHERE u.""Phone"" = '9876543212'
                AND NOT EXISTS (SELECT 1 FROM pharmacies p WHERE p.""UserId"" = u.""Id"")");

            _logger.LogInformation("✅ Pharmacy profile created");

            _logger.LogInformation("✅ Database seeding completed successfully!");
            _logger.LogInformation("Test accounts created:");
            _logger.LogInformation("  Doctor   - Phone: 9876543210, Email: doctor@medconnect.test, Password: Doctor@123");
            _logger.LogInformation("  Pharmacy - Phone: 9876543212, Email: pharmacy@medconnect.test, Password: Pharmacy@123");
            _logger.LogInformation("  Patients - Phones: 9876543211 (Amit Sharma), 9876543213 (Priya Singh)");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error seeding database");
            throw;
        }
    }
}
