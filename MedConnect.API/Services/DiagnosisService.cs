using MedConnect.API.Data;
using MedConnect.API.Models;
using MedConnect.API.Models.MongoDB;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using System.Text.Json;
using MedConnect.API.Services.Storage;

namespace MedConnect.API.Services;

/// <summary>
/// Service for managing diagnosis sessions with multiple images and AI suggestions
/// </summary>
public interface IDiagnosisService
{
    Task<(DiagnosisSession session, DiagnosisSessionDocument document)> CreateDiagnosisSessionAsync(
        long consultationId, 
        long userId);
    
    Task<(DiagnosisVersion version, DiagnosisVersionDocument document)> AddDiagnosisVersionAsync(
        long diagnosisSessionId, 
        List<byte[]> imageBytesList,
        List<string> imageContentTypes,
        string? doctorNotes,
        long userId);
    
    Task<DiagnosisSessionDocument?> GetDiagnosisSessionDocumentAsync(string mongoDocumentId);
    
    Task<List<DiagnosisVersionDocument>> GetAllVersionsAsync(long diagnosisSessionId);
    
    Task<bool> CompleteDiagnosisSessionAsync(long diagnosisSessionId, long userId);
}

public class DiagnosisService : IDiagnosisService
{
    private readonly MedConnectDbContext _context;
    private readonly IMongoDatabase _mongodb;
    private readonly IGeminiOcrService _geminiOcr;
    private readonly IGeminiApiClient _geminiClient;
    private readonly IAiDiagnosisService _aiDiagnosis;
    private readonly IFileStorage _storage;
    private readonly ILogger<DiagnosisService> _logger;

    public DiagnosisService(
        MedConnectDbContext context,
        IMongoDatabase mongodb,
        IGeminiOcrService geminiOcr,
        IGeminiApiClient geminiClient,
        IAiDiagnosisService aiDiagnosis,
        IFileStorage storage,
        ILogger<DiagnosisService> logger)
    {
        _context = context;
        _mongodb = mongodb;
        _geminiOcr = geminiOcr;
        _geminiClient = geminiClient;
        _aiDiagnosis = aiDiagnosis;
        _storage = storage;
        _logger = logger;
    }

    public async Task<(DiagnosisSession session, DiagnosisSessionDocument document)> CreateDiagnosisSessionAsync(
        long consultationId, 
        long userId)
    {
        _logger.LogInformation("Creating diagnosis session for consultation {ConsultationId}", consultationId);

        // Verify consultation exists
        var consultation = await _context.Consultations
            .Include(c => c.Patient)
            .Include(c => c.Doctor)
            .FirstOrDefaultAsync(c => c.Id == consultationId);

        if (consultation == null)
        {
            throw new InvalidOperationException($"Consultation {consultationId} not found");
        }

        // Create MongoDB document
        var document = new DiagnosisSessionDocument
        {
            ConsultationId = consultationId,
            PatientId = consultation.PatientId,
            DoctorId = consultation.DoctorId,
            CurrentVersion = 0,
            Status = "Active",
            HipaaAudit = new HipaaAuditInfo
            {
                DataEncrypted = true,
                PhiHandlingCompliant = true,
                ConsentObtained = true,
                AccessLog = new List<AccessLogEntry>
                {
                    new AccessLogEntry
                    {
                        UserId = userId,
                        UserRole = "Doctor",
                        Action = "Created diagnosis session",
                        Timestamp = DateTime.UtcNow
                    }
                }
            },
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var collection = _mongodb.GetCollection<DiagnosisSessionDocument>("diagnosis_sessions");
        await collection.InsertOneAsync(document);

        _logger.LogInformation("Diagnosis session document created in MongoDB: {MongoId}", document.Id);

        // Create SQL record
        var session = new DiagnosisSession
        {
            ConsultationId = consultationId,
            MongoDocumentId = document.Id!,
            CurrentVersion = 0,
            Status = "Active",
            IsHipaaCompliant = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.DiagnosisSessions.Add(session);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Diagnosis session created: {SessionId}", session.Id);

        return (session, document);
    }

    public async Task<(DiagnosisVersion version, DiagnosisVersionDocument document)> AddDiagnosisVersionAsync(
        long diagnosisSessionId,
        List<byte[]> imageBytesList,
        List<string> imageContentTypes,
        string? doctorNotes,
        long userId)
    {
        _logger.LogInformation("Adding new diagnosis version to session {SessionId} with {ImageCount} images", 
            diagnosisSessionId, imageBytesList.Count);

        // Get diagnosis session with patient info
        var session = await _context.DiagnosisSessions
            .Include(s => s.Consultation)
                .ThenInclude(c => c.Patient)
            .FirstOrDefaultAsync(s => s.Id == diagnosisSessionId);

        if (session == null)
        {
            throw new InvalidOperationException($"Diagnosis session {diagnosisSessionId} not found");
        }

        if (session.Status != "Active")
        {
            throw new InvalidOperationException($"Cannot add version to {session.Status} diagnosis session");
        }

        // Process all images
        var capturedImages = new List<CapturedImageData>();
        var allExtractedData = new ExtractedDiagnosisData();

        for (int i = 0; i < imageBytesList.Count; i++)
        {
            var imageBytes = imageBytesList[i];
            var contentType = imageContentTypes[i];

            _logger.LogInformation("Processing image {ImageNum}/{Total}", i + 1, imageBytesList.Count);

            // Upload to cloud storage
            var imageUrl = await _storage.UploadAsync(
                imageBytes, 
                contentType, 
                $"diagnosis/{diagnosisSessionId}/v{session.CurrentVersion + 1}");

            // Extract data with Gemini OCR
            var ocrResult = await _geminiOcr.ExtractConsultationDataAsync(imageBytes, contentType);

            // Create captured image data
            var capturedImage = new CapturedImageData
            {
                ImageUrl = imageUrl,
                ImageType = "consultation_note",
                OcrResult = new OcrExtractionResult
                {
                    RawText = JsonSerializer.Serialize(ocrResult),
                    Confidence = ocrResult.OcrConfidence ?? 0.0,
                    ModelUsed = _geminiClient.FlashModel,
                    ExtractedFields = new Dictionary<string, object>()
                },
                CapturedAt = DateTime.UtcNow
            };

            // Merge extracted data
            MergeExtractedData(allExtractedData, ocrResult);

            capturedImages.Add(capturedImage);
        }

        _logger.LogInformation("All images processed, generating AI diagnosis suggestions");

        // Generate AI diagnosis suggestions
        AiDiagnosisSuggestions? aiSuggestions = null;
        try
        {
            aiSuggestions = await _aiDiagnosis.GetDiagnosisSuggestionsAsync(
                allExtractedData, 
                capturedImages);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate AI diagnosis suggestions, continuing without AI");
        }

        // Create version document in MongoDB
        var versionNumber = session.CurrentVersion + 1;
        var versionDocument = new DiagnosisVersionDocument
        {
            DiagnosisSessionId = diagnosisSessionId,
            VersionNumber = versionNumber,
            CapturedImages = capturedImages,
            ExtractedData = allExtractedData,
            AiSuggestions = aiSuggestions,
            DoctorNotes = doctorNotes,
            CreatedAt = DateTime.UtcNow
        };

        var versionCollection = _mongodb.GetCollection<DiagnosisVersionDocument>("diagnosis_versions");
        await versionCollection.InsertOneAsync(versionDocument);

        _logger.LogInformation("Version document created in MongoDB: {MongoId}", versionDocument.Id);

        // Save OCR JSON to JsonDocs table
        var ocrJsonData = new
        {
            VersionNumber = versionNumber,
            ExtractedData = allExtractedData,
            CapturedImages = capturedImages.Select(img => new
            {
                ImageUrl = img.ImageUrl,
                OcrResult = img.OcrResult,
                CapturedAt = img.CapturedAt
            }).ToList(),
            AiSuggestions = aiSuggestions,
            DoctorNotes = doctorNotes
        };

        var jsonDoc = new OcrJsonDocument
        {
            Log = JsonSerializer.Serialize(ocrJsonData),
            JsonDocumentId = versionDocument.Id,
            DocFor = "diag",
            ConsultationId = session.ConsultationId,
            PatientName = session.Consultation?.Patient?.FullName,
            PhoneNo = session.Consultation?.Patient?.Phone,
            CreatedTime = DateTime.UtcNow
        };

        _context.JsonDocuments.Add(jsonDoc);
        _logger.LogInformation("OCR JSON saved to JsonDocs table for diagnosis version {Version}", versionNumber);

        // Create version in SQL
        var version = new DiagnosisVersion
        {
            DiagnosisSessionId = diagnosisSessionId,
            VersionNumber = versionNumber,
            MongoDocumentId = versionDocument.Id!,
            DoctorNotes = doctorNotes,
            ImageCount = capturedImages.Count,
            AiModelUsed = aiSuggestions?.ModelUsed,
            AiConfidence = aiSuggestions?.ConfidenceScore,
            CreatedAt = DateTime.UtcNow
        };

        _context.DiagnosisVersions.Add(version);

        // Update session
        session.CurrentVersion = versionNumber;
        session.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Update MongoDB session
        var sessionCollection = _mongodb.GetCollection<DiagnosisSessionDocument>("diagnosis_sessions");
        var filter = Builders<DiagnosisSessionDocument>.Filter.Eq(d => d.Id, session.MongoDocumentId);
        var update = Builders<DiagnosisSessionDocument>.Update
            .Set(d => d.CurrentVersion, versionNumber)
            .Set(d => d.UpdatedAt, DateTime.UtcNow)
            .Push(d => d.HipaaAudit.AccessLog, new AccessLogEntry
            {
                UserId = userId,
                UserRole = "Doctor",
                Action = $"Added version {versionNumber}",
                Timestamp = DateTime.UtcNow
            });

        await sessionCollection.UpdateOneAsync(filter, update);

        _logger.LogInformation("Diagnosis version {Version} added successfully to session {SessionId}", 
            versionNumber, diagnosisSessionId);

        return (version, versionDocument);
    }

    public async Task<DiagnosisSessionDocument?> GetDiagnosisSessionDocumentAsync(string mongoDocumentId)
    {
        var collection = _mongodb.GetCollection<DiagnosisSessionDocument>("diagnosis_sessions");
        var filter = Builders<DiagnosisSessionDocument>.Filter.Eq(d => d.Id, mongoDocumentId);
        return await collection.Find(filter).FirstOrDefaultAsync();
    }

    public async Task<List<DiagnosisVersionDocument>> GetAllVersionsAsync(long diagnosisSessionId)
    {
        var collection = _mongodb.GetCollection<DiagnosisVersionDocument>("diagnosis_versions");
        var filter = Builders<DiagnosisVersionDocument>.Filter.Eq(d => d.DiagnosisSessionId, diagnosisSessionId);
        var sort = Builders<DiagnosisVersionDocument>.Sort.Ascending(d => d.VersionNumber);
        
        return await collection.Find(filter).Sort(sort).ToListAsync();
    }

    public async Task<bool> CompleteDiagnosisSessionAsync(long diagnosisSessionId, long userId)
    {
        var session = await _context.DiagnosisSessions.FindAsync(diagnosisSessionId);
        if (session == null) return false;

        session.Status = "Completed";
        session.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        // Update MongoDB
        var collection = _mongodb.GetCollection<DiagnosisSessionDocument>("diagnosis_sessions");
        var filter = Builders<DiagnosisSessionDocument>.Filter.Eq(d => d.Id, session.MongoDocumentId);
        var update = Builders<DiagnosisSessionDocument>.Update
            .Set(d => d.Status, "Completed")
            .Set(d => d.UpdatedAt, DateTime.UtcNow)
            .Push(d => d.HipaaAudit.AccessLog, new AccessLogEntry
            {
                UserId = userId,
                UserRole = "Doctor",
                Action = "Completed diagnosis session",
                Timestamp = DateTime.UtcNow
            });

        await collection.UpdateOneAsync(filter, update);

        _logger.LogInformation("Diagnosis session {SessionId} marked as completed", diagnosisSessionId);
        return true;
    }

    private void MergeExtractedData(ExtractedDiagnosisData target, ConsultationExtractedData source)
    {
        // Merge symptoms
        if (source.Symptoms != null && source.Symptoms.Count > 0)
        {
            target.Symptoms.AddRange(source.Symptoms);
        }

        // Add chief complaint
        if (!string.IsNullOrWhiteSpace(source.ChiefComplaint))
        {
            target.ChiefComplaints.Add(source.ChiefComplaint);
        }

        // Add diagnosis
        if (source.Diagnosis != null && source.Diagnosis.Count > 0)
        {
            target.PreliminaryDiagnosis.AddRange(source.Diagnosis);
        }

        // Add vitals
        if (source.Vitals != null)
        {
            if (!string.IsNullOrWhiteSpace(source.Vitals.BloodPressure))
                target.Vitals["blood_pressure"] = source.Vitals.BloodPressure;
            if (!string.IsNullOrWhiteSpace(source.Vitals.Temperature))
                target.Vitals["temperature"] = source.Vitals.Temperature;
            if (!string.IsNullOrWhiteSpace(source.Vitals.Pulse))
                target.Vitals["pulse"] = source.Vitals.Pulse;
            if (!string.IsNullOrWhiteSpace(source.Vitals.Weight))
                target.Vitals["weight"] = source.Vitals.Weight;
            if (!string.IsNullOrWhiteSpace(source.Vitals.SpO2))
                target.Vitals["spo2"] = source.Vitals.SpO2;
        }

        // Add clinical notes as observations
        if (!string.IsNullOrWhiteSpace(source.ClinicalNotes))
        {
            target.Observations.Add(source.ClinicalNotes);
        }
    }
}
