using MedConnect.API.Data;
using MedConnect.API.Models;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using System.Text.Json;
using MedConnect.API.Services.Storage;

namespace MedConnect.API.Services;

public interface IConsultationService
{
    Task<(Consultation consultation, ConsultationRecord record)> CreateConsultationWithImageAsync(
        long doctorId,
        long patientId,
        byte[] imageBytes,
        string contentType);

    /// <summary>Creates one consultation from several page photos, read together.</summary>
    Task<(Consultation consultation, ConsultationRecord record)> CreateConsultationWithImagesAsync(
        long doctorId,
        long patientId,
        IReadOnlyList<(byte[] Bytes, string ContentType)> pages);
    
    Task<ConsultationRecord?> GetConsultationRecordAsync(string mongoDocumentId);
    
    Task<List<ConsultationRecord>> GetPatientConsultationRecordsAsync(long patientId, int limit = 20, int skip = 0);
}

public class ConsultationService : IConsultationService
{
    private readonly MedConnectDbContext _context;
    private readonly IMongoDatabase _mongodb;
    private readonly IGeminiOcrService _geminiOcr;
    private readonly IGeminiApiClient _geminiClient;
    private readonly IFileStorage _storage;
    private readonly ILogger<ConsultationService> _logger;
    
    public ConsultationService(
        MedConnectDbContext context,
        IMongoDatabase mongodb,
        IGeminiOcrService geminiOcr,
        IGeminiApiClient geminiClient,
        IFileStorage storage,
        ILogger<ConsultationService> logger)
    {
        _context = context;
        _mongodb = mongodb;
        _geminiOcr = geminiOcr;
        _geminiClient = geminiClient;
        _storage = storage;
        _logger = logger;
    }
    
    public Task<(Consultation consultation, ConsultationRecord record)> CreateConsultationWithImageAsync(
        long doctorId,
        long patientId,
        byte[] imageBytes,
        string contentType)
        => CreateConsultationWithImagesAsync(doctorId, patientId, new[] { (imageBytes, contentType) });

    public async Task<(Consultation consultation, ConsultationRecord record)> CreateConsultationWithImagesAsync(
        long doctorId,
        long patientId,
        IReadOnlyList<(byte[] Bytes, string ContentType)> pages)
    {
        if (pages.Count == 0) throw new InvalidOperationException("At least one page photo is required");
        _logger.LogInformation("Creating consultation for Patient {PatientId} by Doctor {DoctorId}", 
            patientId, doctorId);
        
        // Step 1: Verify patient exists
        var patient = await _context.Patients.FindAsync(patientId);
        if (patient == null)
        {
            throw new InvalidOperationException($"Patient {patientId} not found");
        }
        
        // Step 2: Verify doctor exists
        var doctor = await _context.Doctors.FindAsync(doctorId);
        if (doctor == null)
        {
            throw new InvalidOperationException($"Doctor {doctorId} not found");
        }
        
        // Step 3: Upload every page to storage
        _logger.LogInformation("Uploading {Pages} consultation page(s) to storage", pages.Count);
        var pageUrls = new List<string>();
        foreach (var (bytes, type) in pages)
            pageUrls.Add(await _storage.UploadAsync(bytes, type, "consultations"));
        var imageUrl = pageUrls[0];
        _logger.LogInformation("Pages uploaded: {Urls}", string.Join(", ", pageUrls));
        
        // Step 4: Read the pages together
        _logger.LogInformation("Processing {Pages} page(s) with OCR", pages.Count);
        var ocrResult = await _geminiOcr.ProcessConsultationPagesAsync(pages);
        
        if (ocrResult == null || !ocrResult.Success)
        {
            _logger.LogWarning("OCR processing failed for consultation image");
            throw new InvalidOperationException("Failed to process consultation image: " + ocrResult?.ErrorMessage);
        }
        
        _logger.LogInformation("OCR processing completed with confidence: {Confidence}", 
            ocrResult.ExtractedData?.OcrConfidence);
        
        // Step 5: Create consultation record in PostgreSQL
        var consultation = new Consultation
        {
            DoctorId = doctorId,
            PatientId = patientId,
            OriginalImageUrl = imageUrl,
            MongoDocumentId = "", // Will be updated after MongoDB insert
            OcrConfidence = ocrResult.ExtractedData?.OcrConfidence ?? 0.0,
            SummaryTags = ExtractSummaryTags(ocrResult.ExtractedData),
            ConsultationDate = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        
        _context.Consultations.Add(consultation);
        await _context.SaveChangesAsync();
        
        _logger.LogInformation("Consultation created in PostgreSQL: {ConsultationId}", consultation.Id);
        
        // Step 6: Create detailed record in MongoDB (optional - system continues if MongoDB fails)
        var consultationRecord = new ConsultationRecord
        {
            ConsultationId = consultation.Id,
            PatientId = patientId,
            DoctorId = doctorId,
            RawOcrText = ocrResult.RawText,
            OcrConfidence = ocrResult.ExtractedData?.OcrConfidence ?? 0.0,
            ProcessingModel = ocrResult.ModelUsed ?? _geminiClient.FlashModel,
            ProcessedAt = DateTime.UtcNow,
            ExtractedData = MapToExtractedData(ocrResult.ExtractedData),
            PageImageUrls = pageUrls,
            CreatedAt = DateTime.UtcNow
        };
        
        try
        {
            var collection = _mongodb.GetCollection<ConsultationRecord>("consultation_records");
            await collection.InsertOneAsync(consultationRecord);
            
            _logger.LogInformation("Consultation record created in MongoDB: {MongoId}", consultationRecord.Id);
            
            // Step 7: Update PostgreSQL with MongoDB reference
            consultation.MongoDocumentId = consultationRecord.Id!;
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save to MongoDB, continuing with PostgreSQL only. ConsultationId: {ConsultationId}", consultation.Id);
            // Continue without MongoDB - the essential data is in PostgreSQL
        }
        
        _logger.LogInformation("Consultation creation completed successfully: {ConsultationId}", consultation.Id);
        
        return (consultation, consultationRecord);
    }
    
    public async Task<ConsultationRecord?> GetConsultationRecordAsync(string mongoDocumentId)
    {
        try
        {
            _logger.LogDebug("Fetching MongoDB record: {MongoDocumentId}", mongoDocumentId);
            var collection = _mongodb.GetCollection<ConsultationRecord>("consultation_records");
            var filter = Builders<ConsultationRecord>.Filter.Eq(r => r.Id, mongoDocumentId);
            
            // Add timeout to prevent hanging
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var result = await collection.Find(filter).FirstOrDefaultAsync(cts.Token);
            _logger.LogDebug("Retrieved MongoDB record: {MongoDocumentId}", mongoDocumentId);
            return result;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Timeout retrieving consultation record from MongoDB: {MongoDocumentId}", mongoDocumentId);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to retrieve consultation record from MongoDB: {MongoDocumentId}", mongoDocumentId);
            return null;
        }
    }
    
    public async Task<List<ConsultationRecord>> GetPatientConsultationRecordsAsync(
        long patientId, 
        int limit = 20, 
        int skip = 0)
    {
        try
        {
            var collection = _mongodb.GetCollection<ConsultationRecord>("consultation_records");
            var filter = Builders<ConsultationRecord>.Filter.Eq(r => r.PatientId, patientId);
            var sort = Builders<ConsultationRecord>.Sort.Descending(r => r.CreatedAt);
            
            return await collection.Find(filter)
                .Sort(sort)
                .Skip(skip)
                .Limit(limit)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to retrieve consultation records from MongoDB for patient: {PatientId}", patientId);
            return new List<ConsultationRecord>();
        }
    }
    
    private string[] ExtractSummaryTags(ConsultationExtractedData? data)
    {
        if (data == null) return Array.Empty<string>();
        
        var tags = new List<string>();
        
        // Add diagnosis tags
        if (data.Diagnosis != null && data.Diagnosis.Count > 0)
        {
            tags.AddRange(data.Diagnosis.Select(d => d.ToLower().Trim()));
        }
        
        // Add symptom tags
        if (data.Symptoms != null && data.Symptoms.Count > 0)
        {
            tags.AddRange(data.Symptoms.Select(s => s.ToLower().Trim()));
        }
        
        return tags.Distinct().Take(10).ToArray();
    }
    
    private ExtractedConsultationData MapToExtractedData(ConsultationExtractedData? ocrData)
    {
        if (ocrData == null)
        {
            return new ExtractedConsultationData();
        }
        
        return new ExtractedConsultationData
        {
            DocumentType = ConsultationDocumentKind.Normalize(ocrData.DocumentType),
            ChiefComplaint = ocrData.ChiefComplaint,
            HistoryOfPresentIllness = ocrData.ClinicalNotes,
            Symptoms = MapSymptoms(ocrData.Symptoms),
            VitalSigns = MapVitals(ocrData.Vitals),
            PhysicalExamination = null,
            Diagnosis = new DiagnosisDetail
            {
                Primary = ocrData.Diagnosis?.FirstOrDefault(),
                Secondary = ocrData.Diagnosis?.Skip(1).ToList() ?? new List<string>()
            },
            ClinicalNotes = ocrData.ClinicalNotes,
            FollowUp = null,
            PatientInfo = ocrData.PatientInfo == null ? null : new DocumentPatientInfo
            {
                Name = ocrData.PatientInfo.Name,
                Age = ocrData.PatientInfo.Age,
                Gender = ocrData.PatientInfo.Gender,
                DateOfVisit = ocrData.PatientInfo.DateOfVisit
            },
            SourceDocument = ocrData.SourceDocument == null ? null : new SourceDocumentInfo
            {
                FacilityName = ocrData.SourceDocument.FacilityName,
                FacilityAddress = ocrData.SourceDocument.FacilityAddress,
                FacilityPatientId = ocrData.SourceDocument.FacilityPatientId,
                DocumentTitle = ocrData.SourceDocument.DocumentTitle,
                DocumentDate = ocrData.SourceDocument.DocumentDate,
                ReferringDoctor = ocrData.SourceDocument.ReferringDoctor,
                ReportingDoctor = ocrData.SourceDocument.ReportingDoctor
            }
        };
    }
    
    private List<SymptomDetail> MapSymptoms(List<string>? symptoms)
    {
        if (symptoms == null || symptoms.Count == 0)
            return new List<SymptomDetail>();
        
        return symptoms.Select(s => new SymptomDetail
        {
            Name = s,
            Duration = null,
            Severity = null
        }).ToList();
    }
    
    private VitalSigns? MapVitals(VitalsDto? vitals)
    {
        if (vitals == null) return null;
        
        return new VitalSigns
        {
            Temperature = ParseMeasurement(vitals.Temperature, "F"),
            BloodPressure = ParseBloodPressure(vitals.BloodPressure),
            Pulse = ParseMeasurement(vitals.Pulse, "bpm"),
            SpO2 = ParseMeasurement(vitals.SpO2, "%"),
            Weight = ParseMeasurement(vitals.Weight, "kg")
        };
    }
    
    private MeasurementValue? ParseMeasurement(string? value, string defaultUnit)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        
        // Try to extract numeric value
        var numericPart = new string(value.Where(c => char.IsDigit(c) || c == '.').ToArray());
        if (double.TryParse(numericPart, out var numValue))
        {
            return new MeasurementValue
            {
                Value = numValue,
                Unit = defaultUnit
            };
        }
        
        return null;
    }
    
    private BloodPressureValue? ParseBloodPressure(string? bp)
    {
        if (string.IsNullOrWhiteSpace(bp))
            return null;
        
        // Expected format: "120/80" or "120/80 mmHg"
        var parts = bp.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 2)
        {
            var systolicStr = new string(parts[0].Where(char.IsDigit).ToArray());
            var diastolicStr = new string(parts[1].Where(char.IsDigit).ToArray());
            
            if (int.TryParse(systolicStr, out var systolic) && 
                int.TryParse(diastolicStr, out var diastolic))
            {
                return new BloodPressureValue
                {
                    Systolic = systolic,
                    Diastolic = diastolic,
                    Unit = "mmHg"
                };
            }
        }
        
        return null;
    }
}
