using Microsoft.EntityFrameworkCore;
using MedConnect.Api;
using MedConnect.Api.Data;
using MedConnect.Api.Models;

namespace MedConnect.Api.Services;

public class PrescriptionService : IPrescriptionService
{
    private readonly MedConnectDbContext _context;
    private readonly IMongoDocumentService _mongoService;
    private readonly ICloudStorageService _storageService;
    private readonly ILogger<PrescriptionService> _logger;
    
    public PrescriptionService(
        MedConnectDbContext context,
        IMongoDocumentService mongoService,
        ICloudStorageService storageService,
        ILogger<PrescriptionService> logger)
    {
        _context = context;
        _mongoService = mongoService;
        _storageService = storageService;
        _logger = logger;
    }
    
    public async Task<CreatePrescriptionResponse> CreatePrescriptionAsync(CreatePrescriptionRequest request)
    {
        _logger.LogInformation("Creating prescription for Patient {PatientId}", request.PatientId);
        
        // 1. Upload image to cloud storage
        var imageUrl = await _storageService.UploadImageAsync(
            request.ImageBytes, 
            request.ContentType, 
            "prescriptions");
        
        // 2. Create prescription in PostgreSQL
        var prescription = new Prescription
        {
            ConsultationId = request.ConsultationId,
            PatientId = request.PatientId,
            DoctorId = request.DoctorId,
            MongoDocumentId = "", // Will be set after MongoDB insert
            Status = PrescriptionStatus.Created,
            CreatedAt = DateTime.UtcNow
        };
        
        _context.Prescriptions.Add(prescription);
        await _context.SaveChangesAsync();
        
        // 3. Save detailed data to MongoDB
        var mongoDoc = new PrescriptionDocument
        {
            PrescriptionId = prescription.Id,
            ConsultationId = request.ConsultationId,
            PatientId = request.PatientId,
            DoctorId = request.DoctorId,
            ImageUrl = imageUrl,
            ExtractedData = request.ExtractedData
        };
        
        var mongoId = await _mongoService.SavePrescriptionDocumentAsync(mongoDoc);
        
        // 4. Update prescription with MongoDB ID
        prescription.MongoDocumentId = mongoId;
        await _context.SaveChangesAsync();
        
        _logger.LogInformation("Prescription {Id} created successfully", prescription.Id);
        
        return new CreatePrescriptionResponse
        {
            PrescriptionId = prescription.Id,
            MongoDocumentId = mongoId,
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
        
        var mongoDoc = await _mongoService.GetPrescriptionDocumentAsync(prescription.MongoDocumentId);
        
        return new PrescriptionDetailDto
        {
            Id = prescription.Id,
            ConsultationId = prescription.ConsultationId,
            PatientId = prescription.PatientId,
            PatientName = prescription.Consultation.Patient.FullName,
            DoctorId = prescription.DoctorId,
            DoctorName = prescription.Consultation.Doctor.FullName,
            ImageUrl = mongoDoc?.ImageUrl ?? "",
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
        
        var summaries = new List<PrescriptionSummaryDto>();
        
        foreach (var prescription in prescriptions)
        {
            var mongoDoc = await _mongoService.GetPrescriptionDocumentAsync(prescription.MongoDocumentId);
            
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
        
        // TODO: Send notification to pharmacy
        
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
