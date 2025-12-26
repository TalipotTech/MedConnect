using MedConnect.API.Models.MongoDB;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Security.Cryptography;
using System.Text;

namespace MedConnect.API.Repositories;

public interface IBasicMedicineCacheRepository
{
    Task<BasicMedicineCache?> GetCurrentVersionAsync(string medicineName);
    Task<BasicMedicineCache> SaveOrUpdateAsync(string medicineName, BsonDocument data, string source);
    Task<bool> IsDataExpiredAsync(string medicineName);
}

public class BasicMedicineCacheRepository : IBasicMedicineCacheRepository
{
    private readonly IMongoCollection<BasicMedicineCache> _collection;
    private readonly ILogger<BasicMedicineCacheRepository> _logger;

    public BasicMedicineCacheRepository(IMongoDatabase database, ILogger<BasicMedicineCacheRepository> logger)
    {
        _collection = database.GetCollection<BasicMedicineCache>("basic_medicine_cache");
        _logger = logger;
        CreateIndexes();
    }

    private void CreateIndexes()
    {
        try
        {
            var medicineNameIndex = Builders<BasicMedicineCache>.IndexKeys
                .Ascending(x => x.MedicineName);
            _collection.Indexes.CreateOne(new CreateIndexModel<BasicMedicineCache>(medicineNameIndex));

            var currentVersionIndex = Builders<BasicMedicineCache>.IndexKeys
                .Ascending(x => x.MedicineName)
                .Descending(x => x.IsCurrent);
            _collection.Indexes.CreateOne(new CreateIndexModel<BasicMedicineCache>(currentVersionIndex));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to create indexes (may already exist)");
        }
    }

    public async Task<BasicMedicineCache?> GetCurrentVersionAsync(string medicineName)
    {
        var normalizedName = medicineName.ToLowerInvariant().Trim();
        
        var filter = Builders<BasicMedicineCache>.Filter.And(
            Builders<BasicMedicineCache>.Filter.Eq(x => x.MedicineName, normalizedName),
            Builders<BasicMedicineCache>.Filter.Eq(x => x.IsCurrent, true)
        );

        var cache = await _collection.Find(filter).FirstOrDefaultAsync();

        if (cache != null)
        {
            var update = Builders<BasicMedicineCache>.Update
                .Set(x => x.LastAccessedAt, DateTime.UtcNow)
                .Inc(x => x.AccessCount, 1);

            await _collection.UpdateOneAsync(
                Builders<BasicMedicineCache>.Filter.Eq(x => x.Id, cache.Id),
                update
            );
        }

        return cache;
    }

    public async Task<BasicMedicineCache> SaveOrUpdateAsync(string medicineName, BsonDocument data, string source)
    {
        var normalizedName = medicineName.ToLowerInvariant().Trim();
        var dataHash = ComputeHash(data.ToJson());

        var existingCurrent = await GetCurrentVersionAsync(medicineName);

        if (existingCurrent != null && existingCurrent.DataHash == dataHash)
        {
            _logger.LogInformation("Basic data unchanged for {MedicineName}", medicineName);
            return existingCurrent;
        }

        if (existingCurrent != null)
        {
            var updateOld = Builders<BasicMedicineCache>.Update
                .Set(x => x.IsCurrent, false);

            await _collection.UpdateOneAsync(
                Builders<BasicMedicineCache>.Filter.Eq(x => x.Id, existingCurrent.Id),
                updateOld
            );
        }

        var newVersion = new BasicMedicineCache
        {
            MedicineName = normalizedName,
            GenericName = data.Contains("genericName") ? data["genericName"].AsString : null,
            Version = existingCurrent != null ? existingCurrent.Version + 1 : 1,
            CreatedAt = DateTime.UtcNow,
            LastAccessedAt = DateTime.UtcNow,
            AccessCount = 1,
            Data = data,
            Source = source,
            DataHash = dataHash,
            IsCurrent = true,
            ExpiresAt = DateTime.UtcNow.AddDays(90)
        };

        await _collection.InsertOneAsync(newVersion);

        _logger.LogInformation("Cached basic medicine data for {MedicineName} v{Version}", medicineName, newVersion.Version);

        return newVersion;
    }

    public async Task<bool> IsDataExpiredAsync(string medicineName)
    {
        var current = await GetCurrentVersionAsync(medicineName);
        return current == null || current.ExpiresAt < DateTime.UtcNow;
    }

    private string ComputeHash(string input)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(input);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }
}
