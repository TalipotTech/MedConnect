using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MedConnect.API.Models.MongoDB;

/// <summary>
/// Cached basic medicine information
/// Stores simple pharmaceutical data to avoid repeated AI calls
/// </summary>
public class BasicMedicineCache
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("medicineName")]
    public string MedicineName { get; set; } = string.Empty;

    [BsonElement("genericName")]
    public string? GenericName { get; set; }

    [BsonElement("version")]
    public int Version { get; set; } = 1;

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("lastAccessedAt")]
    public DateTime LastAccessedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("accessCount")]
    public int AccessCount { get; set; } = 0;

    [BsonElement("data")]
    public BsonDocument Data { get; set; } = new();

    [BsonElement("source")]
    public string Source { get; set; } = string.Empty;

    [BsonElement("dataHash")]
    public string? DataHash { get; set; }

    [BsonElement("isCurrent")]
    public bool IsCurrent { get; set; } = true;

    [BsonElement("expiresAt")]
    public DateTime ExpiresAt { get; set; }
}
