using Microsoft.EntityFrameworkCore;
using MedConnect.API.Data;
using MedConnect.API.Models;
using MongoDB.Driver;
using MongoDB.Bson;
using MedConnect.API.Services.Storage;

namespace MedConnect.API.Services;

public class PrescriptionService : IPrescriptionService
{
    private readonly MedConnectDbContext _context;
    private readonly IMongoDatabase _mongoDatabase;
    private readonly IFileStorage _storageService;
    private readonly ILogger<PrescriptionService> _logger;
    
    public PrescriptionService(
        MedConnectDbContext context,
        IMongoDatabase mongoDatabase,
        IFileStorage storageService,
        ILogger<PrescriptionService> logger)
    {
        _context = context;
        _mongoDatabase = mongoDatabase;
        _storageService = storageService;
        _logger = logger;
    }
    
    public async Task<CreatePrescriptionResponse> CreatePrescriptionAsync(CreatePrescriptionRequest request)
    {
        _logger.LogInformation("Creating prescription for Patient {PatientId}", request.PatientId);
        
        // 1. Upload image to cloud storage
        var imageUrl = await _storageService.UploadAsync(
            request.ImageBytes, 
            request.ContentType, 
            "prescriptions");
        
        // 2. Create MongoDB document first
        var mongoDoc = new PrescriptionMongoDocument
        {
            Id = ObjectId.GenerateNewId().ToString(),
            PatientId = request.PatientId,
            DoctorId = request.DoctorId,
            ConsultationId = request.ConsultationId,
            ImageUrl = imageUrl,
            ExtractedData = request.ExtractedData,
            CreatedAt = DateTime.UtcNow
        };
        
        var prescriptionsCollection = _mongoDatabase.GetCollection<PrescriptionMongoDocument>("prescriptions");
        await prescriptionsCollection.InsertOneAsync(mongoDoc);
        
        // 3. Create prescription in PostgreSQL
        var prescription = new Prescription
        {
            ConsultationId = request.ConsultationId,
            PatientId = request.PatientId,
            DoctorId = request.DoctorId,
            MongoDocumentId = mongoDoc.Id,
            Status = PrescriptionStatus.Created,
            CreatedAt = DateTime.UtcNow
        };
        
        _context.Prescriptions.Add(prescription);
        await _context.SaveChangesAsync();
        
        // 4. Update MongoDB with PostgreSQL ID
        mongoDoc.PrescriptionId = prescription.Id;
        var filter = Builders<PrescriptionMongoDocument>.Filter.Eq(d => d.Id, mongoDoc.Id);
        var update = Builders<PrescriptionMongoDocument>.Update.Set(d => d.PrescriptionId, prescription.Id);
        await prescriptionsCollection.UpdateOneAsync(filter, update);
        
        _logger.LogInformation("Prescription {Id} created successfully", prescription.Id);
        
        return new CreatePrescriptionResponse
        {
            PrescriptionId = prescription.Id,
            MongoDocumentId = mongoDoc.Id,
            ImageUrl = imageUrl,
            MedicineCount = request.ExtractedData.Medicines.Count
        };
    }
    
    public async Task<PrescriptionDetailDto?> GetPrescriptionAsync(long id)
    {
        var prescription = await _context.Prescriptions
            .Include(p => p.Consultation)
                .ThenInclude(c => c.Doctor)
            .Include(p => p.Consultation)
                .ThenInclude(c => c.Patient)
            .FirstOrDefaultAsync(p => p.Id == id);
        
        if (prescription == null)
            return null;
        
        var prescriptionsCollection = _mongoDatabase.GetCollection<PrescriptionMongoDocument>("prescriptions");
        var mongoDoc = await prescriptionsCollection
            .Find(d => d.Id == prescription.MongoDocumentId)
            .FirstOrDefaultAsync();
        
        // Generate signed URL for the image (valid for 60 minutes)
        var imageUrl = mongoDoc?.ImageUrl ?? "";
        if (!string.IsNullOrEmpty(imageUrl))
        {
            try
            {
                imageUrl = _storageService.GetPublicOrProxyUrl(imageUrl, 60);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to generate signed URL for prescription image, using original URL");
            }
        }
        
        return new PrescriptionDetailDto
        {
            Id = prescription.Id,
            ConsultationId = prescription.ConsultationId ?? 0,
            PatientId = prescription.PatientId,
            PatientName = prescription.Consultation?.Patient.FullName ?? "Unknown",
            DoctorId = prescription.DoctorId ?? 0,
            DoctorName = prescription.Consultation?.Doctor.FullName ?? "Unknown",
            ImageUrl = imageUrl,
            Status = prescription.Status.ToString(),
            CreatedAt = prescription.CreatedAt,
            ExtractedData = mongoDoc?.ExtractedData
        };
    }
    
    public async Task<List<PrescriptionSummaryDto>> GetPatientPrescriptionsAsync(long patientId)
    {
        var prescriptions = await _context.Prescriptions
            .Include(p => p.Consultation)
                .ThenInclude(c => c.Doctor)
            .Where(p => p.PatientId == patientId)
            .OrderByDescending(p => p.CreatedAt)
            .Take(50)
            .ToListAsync();
        
        var prescriptionsCollection = _mongoDatabase.GetCollection<PrescriptionMongoDocument>("prescriptions");
        var summaries = new List<PrescriptionSummaryDto>();
        
        foreach (var prescription in prescriptions)
        {
            var mongoDoc = await prescriptionsCollection
                .Find(d => d.Id == prescription.MongoDocumentId)
                .FirstOrDefaultAsync();
            
            summaries.Add(new PrescriptionSummaryDto
            {
                Id = prescription.Id,
                DoctorName = prescription.Consultation.Doctor.FullName,
                CreatedAt = prescription.CreatedAt,
                MedicineCount = mongoDoc?.ExtractedData.Medicines.Count ?? 0,
                Status = prescription.Status.ToString()
            });
        }
        
        return summaries;
    }
    
    public async Task<SharePrescriptionResponse> ShareWithPharmacyAsync(SharePrescriptionRequest request)
    {
        _logger.LogInformation("Sharing prescription {PrescriptionId} with pharmacy {PharmacyId}",
            request.PrescriptionId, request.PharmacyId);
        
        var prescription = await _context.Prescriptions.FindAsync(request.PrescriptionId);
        if (prescription == null)
        {
            throw new InvalidOperationException($"Prescription {request.PrescriptionId} not found");
        }
        
        var pharmacy = await _context.Pharmacies
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Id == request.PharmacyId);
        
        if (pharmacy == null)
        {
            throw new InvalidOperationException($"Pharmacy {request.PharmacyId} not found");
        }
        
        // Update prescription status
        prescription.SharedWithPharmacyId = request.PharmacyId;
        prescription.SharedAt = DateTime.UtcNow;
        prescription.Status = PrescriptionStatus.SharedWithPharmacy;
        
        await _context.SaveChangesAsync();
        
        _logger.LogInformation("Prescription {PrescriptionId} shared with {PharmacyName}",
            request.PrescriptionId, pharmacy.Name);
        
        return new SharePrescriptionResponse
        {
            PrescriptionId = prescription.Id,
            PharmacyId = pharmacy.Id,
            PharmacyName = pharmacy.Name,
            SharedAt = prescription.SharedAt.Value,
            DeliveryRequested = !string.IsNullOrWhiteSpace(request.DeliveryAddress)
        };
    }
}

// MongoDB document model
public class PrescriptionMongoDocument
{
    public string Id { get; set; } = string.Empty;
    public long PrescriptionId { get; set; }
    public long ConsultationId { get; set; }
    public long PatientId { get; set; }
    public long DoctorId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public PrescriptionExtractedData ExtractedData { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}
