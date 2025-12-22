using MongoDB.Driver;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MedConnect.Api.Services;

public interface IMongoDocumentService
{
    Task<string> SaveConsultationDocumentAsync(ConsultationDocument document);
    Task<ConsultationDocument?> GetConsultationDocumentAsync(string id);
    Task<string> SavePrescriptionDocumentAsync(PrescriptionDocument document);
    Task<PrescriptionDocument?> GetPrescriptionDocumentAsync(string id);
    Task<string> SaveLabResultDocumentAsync(LabResultDocument document);
    Task<LabResultDocument?> GetLabResultDocumentAsync(string id);
}

public class MongoDocumentService : IMongoDocumentService
{
    private readonly IMongoDatabase _database;
    private readonly ILogger<MongoDocumentService> _logger;
    
    private IMongoCollection<ConsultationDocument> Consultations => 
        _database.GetCollection<ConsultationDocument>("consultations");
    
    private IMongoCollection<PrescriptionDocument> Prescriptions => 
        _database.GetCollection<PrescriptionDocument>("prescriptions");
    
    private IMongoCollection<LabResultDocument> LabResults => 
        _database.GetCollection<LabResultDocument>("lab_results");
    
    public MongoDocumentService(IMongoDatabase database, ILogger<MongoDocumentService> logger)
    {
        _database = database;
        _logger = logger;
    }
    
    public async Task<string> SaveConsultationDocumentAsync(ConsultationDocument document)
    {
        document.Id = ObjectId.GenerateNewId().ToString();
        document.CreatedAt = DateTime.UtcNow;
        
        await Consultations.InsertOneAsync(document);
        
        _logger.LogInformation("Saved consultation document {Id}", document.Id);
        return document.Id;
    }
    
    public async Task<ConsultationDocument?> GetConsultationDocumentAsync(string id)
    {
        return await Consultations.Find(d => d.Id == id).FirstOrDefaultAsync();
    }
    
    public async Task<string> SavePrescriptionDocumentAsync(PrescriptionDocument document)
    {
        document.Id = ObjectId.GenerateNewId().ToString();
        document.CreatedAt = DateTime.UtcNow;
        
        await Prescriptions.InsertOneAsync(document);
        
        _logger.LogInformation("Saved prescription document {Id}", document.Id);
        return document.Id;
    }
    
    public async Task<PrescriptionDocument?> GetPrescriptionDocumentAsync(string id)
    {
        return await Prescriptions.Find(d => d.Id == id).FirstOrDefaultAsync();
    }
    
    public async Task<string> SaveLabResultDocumentAsync(LabResultDocument document)
    {
        document.Id = ObjectId.GenerateNewId().ToString();
        document.CreatedAt = DateTime.UtcNow;
        
        await LabResults.InsertOneAsync(document);
        
        _logger.LogInformation("Saved lab result document {Id}", document.Id);
        return document.Id;
    }
    
    public async Task<LabResultDocument?> GetLabResultDocumentAsync(string id)
    {
        return await LabResults.Find(d => d.Id == id).FirstOrDefaultAsync();
    }
}

// MongoDB Document Models
public class ConsultationDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;
    
    public long ConsultationId { get; set; }
    public long PatientId { get; set; }
    public long DoctorId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public ConsultationExtractedData ExtractedData { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

public class PrescriptionDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;
    
    public long PrescriptionId { get; set; }
    public long ConsultationId { get; set; }
    public long PatientId { get; set; }
    public long DoctorId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public PrescriptionExtractedData ExtractedData { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

public class LabResultDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;
    
    public long LabResultId { get; set; }
    public long PatientId { get; set; }
    public long? LabId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public LabResultExtractedData ExtractedData { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}
