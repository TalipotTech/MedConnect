using Dapper;
using Microsoft.Data.SqlClient;
using MedConnect.API.Models;
using System.Data;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO;

namespace MedConnect.API.Repositories;

/// <summary>
/// Provider repository using Dapper for high-performance database access
/// </summary>
public interface IProviderRepository
{
    Task<Provider?> GetByIdAsync(int id);
    Task<Provider?> GetByUserIdAsync(long userId);
    Task<Provider?> GetByPhoneAsync(string phone);
    Task<int> CreateAsync(Provider provider);
    Task<bool> UpdateAsync(Provider provider);
    Task<bool> DeleteAsync(int id);
    Task<List<Provider>> GetPendingVerificationAsync();
    Task<bool> UpdateVerificationStatusAsync(int id, string status, int? verifiedBy);
    Task<List<Provider>> SearchNearbyAsync(double latitude, double longitude, int radiusKm, string? businessType = null);
    Task<int> GetTodayScansCountAsync(int providerId);
    Task<int> GetTotalPatientsCountAsync(int providerId);
}

public class ProviderRepository : IProviderRepository
{
    private readonly string _connectionString;
    private readonly ILogger<ProviderRepository> _logger;

    public ProviderRepository(IConfiguration configuration, ILogger<ProviderRepository> logger)
    {
        _connectionString = configuration.GetConnectionString("SqlServer") 
            ?? throw new InvalidOperationException("SqlServer connection string not found");
        _logger = logger;
    }

    private IDbConnection CreateConnection() => new SqlConnection(_connectionString);

    public async Task<Provider?> GetByIdAsync(int id)
    {
        using var connection = CreateConnection();
        
        const string sql = @"
            SELECT 
                p.Id, p.UserId, p.BusinessName, p.BusinessType, p.LicenseNumber,
                p.GSTNumber, p.Address, p.City, p.State, p.Pincode,
                p.Location.Lat AS Latitude, p.Location.Long AS Longitude,
                p.VerificationStatus, p.VerifiedAt, p.VerifiedBy, p.DocumentUrls,
                p.IsActive, p.ServiceRadiusKm, p.DeliveryEnabled, p.CreatedAt, p.UpdatedAt
            FROM providers p
            WHERE p.Id = @Id";

        return await connection.QueryFirstOrDefaultAsync<Provider>(sql, new { Id = id });
    }

    public async Task<Provider?> GetByUserIdAsync(long userId)
    {
        using var connection = CreateConnection();
        
        const string sql = @"
            SELECT 
                p.Id, p.UserId, p.BusinessName, p.BusinessType, p.LicenseNumber,
                p.GSTNumber, p.Address, p.City, p.State, p.Pincode,
                p.Location.Lat AS Latitude, p.Location.Long AS Longitude,
                p.VerificationStatus, p.VerifiedAt, p.VerifiedBy, p.DocumentUrls,
                p.IsActive, p.ServiceRadiusKm, p.DeliveryEnabled, p.CreatedAt, p.UpdatedAt
            FROM providers p
            WHERE p.UserId = @UserId";

        return await connection.QueryFirstOrDefaultAsync<Provider>(sql, new { UserId = userId });
    }

    public async Task<Provider?> GetByPhoneAsync(string phone)
    {
        using var connection = CreateConnection();
        
        const string sql = @"
            SELECT 
                p.Id, p.UserId, p.BusinessName, p.BusinessType, p.LicenseNumber,
                p.GSTNumber, p.Address, p.City, p.State, p.Pincode,
                p.Location.Lat AS Latitude, p.Location.Long AS Longitude,
                p.VerificationStatus, p.VerifiedAt, p.VerifiedBy, p.DocumentUrls,
                p.IsActive, p.ServiceRadiusKm, p.DeliveryEnabled, p.CreatedAt, p.UpdatedAt
            FROM providers p
            INNER JOIN users u ON p.UserId = u.Id
            WHERE u.Phone = @Phone";

        return await connection.QueryFirstOrDefaultAsync<Provider>(sql, new { Phone = phone });
    }

    public async Task<int> CreateAsync(Provider provider)
    {
        using var connection = CreateConnection();
        
        const string sql = @"
            INSERT INTO providers (
                UserId, BusinessName, BusinessType, LicenseNumber, GSTNumber,
                Address, City, State, Pincode, Location, VerificationStatus,
                VerifiedAt, VerifiedBy, DocumentUrls, IsActive, ServiceRadiusKm,
                DeliveryEnabled, CreatedAt, UpdatedAt
            )
            VALUES (
                @UserId, @BusinessName, @BusinessType, @LicenseNumber, @GSTNumber,
                @Address, @City, @State, @Pincode,
                geography::Point(@Latitude, @Longitude, 4326),
                @VerificationStatus, @VerifiedAt, @VerifiedBy, @DocumentUrls,
                @IsActive, @ServiceRadiusKm, @DeliveryEnabled, @CreatedAt, @UpdatedAt
            );
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        var id = await connection.ExecuteScalarAsync<int>(sql, new
        {
            provider.UserId,
            provider.BusinessName,
            provider.BusinessType,
            provider.LicenseNumber,
            provider.GSTNumber,
            provider.Address,
            provider.City,
            provider.State,
            provider.Pincode,
            Latitude = provider.Location?.Y,
            Longitude = provider.Location?.X,
            provider.VerificationStatus,
            provider.VerifiedAt,
            provider.VerifiedBy,
            provider.DocumentUrls,
            provider.IsActive,
            provider.ServiceRadiusKm,
            provider.DeliveryEnabled,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = (DateTime?)null
        });

        _logger.LogInformation("Created provider {ProviderId} for user {UserId}", id, provider.UserId);
        return id;
    }

    public async Task<bool> UpdateAsync(Provider provider)
    {
        using var connection = CreateConnection();
        
        const string sql = @"
            UPDATE providers
            SET 
                BusinessName = @BusinessName,
                BusinessType = @BusinessType,
                LicenseNumber = @LicenseNumber,
                GSTNumber = @GSTNumber,
                Address = @Address,
                City = @City,
                State = @State,
                Pincode = @Pincode,
                Location = CASE 
                    WHEN @Latitude IS NOT NULL AND @Longitude IS NOT NULL 
                    THEN geography::Point(@Latitude, @Longitude, 4326)
                    ELSE Location
                END,
                VerificationStatus = @VerificationStatus,
                VerifiedAt = @VerifiedAt,
                VerifiedBy = @VerifiedBy,
                DocumentUrls = @DocumentUrls,
                IsActive = @IsActive,
                ServiceRadiusKm = @ServiceRadiusKm,
                DeliveryEnabled = @DeliveryEnabled,
                UpdatedAt = @UpdatedAt
            WHERE Id = @Id";

        var affected = await connection.ExecuteAsync(sql, new
        {
            provider.Id,
            provider.BusinessName,
            provider.BusinessType,
            provider.LicenseNumber,
            provider.GSTNumber,
            provider.Address,
            provider.City,
            provider.State,
            provider.Pincode,
            Latitude = provider.Location?.Y,
            Longitude = provider.Location?.X,
            provider.VerificationStatus,
            provider.VerifiedAt,
            provider.VerifiedBy,
            provider.DocumentUrls,
            provider.IsActive,
            provider.ServiceRadiusKm,
            provider.DeliveryEnabled,
            UpdatedAt = DateTime.UtcNow
        });

        return affected > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var connection = CreateConnection();
        
        const string sql = "UPDATE providers SET IsActive = 0, UpdatedAt = @UpdatedAt WHERE Id = @Id";
        
        var affected = await connection.ExecuteAsync(sql, new { Id = id, UpdatedAt = DateTime.UtcNow });
        return affected > 0;
    }

    public async Task<List<Provider>> GetPendingVerificationAsync()
    {
        using var connection = CreateConnection();
        
        const string sql = @"
            SELECT 
                p.Id, p.UserId, p.BusinessName, p.BusinessType, p.LicenseNumber,
                p.GSTNumber, p.Address, p.City, p.State, p.Pincode,
                p.Location.Lat AS Latitude, p.Location.Long AS Longitude,
                p.VerificationStatus, p.VerifiedAt, p.VerifiedBy, p.DocumentUrls,
                p.IsActive, p.ServiceRadiusKm, p.DeliveryEnabled, p.CreatedAt, p.UpdatedAt
            FROM providers p
            WHERE p.VerificationStatus = 'Pending'
            ORDER BY p.CreatedAt DESC";

        var results = await connection.QueryAsync<Provider>(sql);
        return results.ToList();
    }

    public async Task<bool> UpdateVerificationStatusAsync(int id, string status, int? verifiedBy)
    {
        using var connection = CreateConnection();
        
        const string sql = @"
            UPDATE providers
            SET 
                VerificationStatus = @Status,
                VerifiedAt = @VerifiedAt,
                VerifiedBy = @VerifiedBy,
                UpdatedAt = @UpdatedAt
            WHERE Id = @Id";

        var affected = await connection.ExecuteAsync(sql, new
        {
            Id = id,
            Status = status,
            VerifiedAt = DateTime.UtcNow,
            VerifiedBy = verifiedBy,
            UpdatedAt = DateTime.UtcNow
        });

        return affected > 0;
    }

    public async Task<List<Provider>> SearchNearbyAsync(double latitude, double longitude, int radiusKm, string? businessType = null)
    {
        using var connection = CreateConnection();
        
        var sql = @"
            SELECT 
                p.Id, p.UserId, p.BusinessName, p.BusinessType, p.LicenseNumber,
                p.GSTNumber, p.Address, p.City, p.State, p.Pincode,
                p.Location.Lat AS Latitude, p.Location.Long AS Longitude,
                p.VerificationStatus, p.VerifiedAt, p.VerifiedBy, p.DocumentUrls,
                p.IsActive, p.ServiceRadiusKm, p.DeliveryEnabled, p.CreatedAt, p.UpdatedAt,
                p.Location.STDistance(geography::Point(@Latitude, @Longitude, 4326)) / 1000.0 AS DistanceKm
            FROM providers p
            WHERE p.IsActive = 1
                AND p.VerificationStatus = 'Approved'
                AND p.Location.STDistance(geography::Point(@Latitude, @Longitude, 4326)) <= @RadiusKm * 1000";

        if (!string.IsNullOrEmpty(businessType))
        {
            sql += " AND p.BusinessType = @BusinessType";
        }

        sql += " ORDER BY DistanceKm ASC";

        var results = await connection.QueryAsync<Provider>(sql, new
        {
            Latitude = latitude,
            Longitude = longitude,
            RadiusKm = radiusKm,
            BusinessType = businessType
        });

        return results.ToList();
    }

    public async Task<int> GetTodayScansCountAsync(int providerId)
    {
        using var connection = CreateConnection();
        
        const string sql = @"
            SELECT COUNT(*)
            FROM prescription_refs pr
            WHERE pr.ProviderId = @ProviderId
                AND CAST(pr.CreatedAt AS DATE) = CAST(GETUTCDATE() AS DATE)";

        return await connection.ExecuteScalarAsync<int>(sql, new { ProviderId = providerId });
    }

    public async Task<int> GetTotalPatientsCountAsync(int providerId)
    {
        using var connection = CreateConnection();
        
        const string sql = @"
            SELECT COUNT(DISTINCT pr.PatientId)
            FROM prescription_refs pr
            WHERE pr.ProviderId = @ProviderId";

        return await connection.ExecuteScalarAsync<int>(sql, new { ProviderId = providerId });
    }
}
