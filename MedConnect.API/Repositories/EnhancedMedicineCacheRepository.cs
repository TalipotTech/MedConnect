using MedConnect.API.Models.MongoDB;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MedConnect.API.Repositories;

public interface IEnhancedMedicineCacheRepository
{
    Task<EnhancedMedicineCache?> GetCurrentVersionAsync(string medicineName);
    Task<List<EnhancedMedicineCache>> GetVersionHistoryAsync(string medicineName);
    Task<EnhancedMedicineCache> SaveOrUpdateAsync(string medicineName, BsonDocument data, string source, string? modelVersion = null);
    Task<bool> IsDataExpiredAsync(string medicineName);
    Task<EnhancedMedicineCache?> GetVersionByIdAsync(string versionId);
    Task<Dictionary<string, object>> CompareVersionsAsync(string versionId1, string versionId2);
}

public class EnhancedMedicineCacheRepository : IEnhancedMedicineCacheRepository
{
    private readonly IMongoCollection<EnhancedMedicineCache> _collection;
    private readonly ILogger<EnhancedMedicineCacheRepository> _logger;

    public EnhancedMedicineCacheRepository(IMongoDatabase database, ILogger<EnhancedMedicineCacheRepository> logger)
    {
        _collection = database.GetCollection<EnhancedMedicineCache>("enhanced_medicine_cache");
        _logger = logger;

        // Create indexes
        CreateIndexes();
    }

    private void CreateIndexes()
    {
        try
        {
            // Index on medicine name for fast lookup
            var medicineNameIndex = Builders<EnhancedMedicineCache>.IndexKeys
                .Ascending(x => x.MedicineName);
            _collection.Indexes.CreateOne(new CreateIndexModel<EnhancedMedicineCache>(medicineNameIndex));

            // Index on medicine name + isCurrent for finding current version
            var currentVersionIndex = Builders<EnhancedMedicineCache>.IndexKeys
                .Ascending(x => x.MedicineName)
                .Descending(x => x.IsCurrent);
            _collection.Indexes.CreateOne(new CreateIndexModel<EnhancedMedicineCache>(currentVersionIndex));

            // Index on expiresAt for cleanup queries
            var expiryIndex = Builders<EnhancedMedicineCache>.IndexKeys
                .Ascending(x => x.ExpiresAt);
            _collection.Indexes.CreateOne(new CreateIndexModel<EnhancedMedicineCache>(expiryIndex));

            _logger.LogInformation("Enhanced medicine cache indexes created");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to create indexes (may already exist)");
        }
    }

    public async Task<EnhancedMedicineCache?> GetCurrentVersionAsync(string medicineName)
    {
        var normalizedName = medicineName.ToLowerInvariant().Trim();
        
        var filter = Builders<EnhancedMedicineCache>.Filter.And(
            Builders<EnhancedMedicineCache>.Filter.Eq(x => x.MedicineName, normalizedName),
            Builders<EnhancedMedicineCache>.Filter.Eq(x => x.IsCurrent, true)
        );

        var cache = await _collection.Find(filter).FirstOrDefaultAsync();

        if (cache != null)
        {
            // Update access tracking
            var update = Builders<EnhancedMedicineCache>.Update
                .Set(x => x.LastAccessedAt, DateTime.UtcNow)
                .Inc(x => x.AccessCount, 1);

            await _collection.UpdateOneAsync(
                Builders<EnhancedMedicineCache>.Filter.Eq(x => x.Id, cache.Id),
                update
            );
        }

        return cache;
    }

    public async Task<List<EnhancedMedicineCache>> GetVersionHistoryAsync(string medicineName)
    {
        var normalizedName = medicineName.ToLowerInvariant().Trim();
        
        var filter = Builders<EnhancedMedicineCache>.Filter.Eq(x => x.MedicineName, normalizedName);
        
        return await _collection.Find(filter)
            .SortByDescending(x => x.Version)
            .ToListAsync();
    }

    public async Task<EnhancedMedicineCache> SaveOrUpdateAsync(
        string medicineName, 
        BsonDocument data, 
        string source, 
        string? modelVersion = null)
    {
        var normalizedName = medicineName.ToLowerInvariant().Trim();
        var dataHash = ComputeHash(data.ToJson());

        // Check if we have existing current version
        var existingCurrent = await GetCurrentVersionAsync(medicineName);

        // If data is identical to current version, just update access time
        if (existingCurrent != null && existingCurrent.DataHash == dataHash)
        {
            _logger.LogInformation("Data unchanged for {MedicineName}, updating access time", medicineName);
            return existingCurrent;
        }

        // Mark existing current version as old
        if (existingCurrent != null)
        {
            var updateOld = Builders<EnhancedMedicineCache>.Update
                .Set(x => x.IsCurrent, false);

            await _collection.UpdateOneAsync(
                Builders<EnhancedMedicineCache>.Filter.Eq(x => x.Id, existingCurrent.Id),
                updateOld
            );
        }

        // Create new version
        var newVersion = new EnhancedMedicineCache
        {
            MedicineName = normalizedName,
            GenericName = data.Contains("genericName") ? data["genericName"].AsString : null,
            Version = existingCurrent != null ? existingCurrent.Version + 1 : 1,
            CreatedAt = DateTime.UtcNow,
            LastAccessedAt = DateTime.UtcNow,
            AccessCount = 1,
            Data = data,
            Source = source,
            ModelVersion = modelVersion,
            DataHash = dataHash,
            IsCurrent = true,
            PreviousVersionId = existingCurrent?.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(90) // 90 days cache lifetime
        };

        await _collection.InsertOneAsync(newVersion);

        _logger.LogInformation(
            "Saved enhanced medicine data for {MedicineName} v{Version} (previous: {PreviousVersion})",
            medicineName,
            newVersion.Version,
            existingCurrent?.Version
        );

        return newVersion;
    }

    public async Task<bool> IsDataExpiredAsync(string medicineName)
    {
        var current = await GetCurrentVersionAsync(medicineName);
        
        if (current == null)
            return true; // No data = expired

        return current.ExpiresAt < DateTime.UtcNow;
    }

    public async Task<EnhancedMedicineCache?> GetVersionByIdAsync(string versionId)
    {
        return await _collection.Find(x => x.Id == versionId).FirstOrDefaultAsync();
    }

    public async Task<Dictionary<string, object>> CompareVersionsAsync(string versionId1, string versionId2)
    {
        var version1 = await GetVersionByIdAsync(versionId1);
        var version2 = await GetVersionByIdAsync(versionId2);

        if (version1 == null || version2 == null)
        {
            throw new ArgumentException("One or both versions not found");
        }

        var comparison = new Dictionary<string, object>
        {
            ["medicine"] = version1.MedicineName,
            ["version1"] = new
            {
                version = version1.Version,
                createdAt = version1.CreatedAt,
                source = version1.Source,
                hash = version1.DataHash
            },
            ["version2"] = new
            {
                version = version2.Version,
                createdAt = version2.CreatedAt,
                source = version2.Source,
                hash = version2.DataHash
            },
            ["identical"] = version1.DataHash == version2.DataHash,
            ["data1"] = version1.Data,
            ["data2"] = version2.Data
        };

        return comparison;
    }

    private string ComputeHash(string input)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(input);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }
}
