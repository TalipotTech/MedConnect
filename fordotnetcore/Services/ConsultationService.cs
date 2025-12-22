using Microsoft.EntityFrameworkCore;
using MedConnect.Api;
using MedConnect.Api.Data;
using MedConnect.Api.Models;

namespace MedConnect.Api.Services;

public class ConsultationService : IConsultationService
{
    private readonly MedConnectDbContext _context;
    private readonly IMongoDocumentService _mongoService;
    private readonly ICloudStorageService _storageService;
    private readonly ILogger<ConsultationService> _logger;
    
    public ConsultationService(
        MedConnectDbContext context,
        IMongoDocumentService mongoService,
        ICloudStorageService storageService,
        ILogger<ConsultationService> logger)
    {
        _context = context;
        _mongoService = mongoService;
        _storageService = storageService;
        _logger = logger;
    }
    
    public async Task<CreateConsultationResponse> CreateConsultationAsync(CreateConsultationRequest request)
    {
        _logger.LogInformation("Creating consultation for Doctor {DoctorId}", request.DoctorId);
        
        // 1. Find or create patient by phone
        Patient? patient = null;
        if (!string.IsNullOrWhiteSpace(request.PatientPhone))
        {
            patient = await _context.Patients
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Phone == request.PatientPhone);
            
            if (patient == null)
            {
                _logger.LogInformation("Creating new patient for phone {Phone}", request.PatientPhone);
                
                // Create user first
                var user = new User
                {
                    Phone = request.PatientPhone,
                    Role = UserRole.Patient,
                    PasswordHash = string.Empty, // Will be set when user registers
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                _context.Users.Add(user);
                await _context.SaveChangesAsync();
                
                // Create patient
                patient = new Patient
                {
                    UserId = user.Id,
                    Phone = request.PatientPhone,
                    FullName = request.ExtractedData.PatientInfo?.Name ?? "Unknown",
                    DateOfBirth = ParseDateOfBirth(request.ExtractedData.PatientInfo?.Age),
                    Gender = request.ExtractedData.PatientInfo?.Gender,
                    CreatedAt = DateTime.UtcNow
                };
                _context.Patients.Add(patient);
                await _context.SaveChangesAsync();
            }
        }
        
        if (patient == null)
        {
            throw new InvalidOperationException("Patient not found or could not be created");
        }
        
        // 2. Upload image to cloud storage
        var imageUrl = await _storageService.UploadImageAsync(
            request.ImageBytes, 
            request.ContentType, 
            "consultations");
        
        // 3. Create consultation in PostgreSQL
        var consultation = new Consultation
        {
            DoctorId = request.DoctorId,
            PatientId = patient.Id,
            OriginalImageUrl = imageUrl,
            MongoDocumentId = "", // Will be set after MongoDB insert
            OcrConfidence = request.ExtractedData.OcrConfidence,
            SummaryTags = ExtractSummaryTags(request.ExtractedData),
            ConsultationDate = ParseConsultationDate(request.ExtractedData.PatientInfo?.DateOfVisit),
            CreatedAt = DateTime.UtcNow
        };
        
        _context.Consultations.Add(consultation);
        await _context.SaveChangesAsync();
        
        // 4. Save detailed data to MongoDB
        var mongoDoc = new ConsultationDocument
        {
            ConsultationId = consultation.Id,
            PatientId = patient.Id,
            DoctorId = request.DoctorId,
            ImageUrl = imageUrl,
            ExtractedData = request.ExtractedData
        };
        
        var mongoId = await _mongoService.SaveConsultationDocumentAsync(mongoDoc);
        
        // 5. Update consultation with MongoDB ID
        consultation.MongoDocumentId = mongoId;
        await _context.SaveChangesAsync();
        
        _logger.LogInformation("Consultation {Id} created successfully", consultation.Id);
        
        return new CreateConsultationResponse
        {
            ConsultationId = consultation.Id,
            PatientId = patient.Id,
            MongoDocumentId = mongoId,
            ImageUrl = imageUrl,
            OcrConfidence = request.ExtractedData.OcrConfidence
        };
    }
    
    public async Task<ConsultationDetailDto?> GetConsultationAsync(long id)
    {
        var consultation = await _context.Consultations
            .Include(c => c.Doctor).ThenInclude(d => d.User)
            .Include(c => c.Patient).ThenInclude(p => p.User)
            .FirstOrDefaultAsync(c => c.Id == id);
        
        if (consultation == null)
            return null;
        
        var mongoDoc = await _mongoService.GetConsultationDocumentAsync(consultation.MongoDocumentId);
        
        return new ConsultationDetailDto
        {
            Id = consultation.Id,
            DoctorId = consultation.DoctorId,
            DoctorName = consultation.Doctor.FullName,
            PatientId = consultation.PatientId,
            PatientName = consultation.Patient.FullName,
            ImageUrl = consultation.OriginalImageUrl,
            MongoDocumentId = consultation.MongoDocumentId,
            OcrConfidence = consultation.OcrConfidence,
            ConsultationDate = consultation.ConsultationDate,
            ExtractedData = mongoDoc?.ExtractedData
        };
    }
    
    public async Task<List<ConsultationSummaryDto>> GetPatientConsultationsAsync(long patientId)
    {
        var consultations = await _context.Consultations
            .Include(c => c.Doctor)
            .Where(c => c.PatientId == patientId)
            .OrderByDescending(c => c.ConsultationDate)
            .Take(50)
            .ToListAsync();
        
        return consultations.Select(c => new ConsultationSummaryDto
        {
            Id = c.Id,
            DoctorName = c.Doctor.FullName,
            ConsultationDate = c.ConsultationDate,
            ChiefComplaint = c.SummaryTags.FirstOrDefault(),
            Diagnosis = c.SummaryTags.Skip(1).ToList()
        }).ToList();
    }
    
    private static string[] ExtractSummaryTags(ConsultationExtractedData data)
    {
        var tags = new List<string>();
        
        if (!string.IsNullOrWhiteSpace(data.ChiefComplaint))
            tags.Add(data.ChiefComplaint);
        
        tags.AddRange(data.Diagnosis.Take(3));
        
        return tags.ToArray();
    }
    
    private static DateTime ParseConsultationDate(string? dateStr)
    {
        if (string.IsNullOrWhiteSpace(dateStr))
            return DateTime.UtcNow;
        
        if (DateTime.TryParse(dateStr, out var date))
            return date;
        
        return DateTime.UtcNow;
    }
    
    private static DateOnly? ParseDateOfBirth(string? ageStr)
    {
        if (string.IsNullOrWhiteSpace(ageStr))
            return null;
        
        // Try to extract age number
        var ageMatch = System.Text.RegularExpressions.Regex.Match(ageStr, @"\d+");
        if (ageMatch.Success && int.TryParse(ageMatch.Value, out var age))
        {
            return DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-age));
        }
        
        return null;
    }
}
