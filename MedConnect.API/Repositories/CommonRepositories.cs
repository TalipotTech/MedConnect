using Dapper;
using Microsoft.Data.SqlClient;
using MedConnect.API.Models;
using System.Data;

namespace MedConnect.API.Repositories;

/// <summary>
/// OTP Verification repository using Dapper
/// </summary>
public interface IOtpRepository
{
    Task<Guid> CreateAsync(OtpVerification otp);
    Task<OtpVerification?> GetValidOtpAsync(string phone, string otpCode, string purpose);
    Task<bool> MarkAsUsedAsync(Guid id);
    Task CleanupExpiredAsync();
}

public class OtpRepository : IOtpRepository
{
    private readonly string _connectionString;
    private readonly ILogger<OtpRepository> _logger;

    public OtpRepository(IConfiguration configuration, ILogger<OtpRepository> logger)
    {
        _connectionString = configuration.GetConnectionString("SqlServer") 
            ?? throw new InvalidOperationException("SqlServer connection string not found");
        _logger = logger;
    }

    private IDbConnection CreateConnection() => new SqlConnection(_connectionString);

    public async Task<Guid> CreateAsync(OtpVerification otp)
    {
        using var connection = CreateConnection();
        
        const string sql = @"
            INSERT INTO otp_verifications (Id, Phone, OtpCode, Purpose, IsUsed, ExpiresAt, CreatedAt)
            VALUES (@Id, @Phone, @OtpCode, @Purpose, @IsUsed, @ExpiresAt, @CreatedAt);
            SELECT @Id;";

        var id = Guid.NewGuid();
        
        await connection.ExecuteAsync(sql, new
        {
            Id = id,
            otp.Phone,
            otp.OtpCode,
            otp.Purpose,
            IsUsed = false,
            otp.ExpiresAt,
            CreatedAt = DateTime.UtcNow
        });

        _logger.LogInformation("Created OTP for phone {Phone}, purpose {Purpose}", otp.Phone, otp.Purpose);
        return id;
    }

    public async Task<OtpVerification?> GetValidOtpAsync(string phone, string otpCode, string purpose)
    {
        using var connection = CreateConnection();
        
        const string sql = @"
            SELECT Id, Phone, OtpCode, Purpose, IsUsed, ExpiresAt, CreatedAt
            FROM otp_verifications
            WHERE Phone = @Phone
                AND OtpCode = @OtpCode
                AND Purpose = @Purpose
                AND IsUsed = 0
                AND ExpiresAt > GETUTCDATE()
            ORDER BY CreatedAt DESC";

        return await connection.QueryFirstOrDefaultAsync<OtpVerification>(sql, new
        {
            Phone = phone,
            OtpCode = otpCode,
            Purpose = purpose
        });
    }

    public async Task<bool> MarkAsUsedAsync(Guid id)
    {
        using var connection = CreateConnection();
        
        const string sql = "UPDATE otp_verifications SET IsUsed = 1 WHERE Id = @Id";
        
        var affected = await connection.ExecuteAsync(sql, new { Id = id });
        return affected > 0;
    }

    public async Task CleanupExpiredAsync()
    {
        using var connection = CreateConnection();
        
        const string sql = @"
            DELETE FROM otp_verifications
            WHERE ExpiresAt < DATEADD(DAY, -7, GETUTCDATE())";

        var affected = await connection.ExecuteAsync(sql);
        
        if (affected > 0)
        {
            _logger.LogInformation("Cleaned up {Count} expired OTP records", affected);
        }
    }
}

/// <summary>
/// Prescription References repository using Dapper
/// </summary>
public interface IPrescriptionRefRepository
{
    Task<int> CreateAsync(PrescriptionRef prescriptionRef);
    Task<PrescriptionRef?> GetByIdAsync(int id);
    Task<List<PrescriptionRef>> GetByPatientIdAsync(long patientId, int page = 1, int pageSize = 20);
    Task<List<PrescriptionRef>> GetByProviderIdAsync(int providerId, int page = 1, int pageSize = 20);
    Task<bool> UpdateSharedAtAsync(int id);
}

public class PrescriptionRefRepository : IPrescriptionRefRepository
{
    private readonly string _connectionString;
    private readonly ILogger<PrescriptionRefRepository> _logger;

    public PrescriptionRefRepository(IConfiguration configuration, ILogger<PrescriptionRefRepository> logger)
    {
        _connectionString = configuration.GetConnectionString("SqlServer") 
            ?? throw new InvalidOperationException("SqlServer connection string not found");
        _logger = logger;
    }

    private IDbConnection CreateConnection() => new SqlConnection(_connectionString);

    public async Task<int> CreateAsync(PrescriptionRef prescriptionRef)
    {
        using var connection = CreateConnection();
        
        const string sql = @"
            INSERT INTO prescription_refs (
                MongoDocumentId, PatientId, ProviderId, DoctorId, 
                ScannedBy, SharedAt, CreatedAt
            )
            VALUES (
                @MongoDocumentId, @PatientId, @ProviderId, @DoctorId,
                @ScannedBy, @SharedAt, @CreatedAt
            );
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        var id = await connection.ExecuteScalarAsync<int>(sql, new
        {
            prescriptionRef.MongoDocumentId,
            prescriptionRef.PatientId,
            prescriptionRef.ProviderId,
            prescriptionRef.DoctorId,
            prescriptionRef.ScannedBy,
            prescriptionRef.SharedAt,
            CreatedAt = DateTime.UtcNow
        });

        _logger.LogInformation("Created prescription ref {PrescriptionRefId} for patient {PatientId}", 
            id, prescriptionRef.PatientId);
        return id;
    }

    public async Task<PrescriptionRef?> GetByIdAsync(int id)
    {
        using var connection = CreateConnection();
        
        const string sql = @"
            SELECT Id, MongoDocumentId, PatientId, ProviderId, DoctorId, 
                   ScannedBy, SharedAt, CreatedAt
            FROM prescription_refs
            WHERE Id = @Id";

        return await connection.QueryFirstOrDefaultAsync<PrescriptionRef>(sql, new { Id = id });
    }

    public async Task<List<PrescriptionRef>> GetByPatientIdAsync(long patientId, int page = 1, int pageSize = 20)
    {
        using var connection = CreateConnection();
        
        const string sql = @"
            SELECT Id, MongoDocumentId, PatientId, ProviderId, DoctorId, 
                   ScannedBy, SharedAt, CreatedAt
            FROM prescription_refs
            WHERE PatientId = @PatientId
            ORDER BY CreatedAt DESC
            OFFSET @Offset ROWS
            FETCH NEXT @PageSize ROWS ONLY";

        var results = await connection.QueryAsync<PrescriptionRef>(sql, new
        {
            PatientId = patientId,
            Offset = (page - 1) * pageSize,
            PageSize = pageSize
        });

        return results.ToList();
    }

    public async Task<List<PrescriptionRef>> GetByProviderIdAsync(int providerId, int page = 1, int pageSize = 20)
    {
        using var connection = CreateConnection();
        
        const string sql = @"
            SELECT Id, MongoDocumentId, PatientId, ProviderId, DoctorId, 
                   ScannedBy, SharedAt, CreatedAt
            FROM prescription_refs
            WHERE ProviderId = @ProviderId
            ORDER BY CreatedAt DESC
            OFFSET @Offset ROWS
            FETCH NEXT @PageSize ROWS ONLY";

        var results = await connection.QueryAsync<PrescriptionRef>(sql, new
        {
            ProviderId = providerId,
            Offset = (page - 1) * pageSize,
            PageSize = pageSize
        });

        return results.ToList();
    }

    public async Task<bool> UpdateSharedAtAsync(int id)
    {
        using var connection = CreateConnection();
        
        const string sql = @"
            UPDATE prescription_refs
            SET SharedAt = @SharedAt
            WHERE Id = @Id";

        var affected = await connection.ExecuteAsync(sql, new
        {
            Id = id,
            SharedAt = DateTime.UtcNow
        });

        return affected > 0;
    }
}

/// <summary>
/// Audit Log repository using Dapper
/// </summary>
public interface IAuditLogRepository
{
    Task LogAsync(int? userId, string action, string entityType, string entityId, 
                  string? details, string? ipAddress, string? userAgent);
}

public class AuditLogRepository : IAuditLogRepository
{
    private readonly string _connectionString;
    private readonly ILogger<AuditLogRepository> _logger;

    public AuditLogRepository(IConfiguration configuration, ILogger<AuditLogRepository> logger)
    {
        _connectionString = configuration.GetConnectionString("SqlServer") 
            ?? throw new InvalidOperationException("SqlServer connection string not found");
        _logger = logger;
    }

    private IDbConnection CreateConnection() => new SqlConnection(_connectionString);

    public async Task LogAsync(int? userId, string action, string entityType, string entityId,
                                string? details, string? ipAddress, string? userAgent)
    {
        try
        {
            using var connection = CreateConnection();
            
            const string sql = @"
                INSERT INTO audit_logs (UserId, Action, EntityType, EntityId, Details, IPAddress, UserAgent, CreatedAt)
                VALUES (@UserId, @Action, @EntityType, @EntityId, @Details, @IPAddress, @UserAgent, @CreatedAt)";

            await connection.ExecuteAsync(sql, new
            {
                UserId = userId,
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Details = details,
                IPAddress = ipAddress,
                UserAgent = userAgent,
                CreatedAt = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to log audit entry");
            // Don't throw - audit logging should not break the application
        }
    }
}
