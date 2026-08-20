using Dapper;
using MedConnect.API.Data;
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
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly SqlDialect _dialect;
    private readonly ILogger<ProviderRepository> _logger;

    // Identifiers are double-quoted so the PascalCase column names work on both
    // SQL Server (QUOTED_IDENTIFIER ON) and PostgreSQL (which folds unquoted to lowercase).
    private readonly string _selectColumns;

    public ProviderRepository(IDbConnectionFactory connectionFactory, ILogger<ProviderRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _dialect = connectionFactory.Dialect;
        _logger = logger;

        _selectColumns = $@"
                p.""Id"", p.""UserId"", p.""BusinessName"", p.""BusinessType"", p.""LicenseNumber"",
                p.""GSTNumber"", p.""Address"", p.""City"", p.""State"", p.""Pincode"",
                {_dialect.Lat(@"p.""Location""")} AS Latitude, {_dialect.Lng(@"p.""Location""")} AS Longitude,
                p.""VerificationStatus"", p.""VerifiedAt"", p.""VerifiedBy"", p.""DocumentUrls"",
                p.""IsActive"", p.""ServiceRadiusKm"", p.""DeliveryEnabled"", p.""CreatedAt"", p.""UpdatedAt""";
    }

    private IDbConnection CreateConnection() => _connectionFactory.CreateConnection();

    public async Task<Provider?> GetByIdAsync(int id)
    {
        using var connection = CreateConnection();

        var sql = $@"
            SELECT {_selectColumns}
            FROM providers p
            WHERE p.""Id"" = @Id";

        return await connection.QueryFirstOrDefaultAsync<Provider>(sql, new { Id = id });
    }

    public async Task<Provider?> GetByUserIdAsync(long userId)
    {
        using var connection = CreateConnection();

        var sql = $@"
            SELECT {_selectColumns}
            FROM providers p
            WHERE p.""UserId"" = @UserId";

        return await connection.QueryFirstOrDefaultAsync<Provider>(sql, new { UserId = userId });
    }

    public async Task<Provider?> GetByPhoneAsync(string phone)
    {
        using var connection = CreateConnection();

        var sql = $@"
            SELECT {_selectColumns}
            FROM providers p
            INNER JOIN users u ON p.""UserId"" = u.""Id""
            WHERE u.""Phone"" = @Phone";

        return await connection.QueryFirstOrDefaultAsync<Provider>(sql, new { Phone = phone });
    }

    public async Task<int> CreateAsync(Provider provider)
    {
        using var connection = CreateConnection();

        var sql = $@"
            INSERT INTO providers (
                ""UserId"", ""BusinessName"", ""BusinessType"", ""LicenseNumber"", ""GSTNumber"",
                ""Address"", ""City"", ""State"", ""Pincode"", ""Location"", ""VerificationStatus"",
                ""VerifiedAt"", ""VerifiedBy"", ""DocumentUrls"", ""IsActive"", ""ServiceRadiusKm"",
                ""DeliveryEnabled"", ""CreatedAt"", ""UpdatedAt""
            )
            VALUES (
                @UserId, @BusinessName, @BusinessType, @LicenseNumber, @GSTNumber,
                @Address, @City, @State, @Pincode,
                {_dialect.GeographyPoint},
                @VerificationStatus, @VerifiedAt, @VerifiedBy, @DocumentUrls,
                @IsActive, @ServiceRadiusKm, @DeliveryEnabled, @CreatedAt, @UpdatedAt
            ){_dialect.ReturnInsertedId()}";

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

        var sql = $@"
            UPDATE providers
            SET
                ""BusinessName"" = @BusinessName,
                ""BusinessType"" = @BusinessType,
                ""LicenseNumber"" = @LicenseNumber,
                ""GSTNumber"" = @GSTNumber,
                ""Address"" = @Address,
                ""City"" = @City,
                ""State"" = @State,
                ""Pincode"" = @Pincode,
                ""Location"" = CASE
                    WHEN @Latitude IS NOT NULL AND @Longitude IS NOT NULL
                    THEN {_dialect.GeographyPoint}
                    ELSE ""Location""
                END,
                ""VerificationStatus"" = @VerificationStatus,
                ""VerifiedAt"" = @VerifiedAt,
                ""VerifiedBy"" = @VerifiedBy,
                ""DocumentUrls"" = @DocumentUrls,
                ""IsActive"" = @IsActive,
                ""ServiceRadiusKm"" = @ServiceRadiusKm,
                ""DeliveryEnabled"" = @DeliveryEnabled,
                ""UpdatedAt"" = @UpdatedAt
            WHERE ""Id"" = @Id";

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

        const string sql = @"UPDATE providers SET ""IsActive"" = @IsActive, ""UpdatedAt"" = @UpdatedAt WHERE ""Id"" = @Id";

        var affected = await connection.ExecuteAsync(sql, new { Id = id, IsActive = false, UpdatedAt = DateTime.UtcNow });
        return affected > 0;
    }

    public async Task<List<Provider>> GetPendingVerificationAsync()
    {
        using var connection = CreateConnection();

        var sql = $@"
            SELECT {_selectColumns}
            FROM providers p
            WHERE p.""VerificationStatus"" = 'Pending'
            ORDER BY p.""CreatedAt"" DESC";

        var results = await connection.QueryAsync<Provider>(sql);
        return results.ToList();
    }

    public async Task<bool> UpdateVerificationStatusAsync(int id, string status, int? verifiedBy)
    {
        using var connection = CreateConnection();

        const string sql = @"
            UPDATE providers
            SET
                ""VerificationStatus"" = @Status,
                ""VerifiedAt"" = @VerifiedAt,
                ""VerifiedBy"" = @VerifiedBy,
                ""UpdatedAt"" = @UpdatedAt
            WHERE ""Id"" = @Id";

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

        var sql = $@"
            SELECT {_selectColumns},
                {_dialect.DistanceMeters(@"p.""Location""")} / 1000.0 AS DistanceKm
            FROM providers p
            WHERE p.""IsActive"" = @IsActive
                AND p.""VerificationStatus"" = 'Approved'
                AND {_dialect.DistanceMeters(@"p.""Location""")} <= @RadiusKm * 1000";

        if (!string.IsNullOrEmpty(businessType))
        {
            sql += @" AND p.""BusinessType"" = @BusinessType";
        }

        sql += " ORDER BY DistanceKm ASC";

        var results = await connection.QueryAsync<Provider>(sql, new
        {
            IsActive = true,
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

        // UTC day boundary computed here instead of CAST(GETUTCDATE() AS DATE) so the SQL is portable
        var dayStartUtc = DateTime.UtcNow.Date;

        const string sql = @"
            SELECT COUNT(*)
            FROM prescription_refs pr
            WHERE pr.""ProviderId"" = @ProviderId
                AND pr.""CreatedAt"" >= @DayStartUtc
                AND pr.""CreatedAt"" < @DayEndUtc";

        return await connection.ExecuteScalarAsync<int>(sql, new
        {
            ProviderId = providerId,
            DayStartUtc = dayStartUtc,
            DayEndUtc = dayStartUtc.AddDays(1)
        });
    }

    public async Task<int> GetTotalPatientsCountAsync(int providerId)
    {
        using var connection = CreateConnection();

        const string sql = @"
            SELECT COUNT(DISTINCT pr.""PatientId"")
            FROM prescription_refs pr
            WHERE pr.""ProviderId"" = @ProviderId";

        return await connection.ExecuteScalarAsync<int>(sql, new { ProviderId = providerId });
    }
}
