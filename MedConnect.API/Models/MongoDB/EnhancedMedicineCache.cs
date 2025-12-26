using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MedConnect.API.Models.MongoDB;

/// <summary>
/// Cached enhanced medicine information with versioning
/// Stores comprehensive pharmaceutical data to avoid repeated AI calls
/// </summary>
public class EnhancedMedicineCache
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    /// <summary>
    /// Medicine name (normalized to lowercase for consistent lookup)
    /// </summary>
    [BsonElement("medicineName")]
    public string MedicineName { get; set; } = string.Empty;

    /// <summary>
    /// Generic/scientific name
    /// </summary>
    [BsonElement("genericName")]
    public string? GenericName { get; set; }

    /// <summary>
    /// Version number - increments when data is refreshed
    /// </summary>
    [BsonElement("version")]
    public int Version { get; set; } = 1;

    /// <summary>
    /// When this version was created
    /// </summary>
    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When this data was last accessed
    /// </summary>
    [BsonElement("lastAccessedAt")]
    public DateTime LastAccessedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Number of times this cached data has been accessed
    /// </summary>
    [BsonElement("accessCount")]
    public int AccessCount { get; set; } = 0;

    /// <summary>
    /// The complete enhanced medicine data as JSON
    /// Stored as BsonDocument for flexibility
    /// </summary>
    [BsonElement("data")]
    public BsonDocument Data { get; set; } = new();

    /// <summary>
    /// Source of the data (e.g., "Claude-Sonnet-4", "Claude-Opus-4")
    /// </summary>
    [BsonElement("source")]
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// Model version used to generate this data
    /// </summary>
    [BsonElement("modelVersion")]
    public string? ModelVersion { get; set; }

    /// <summary>
    /// Checksum/hash of the data for change detection
    /// </summary>
    [BsonElement("dataHash")]
    public string? DataHash { get; set; }

    /// <summary>
    /// Whether this is the current/latest version
    /// </summary>
    [BsonElement("isCurrent")]
    public bool IsCurrent { get; set; } = true;

    /// <summary>
    /// Reference to previous version ID (for version history)
    /// </summary>
    [BsonElement("previousVersionId")]
    public string? PreviousVersionId { get; set; }

    /// <summary>
    /// Notes about this version (e.g., "Updated brand pricing", "Added new interactions")
    /// </summary>
    [BsonElement("versionNotes")]
    public string? VersionNotes { get; set; }

    /// <summary>
    /// Expiry date - after this date, data should be refreshed
    /// Default: 90 days from creation
    /// </summary>
    [BsonElement("expiresAt")]
    public DateTime ExpiresAt { get; set; }
}
