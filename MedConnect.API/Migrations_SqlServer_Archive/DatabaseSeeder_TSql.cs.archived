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

            // Insert users with existence check to avoid duplicate errors
            await _context.Database.ExecuteSqlRawAsync(@"
                IF NOT EXISTS (SELECT 1 FROM users WHERE [Phone] = '9876543210')
                    INSERT INTO users ([Phone], [Email], [PasswordHash], [Role], [IsVerified], [IsActive], [CreatedAt])
                    VALUES ('9876543210', 'doctor@medconnect.test', {0}, 'Doctor', 1, 1, GETUTCDATE())
                    
                IF NOT EXISTS (SELECT 1 FROM users WHERE [Phone] = '9876543212')
                    INSERT INTO users ([Phone], [Email], [PasswordHash], [Role], [IsVerified], [IsActive], [CreatedAt])
                    VALUES ('9876543212', 'pharmacy@medconnect.test', {1}, 'Pharmacy', 1, 1, GETUTCDATE())",
                BCrypt.Net.BCrypt.HashPassword("Doctor@123"),
                BCrypt.Net.BCrypt.HashPassword("Pharmacy@123")
            );

            _logger.LogInformation("✅ Users created/verified");

            // Insert doctor profile
            await _context.Database.ExecuteSqlRawAsync(@"
                IF NOT EXISTS (SELECT 1 FROM doctors d INNER JOIN users u ON d.[UserId] = u.[Id] WHERE u.[Phone] = '9876543210')
                BEGIN
                    INSERT INTO doctors ([UserId], [FullName], [Specialization], [LicenseNumber], [ClinicName], [ClinicAddress], [CreatedAt])
                    SELECT [Id], 'Dr. Kumar', 'General Physician', 'MCI-2024-12345', 'Kumar Medical Clinic', '123 MG Road, Bangalore, Karnataka', GETUTCDATE()
                    FROM users WHERE [Phone] = '9876543210'
                END");

            _logger.LogInformation("✅ Doctor profile created");

            // Insert patient profiles (check if they exist first)
            await _context.Database.ExecuteSqlRawAsync(@"
                IF NOT EXISTS (SELECT 1 FROM patients WHERE [Phone] = '9876543211')
                    INSERT INTO patients ([Phone], [FullName], [DateOfBirth], [Gender], [EmergencyContact], [CreatedAt])
                    VALUES ('9876543211', 'Amit Sharma', '1990-05-15', 'Male', '+91-9876543299', GETUTCDATE())
                    
                IF NOT EXISTS (SELECT 1 FROM patients WHERE [Phone] = '9876543213')
                    INSERT INTO patients ([Phone], [FullName], [DateOfBirth], [Gender], [EmergencyContact], [CreatedAt])
                    VALUES ('9876543213', 'Priya Singh', '1985-08-22', 'Female', '+91-9876543298', GETUTCDATE())");

            _logger.LogInformation("✅ Patient profiles created");

            // Insert pharmacy profile (check if exists first)
            await _context.Database.ExecuteSqlRawAsync(@"
                IF NOT EXISTS (SELECT 1 FROM providers p INNER JOIN users u ON p.[UserId] = u.[Id] WHERE u.[Phone] = '9876543212')
                BEGIN
                    INSERT INTO providers ([UserId], [BusinessName],[BusinessType], [Address], [ServiceRadiusKm], [DeliveryEnabled], [IsActive], [CreatedAt])
                    SELECT u.[Id], 'MedPlus Pharmacy', 'Pharmacy', '456 Brigade Road, Bangalore, Karnataka', 5, 1, 1, GETUTCDATE()
                    FROM users u 
                    WHERE u.[Phone] = '9876543212'
                END");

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
