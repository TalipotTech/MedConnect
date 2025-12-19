using MedConnect.API.Data;
using MedConnect.API.DTOs;
using MedConnect.API.Models;
using MedConnect.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using System.Security.Claims;

namespace MedConnect.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ConsultationsController : ControllerBase
{
    private readonly MedConnectDbContext _context;
    private readonly ILogger<ConsultationsController> _logger;
    private readonly IConsultationService _consultationService;
    private readonly IMongoDatabase _mongodb;
    
    public ConsultationsController(
        MedConnectDbContext context,
        ILogger<ConsultationsController> logger,
        IConsultationService consultationService,
        IMongoDatabase mongodb)
    {
        _context = context;
        _logger = logger;
        _consultationService = consultationService;
        _mongodb = mongodb;
    }
    
    /// <summary>
    /// Create a new consultation with image upload and OCR processing
    /// </summary>
    [HttpPost("upload")]
    [Authorize(Roles = "Doctor")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ConsultationDetailResponse), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> CreateConsultationWithImage(
        [FromForm] long patientId,
        [FromForm] IFormFile image)
    {
        try
        {
            // Validate image
            if (image == null || image.Length == 0)
            {
                return BadRequest(new { error = "Image file is required" });
            }
            
            // Validate content type
            var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/webp" };
            if (!allowedTypes.Contains(image.ContentType.ToLower()))
            {
                return BadRequest(new { error = "Invalid image format. Allowed: JPEG, PNG, WebP" });
            }
            
            // Validate file size (max 10MB)
            if (image.Length > 10 * 1024 * 1024)
            {
                return BadRequest(new { error = "Image size must be less than 10MB" });
            }
            
            // Get doctor ID from JWT token
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!long.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { error = "Invalid user token" });
            }
            
            // Get doctor profile ID
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);
            if (doctor == null)
            {
                return Unauthorized(new { error = "Doctor profile not found" });
            }
            
            // Read image bytes
            byte[] imageBytes;
            using (var ms = new MemoryStream())
            {
                await image.CopyToAsync(ms);
                imageBytes = ms.ToArray();
            }
            
            _logger.LogInformation("Processing consultation image upload for Patient {PatientId}, size: {Size} bytes", 
                patientId, imageBytes.Length);
            
            // Create consultation with image processing
            var (consultation, record) = await _consultationService.CreateConsultationWithImageAsync(
                doctor.Id,
                patientId,
                imageBytes,
                image.ContentType);
            
            var response = new ConsultationDetailResponse
            {
                Id = consultation.Id,
                DoctorId = consultation.DoctorId,
                PatientId = consultation.PatientId,
                OriginalImageUrl = consultation.OriginalImageUrl,
                MongoDocumentId = consultation.MongoDocumentId,
                SummaryTags = consultation.SummaryTags,
                ConfidenceScore = consultation.OcrConfidence,
                CreatedAt = consultation.CreatedAt,
                ExtractedData = record.ExtractedData
            };
            
            return CreatedAtAction(nameof(GetConsultationById), new { id = consultation.Id }, response);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Invalid operation during consultation creation");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating consultation with image");
            return StatusCode(500, new { error = "Failed to create consultation", details = ex.Message });
        }
    }
    
    /// <summary>
    /// Create a new consultation record (linked to OCR result) - Legacy endpoint
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ProducesResponseType(typeof(ConsultationResponse), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> CreateConsultation([FromBody] CreateConsultationRequest request)
    {
        try
        {
            // Get doctor ID from JWT token
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!long.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { error = "Invalid user token" });
            }
            
            // Get doctor profile ID
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);
            if (doctor == null)
            {
                return Unauthorized(new { error = "Doctor profile not found" });
            }
            
            // Verify patient exists
            var patient = await _context.Patients.FindAsync(request.PatientId);
            if (patient == null)
            {
                return NotFound(new { error = "Patient not found" });
            }
            
            var consultation = new Consultation
            {
                DoctorId = doctor.Id,
                PatientId = request.PatientId,
                OriginalImageUrl = request.OriginalImageUrl,
                MongoDocumentId = request.MongoDocumentId,
                SummaryTags = request.SummaryTags ?? Array.Empty<string>(),
                OcrConfidence = request.ConfidenceScore
            };
            
            _context.Consultations.Add(consultation);
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Consultation created: {ConsultationId} by Doctor {DoctorId} for Patient {PatientId}", 
                consultation.Id, doctor.Id, request.PatientId);
            
            var response = await MapToResponse(consultation);
            return CreatedAtAction(nameof(GetConsultationById), new { id = consultation.Id }, response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating consultation");
            return StatusCode(500, new { error = "Failed to create consultation", details = ex.Message });
        }
    }
    
    /// <summary>
    /// Get consultation by ID (basic info only)
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ConsultationResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetConsultationById(long id)
    {
        try
        {
            var consultation = await _context.Consultations
                .Include(c => c.Doctor)
                .Include(c => c.Patient)
                .FirstOrDefaultAsync(c => c.Id == id);
            
            if (consultation == null)
            {
                return NotFound(new { error = "Consultation not found" });
            }
            
            var response = await MapToResponse(consultation);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting consultation {ConsultationId}", id);
            return StatusCode(500, new { error = "Failed to get consultation" });
        }
    }
    
    /// <summary>
    /// Get consultation with full extracted data from MongoDB
    /// </summary>
    [HttpGet("{id}/details")]
    [ProducesResponseType(typeof(ConsultationDetailResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetConsultationDetails(long id)
    {
        try
        {
            var consultation = await _context.Consultations
                .Include(c => c.Doctor)
                .Include(c => c.Patient)
                .FirstOrDefaultAsync(c => c.Id == id);
            
            if (consultation == null)
            {
                return NotFound(new { error = "Consultation not found" });
            }
            
            // Get detailed data from MongoDB
            var record = await _consultationService.GetConsultationRecordAsync(consultation.MongoDocumentId);
            
            var response = new ConsultationDetailResponse
            {
                Id = consultation.Id,
                DoctorId = consultation.DoctorId,
                DoctorName = consultation.Doctor?.FullName,
                PatientId = consultation.PatientId,
                PatientName = consultation.Patient?.FullName,
                OriginalImageUrl = consultation.OriginalImageUrl,
                MongoDocumentId = consultation.MongoDocumentId,
                SummaryTags = consultation.SummaryTags,
                ConfidenceScore = consultation.OcrConfidence,
                CreatedAt = consultation.CreatedAt,
                ExtractedData = record?.ExtractedData
            };
            
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting consultation details {ConsultationId}", id);
            return StatusCode(500, new { error = "Failed to get consultation details" });
        }
    }
    
    /// <summary>
    /// List consultations with pagination and filters
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ConsultationListResponse), 200)]
    public async Task<IActionResult> ListConsultations(
        [FromQuery] long? patientId = null,
        [FromQuery] long? doctorId = null,
        [FromQuery] double? minConfidence = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        try
        {
            var query = _context.Consultations
                .Include(c => c.Doctor)
                .Include(c => c.Patient)
                .AsQueryable();
            
            // Apply filters
            if (patientId.HasValue)
                query = query.Where(c => c.PatientId == patientId.Value);
            
            if (doctorId.HasValue)
                query = query.Where(c => c.DoctorId == doctorId.Value);
            
            if (minConfidence.HasValue)
                query = query.Where(c => c.OcrConfidence >= minConfidence.Value);
            
            // Get total count
            var totalCount = await query.CountAsync();
            
            // Get paginated results
            var consultations = await query
                .OrderByDescending(c => c.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            
            var responses = new List<ConsultationResponse>();
            foreach (var consultation in consultations)
            {
                responses.Add(await MapToResponse(consultation));
            }
            
            var result = new ConsultationListResponse
            {
                TotalCount = totalCount,
                PageSize = pageSize,
                CurrentPage = page,
                Consultations = responses
            };
            
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error listing consultations");
            return StatusCode(500, new { error = "Failed to list consultations" });
        }
    }
    
    /// <summary>
    /// Search consultations by summary tags
    /// </summary>
    [HttpGet("search")]
    [ProducesResponseType(typeof(List<ConsultationResponse>), 200)]
    public async Task<IActionResult> SearchByTags([FromQuery] string tags, [FromQuery] int limit = 20)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(tags))
            {
                return BadRequest(new { error = "Tags parameter is required" });
            }
            
            var tagList = tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            
            var consultations = await _context.Consultations
                .Include(c => c.Doctor)
                .Include(c => c.Patient)
                .Where(c => c.SummaryTags.Any(t => tagList.Contains(t)))
                .OrderByDescending(c => c.CreatedAt)
                .Take(limit)
                .ToListAsync();
            
            var responses = new List<ConsultationResponse>();
            foreach (var consultation in consultations)
            {
                responses.Add(await MapToResponse(consultation));
            }
            
            return Ok(responses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching consultations by tags");
            return StatusCode(500, new { error = "Search failed" });
        }
    }
    
    /// <summary>
    /// Get consultation statistics for a doctor
    /// </summary>
    [HttpGet("stats/doctor/{doctorId}")]
    [Authorize(Roles = "Doctor,Admin")]
    [ProducesResponseType(200)]
    public async Task<IActionResult> GetDoctorStats(long doctorId)
    {
        try
        {
            var totalConsultations = await _context.Consultations
                .Where(c => c.DoctorId == doctorId)
                .CountAsync();
            
            var averageConfidence = await _context.Consultations
                .Where(c => c.DoctorId == doctorId)
                .AverageAsync(c => c.OcrConfidence) ?? 0.0;
            
            var uniquePatients = await _context.Consultations
                .Where(c => c.DoctorId == doctorId)
                .Select(c => c.PatientId)
                .Distinct()
                .CountAsync();
            
            var recentConsultations = await _context.Consultations
                .Where(c => c.DoctorId == doctorId && c.CreatedAt >= DateTime.UtcNow.AddDays(-30))
                .CountAsync();
            
            return Ok(new
            {
                doctorId,
                totalConsultations,
                averageConfidence = Math.Round(averageConfidence, 2),
                uniquePatients,
                recentConsultations
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting doctor stats for {DoctorId}", doctorId);
            return StatusCode(500, new { error = "Failed to get statistics" });
        }
    }
    
    /// <summary>
    /// Delete consultation (admin only)
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DeleteConsultation(long id)
    {
        try
        {
            var consultation = await _context.Consultations.FindAsync(id);
            
            if (consultation == null)
            {
                return NotFound(new { error = "Consultation not found" });
            }
            
            _context.Consultations.Remove(consultation);
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Consultation deleted: {ConsultationId}", id);
            
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting consultation {ConsultationId}", id);
            return StatusCode(500, new { error = "Failed to delete consultation" });
        }
    }
    
    /// <summary>
    /// Get consultation history for a patient
    /// </summary>
    [HttpGet("patient/{patientId}/history")]
    [ProducesResponseType(typeof(List<ConsultationDetailResponse>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetPatientConsultationHistory(long patientId, [FromQuery] int limit = 20, [FromQuery] int skip = 0)
    {
        try
        {
            // Check if patient exists
            var patient = await _context.Patients.FindAsync(patientId);
            if (patient == null)
            {
                return NotFound(new { error = "Patient not found" });
            }
            
            // Get consultations from PostgreSQL
            var consultations = await _context.Consultations
                .Include(c => c.Doctor)
                .Include(c => c.Patient)
                .Where(c => c.PatientId == patientId)
                .OrderByDescending(c => c.CreatedAt)
                .Skip(skip)
                .Take(limit)
                .ToListAsync();
            
            // Fetch MongoDB data for consultations that have it
            var mongoIds = consultations
                .Where(c => !string.IsNullOrEmpty(c.MongoDocumentId))
                .Select(c => c.MongoDocumentId!)
                .ToList();
            
            // Fetch all MongoDB records in parallel
            var recordTasks = mongoIds.Select(id => _consultationService.GetConsultationRecordAsync(id)).ToList();
            var records = await Task.WhenAll(recordTasks);
            
            // Create a lookup dictionary for faster access
            var recordLookup = records
                .Where(r => r != null)
                .ToDictionary(r => r!.Id, r => r!.ExtractedData);
            
            var responses = consultations.Select(consultation => new ConsultationDetailResponse
            {
                Id = consultation.Id,
                DoctorId = consultation.DoctorId,
                DoctorName = consultation.Doctor?.FullName,
                PatientId = consultation.PatientId,
                PatientName = consultation.Patient?.FullName,
                OriginalImageUrl = consultation.OriginalImageUrl,
                MongoDocumentId = consultation.MongoDocumentId ?? "",
                SummaryTags = consultation.SummaryTags,
                ConfidenceScore = consultation.OcrConfidence,
                CreatedAt = consultation.CreatedAt,
                ExtractedData = !string.IsNullOrEmpty(consultation.MongoDocumentId) && recordLookup.ContainsKey(consultation.MongoDocumentId)
                    ? recordLookup[consultation.MongoDocumentId]
                    : null
            }).ToList();
            
            _logger.LogInformation("Retrieved {Count} consultations for patient {PatientId}", responses.Count, patientId);
            return Ok(responses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting consultation history for patient {PatientId}", patientId);
            return StatusCode(500, new { error = "Failed to get consultation history" });
        }
    }
    
    /// <summary>
    /// Get extracted OCR data for a consultation
    /// </summary>
    [HttpGet("{id}/extracted-data")]
    [ProducesResponseType(typeof(ConsultationRecord), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetConsultationExtractedData(long id)
    {
        try
        {
            var consultation = await _context.Consultations.FindAsync(id);
            if (consultation == null)
            {
                return NotFound(new { error = "Consultation not found" });
            }
            
            if (string.IsNullOrEmpty(consultation.MongoDocumentId))
            {
                return NotFound(new { error = "No extracted data available for this consultation" });
            }
            
            var record = await _consultationService.GetConsultationRecordAsync(consultation.MongoDocumentId);
            if (record == null)
            {
                return NotFound(new { error = "Extracted data not found in database" });
            }
            
            _logger.LogInformation("Retrieved extracted data for consultation {ConsultationId}", id);
            return Ok(record);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting extracted data for consultation {ConsultationId}", id);
            return StatusCode(500, new { error = "Failed to get extracted data" });
        }
    }
    
    /// <summary>
    /// Get image metadata for a consultation
    /// </summary>
    [HttpGet("{id}/image-metadata")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetConsultationImageMetadata(long id)
    {
        try
        {
            var consultation = await _context.Consultations
                .Include(c => c.Doctor)
                .Include(c => c.Patient)
                .FirstOrDefaultAsync(c => c.Id == id);
            
            if (consultation == null)
            {
                return NotFound(new { error = "Consultation not found" });
            }
            
            var metadata = new
            {
                consultationId = consultation.Id,
                imageUrl = consultation.OriginalImageUrl,
                uploadedAt = consultation.CreatedAt,
                processedBy = new
                {
                    doctorId = consultation.DoctorId,
                    doctorName = consultation.Doctor?.FullName,
                    specialization = consultation.Doctor?.Specialization
                },
                patient = new
                {
                    patientId = consultation.PatientId,
                    patientName = consultation.Patient?.FullName,
                    dateOfBirth = consultation.Patient?.DateOfBirth?.ToString("yyyy-MM-dd"),
                    gender = consultation.Patient?.Gender
                },
                ocrProcessing = new
                {
                    confidenceScore = consultation.OcrConfidence,
                    summaryTags = consultation.SummaryTags,
                    mongoDocumentId = consultation.MongoDocumentId,
                    hasExtractedData = !string.IsNullOrEmpty(consultation.MongoDocumentId)
                }
            };
            
            _logger.LogInformation("Retrieved image metadata for consultation {ConsultationId}", id);
            return Ok(metadata);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting image metadata for consultation {ConsultationId}", id);
            return StatusCode(500, new { error = "Failed to get image metadata" });
        }
    }
    
    // ============================================================================
    // HELPER METHODS
    // ============================================================================
    
    private async Task<ConsultationResponse> MapToResponse(Consultation consultation)
    {
        // Load related entities if not already loaded
        if (consultation.Doctor == null)
        {
            await _context.Entry(consultation).Reference(c => c.Doctor).LoadAsync();
        }
        
        if (consultation.Patient == null)
        {
            await _context.Entry(consultation).Reference(c => c.Patient).LoadAsync();
        }
        
        return new ConsultationResponse
        {
            Id = consultation.Id,
            DoctorId = consultation.DoctorId,
            DoctorName = consultation.Doctor?.FullName,
            PatientId = consultation.PatientId,
            PatientName = consultation.Patient?.FullName,
            OriginalImageUrl = consultation.OriginalImageUrl,
            MongoDocumentId = consultation.MongoDocumentId,
            SummaryTags = consultation.SummaryTags,
            ConfidenceScore = consultation.OcrConfidence,
            CreatedAt = consultation.CreatedAt
        };
    }
}
