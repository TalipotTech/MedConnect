using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace Suhamai.Api.Data.Mongo;

/// <summary>
/// MongoDB Context for document data (prescriptions, chat, etc.)
/// </summary>
public class MongoDbContext
{
    private readonly IMongoDatabase _database;

    public MongoDbContext(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("MongoDB") 
            ?? Environment.GetEnvironmentVariable("MONGODB_URI")
            ?? "mongodb://localhost:27017";
            
        var databaseName = configuration["MongoDB:DatabaseName"] ?? "suhamai";
        
        var client = new MongoClient(connectionString);
        _database = client.GetDatabase(databaseName);
        
        // Create indexes
        CreateIndexes();
    }

    public IMongoCollection<PrescriptionDocument> Prescriptions 
        => _database.GetCollection<PrescriptionDocument>("prescriptions");
    
    public IMongoCollection<ChatSession> ChatSessions 
        => _database.GetCollection<ChatSession>("chatSessions");
    
    public IMongoCollection<MedicineCache> MedicineCache 
        => _database.GetCollection<MedicineCache>("medicineCache");

    private void CreateIndexes()
    {
        // Prescriptions indexes
        var prescriptionIndexes = Prescriptions.Indexes;
        prescriptionIndexes.CreateOne(new CreateIndexModel<PrescriptionDocument>(
            Builders<PrescriptionDocument>.IndexKeys.Ascending(p => p.Source.PatientId)));
        prescriptionIndexes.CreateOne(new CreateIndexModel<PrescriptionDocument>(
            Builders<PrescriptionDocument>.IndexKeys.Ascending(p => p.Source.ProviderId)));
        prescriptionIndexes.CreateOne(new CreateIndexModel<PrescriptionDocument>(
            Builders<PrescriptionDocument>.IndexKeys.Descending(p => p.CreatedAt)));
            
        // Chat sessions index
        ChatSessions.Indexes.CreateOne(new CreateIndexModel<ChatSession>(
            Builders<ChatSession>.IndexKeys.Ascending(c => c.PrescriptionId)));
            
        // Medicine cache TTL index (expire after 7 days)
        MedicineCache.Indexes.CreateOne(new CreateIndexModel<MedicineCache>(
            Builders<MedicineCache>.IndexKeys.Ascending(m => m.CachedAt),
            new CreateIndexOptions { ExpireAfter = TimeSpan.FromDays(7) }));
    }
}

// ============================================
// PRESCRIPTION DOCUMENT
// ============================================

[BsonIgnoreExtraElements]
public class PrescriptionDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();
    
    [BsonElement("referenceId")]
    public string? ReferenceId { get; set; } // Links to SQL PrescriptionRefs.Id
    
    [BsonElement("source")]
    public PrescriptionSource Source { get; set; } = new();
    
    [BsonElement("image")]
    public ImageInfo? Image { get; set; }
    
    [BsonElement("ocrResult")]
    public OcrResult? OcrResult { get; set; }
    
    [BsonElement("medicineDetails")]
    public List<MedicineDetail> MedicineDetails { get; set; } = new();
    
    [BsonElement("chatHistory")]
    public List<ChatHistoryItem> ChatHistory { get; set; } = new();
    
    [BsonElement("shares")]
    public List<ShareRecord> Shares { get; set; } = new();
    
    [BsonElement("status")]
    public string Status { get; set; } = "active"; // active, archived
    
    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class PrescriptionSource
{
    [BsonElement("type")]
    public string Type { get; set; } = "patient"; // provider, patient
    
    [BsonElement("providerId")]
    public string? ProviderId { get; set; }
    
    [BsonElement("patientId")]
    public string? PatientId { get; set; }
    
    [BsonElement("patientPhone")]
    public string? PatientPhone { get; set; }
}

public class ImageInfo
{
    [BsonElement("url")]
    public string Url { get; set; } = string.Empty;
    
    [BsonElement("thumbnailUrl")]
    public string? ThumbnailUrl { get; set; }
    
    [BsonElement("uploadedAt")]
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}

public class OcrResult
{
    [BsonElement("model")]
    public string Model { get; set; } = "gemini-2.5-flash";
    
    [BsonElement("confidence")]
    public double Confidence { get; set; }
    
    [BsonElement("processedAt")]
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
    
    [BsonElement("extractedData")]
    public ExtractedPrescriptionData ExtractedData { get; set; } = new();
    
    [BsonElement("rawText")]
    public string? RawText { get; set; }
}

public class ExtractedPrescriptionData
{
    [BsonElement("patientName")]
    public string? PatientName { get; set; }
    
    [BsonElement("patientAge")]
    public string? PatientAge { get; set; }
    
    [BsonElement("patientGender")]
    public string? PatientGender { get; set; }
    
    [BsonElement("doctorName")]
    public string? DoctorName { get; set; }
    
    [BsonElement("doctorSpecialty")]
    public string? DoctorSpecialty { get; set; }
    
    [BsonElement("clinicName")]
    public string? ClinicName { get; set; }
    
    [BsonElement("clinicAddress")]
    public string? ClinicAddress { get; set; }
    
    [BsonElement("prescriptionDate")]
    public string? PrescriptionDate { get; set; }
    
    [BsonElement("diagnosis")]
    public string? Diagnosis { get; set; }
    
    [BsonElement("medications")]
    public List<ExtractedMedication> Medications { get; set; } = new();
    
    [BsonElement("labTests")]
    public List<string> LabTests { get; set; } = new();
    
    [BsonElement("followUp")]
    public string? FollowUp { get; set; }
}

public class ExtractedMedication
{
    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;
    
    [BsonElement("genericName")]
    public string? GenericName { get; set; }
    
    [BsonElement("strength")]
    public string? Strength { get; set; }
    
    [BsonElement("dosage")]
    public string? Dosage { get; set; }
    
    [BsonElement("frequency")]
    public string? Frequency { get; set; }
    
    [BsonElement("duration")]
    public string? Duration { get; set; }
    
    [BsonElement("timing")]
    public string? Timing { get; set; }
    
    [BsonElement("quantity")]
    public int? Quantity { get; set; }
    
    [BsonElement("instructions")]
    public string? Instructions { get; set; }
}

// ============================================
// MEDICINE DETAILS (from Claude API)
// ============================================

public class MedicineDetail
{
    [BsonElement("medicationIndex")]
    public int MedicationIndex { get; set; }
    
    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;
    
    [BsonElement("enrichedAt")]
    public DateTime EnrichedAt { get; set; } = DateTime.UtcNow;
    
    [BsonElement("info")]
    public MedicineInfo Info { get; set; } = new();
}

public class MedicineInfo
{
    [BsonElement("genericName")]
    public string? GenericName { get; set; }
    
    [BsonElement("brandNames")]
    public List<string> BrandNames { get; set; } = new();
    
    [BsonElement("category")]
    public string? Category { get; set; }
    
    [BsonElement("description")]
    public string? Description { get; set; }
    
    [BsonElement("usedFor")]
    public List<string> UsedFor { get; set; } = new();
    
    [BsonElement("dosageByAge")]
    public DosageByAge DosageByAge { get; set; } = new();
    
    [BsonElement("sideEffects")]
    public SideEffects SideEffects { get; set; } = new();
    
    [BsonElement("warnings")]
    public List<string> Warnings { get; set; } = new();
    
    [BsonElement("contraindications")]
    public List<string> Contraindications { get; set; } = new();
    
    [BsonElement("interactions")]
    public List<DrugInteraction> Interactions { get; set; } = new();
    
    [BsonElement("storage")]
    public string? Storage { get; set; }
    
    [BsonElement("pregnancy")]
    public PregnancyInfo? Pregnancy { get; set; }
}

public class DosageByAge
{
    [BsonElement("adults")]
    public DosageInfo? Adults { get; set; }
    
    [BsonElement("children_6_12")]
    public DosageInfo? Children6To12 { get; set; }
    
    [BsonElement("children_2_6")]
    public DosageInfo? Children2To6 { get; set; }
    
    [BsonElement("infants")]
    public DosageInfo? Infants { get; set; }
}

public class DosageInfo
{
    [BsonElement("regular")]
    public string? Regular { get; set; }
    
    [BsonElement("maximum")]
    public string? Maximum { get; set; }
    
    [BsonElement("notes")]
    public string? Notes { get; set; }
}

public class SideEffects
{
    [BsonElement("common")]
    public List<string> Common { get; set; } = new();
    
    [BsonElement("rare")]
    public List<string> Rare { get; set; } = new();
    
    [BsonElement("serious")]
    public List<string> Serious { get; set; } = new();
}

public class DrugInteraction
{
    [BsonElement("drug")]
    public string Drug { get; set; } = string.Empty;
    
    [BsonElement("severity")]
    public string Severity { get; set; } = "Low"; // Low, Moderate, High
    
    [BsonElement("effect")]
    public string? Effect { get; set; }
}

public class PregnancyInfo
{
    [BsonElement("category")]
    public string? Category { get; set; }
    
    [BsonElement("notes")]
    public string? Notes { get; set; }
}

// ============================================
// CHAT & SHARING
// ============================================

public class ChatHistoryItem
{
    [BsonElement("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    
    [BsonElement("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    
    [BsonElement("userType")]
    public string UserType { get; set; } = "patient"; // provider, patient
    
    [BsonElement("userId")]
    public string? UserId { get; set; }
    
    [BsonElement("messages")]
    public List<ChatMessage> Messages { get; set; } = new();
}

public class ChatMessage
{
    [BsonElement("role")]
    public string Role { get; set; } = "user"; // user, assistant, system
    
    [BsonElement("content")]
    public string Content { get; set; } = string.Empty;
    
    [BsonElement("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    
    [BsonElement("model")]
    public string? Model { get; set; }
}

public class ShareRecord
{
    [BsonElement("sharedAt")]
    public DateTime SharedAt { get; set; } = DateTime.UtcNow;
    
    [BsonElement("sharedBy")]
    public string? SharedBy { get; set; }
    
    [BsonElement("sharedWith")]
    public string? SharedWith { get; set; }
    
    [BsonElement("method")]
    public string Method { get; set; } = "in-app"; // sms, whatsapp, in-app
    
    [BsonElement("status")]
    public string Status { get; set; } = "pending"; // pending, delivered, failed
}

// ============================================
// CHAT SESSION DOCUMENT
// ============================================

[BsonIgnoreExtraElements]
public class ChatSession
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();
    
    [BsonElement("prescriptionId")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string PrescriptionId { get; set; } = string.Empty;
    
    [BsonElement("userId")]
    public string UserId { get; set; } = string.Empty;
    
    [BsonElement("userType")]
    public string UserType { get; set; } = "patient";
    
    [BsonElement("context")]
    public ChatContext Context { get; set; } = new();
    
    [BsonElement("messages")]
    public List<ChatMessage> Messages { get; set; } = new();
    
    [BsonElement("tokenUsage")]
    public TokenUsage TokenUsage { get; set; } = new();
    
    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [BsonElement("lastMessageAt")]
    public DateTime LastMessageAt { get; set; } = DateTime.UtcNow;
}

public class ChatContext
{
    [BsonElement("prescriptionSummary")]
    public string? PrescriptionSummary { get; set; }
    
    [BsonElement("medications")]
    public List<string> Medications { get; set; } = new();
    
    [BsonElement("patientInfo")]
    public string? PatientInfo { get; set; }
}

public class TokenUsage
{
    [BsonElement("total")]
    public int Total { get; set; }
    
    [BsonElement("input")]
    public int Input { get; set; }
    
    [BsonElement("output")]
    public int Output { get; set; }
}

// ============================================
// MEDICINE CACHE DOCUMENT
// ============================================

[BsonIgnoreExtraElements]
public class MedicineCache
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();
    
    [BsonElement("medicineName")]
    public string MedicineName { get; set; } = string.Empty;
    
    [BsonElement("normalizedName")]
    public string NormalizedName { get; set; } = string.Empty;
    
    [BsonElement("info")]
    public MedicineInfo Info { get; set; } = new();
    
    [BsonElement("cachedAt")]
    public DateTime CachedAt { get; set; } = DateTime.UtcNow;
}
