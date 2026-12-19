using MedConnect.API.Data;
using MedConnect.API.DTOs;
using MedConnect.API.Models;
using MedConnect.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MedConnect.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PrescriptionsController : ControllerBase
{
    private readonly MedConnectDbContext _context;
    private readonly ILogger<PrescriptionsController> _logger;
    private readonly IPrescriptionScanService _prescriptionScanService;
    private readonly IPrescriptionVitalsPolicy _vitalsPolicy;
    
    private readonly IErrorLogService _errorLog;

    public PrescriptionsController(
        MedConnectDbContext context,
        ILogger<PrescriptionsController> logger,
        IPrescriptionScanService prescriptionScanService,
        IPrescriptionVitalsPolicy vitalsPolicy,
        IErrorLogService errorLog)
    {
        _errorLog = errorLog;
        _vitalsPolicy = vitalsPolicy;
        _context = context;
        _logger = logger;
        _prescriptionScanService = prescriptionScanService;
    }
    
    /// <summary>
    /// Create a new prescription from a consultation
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ProducesResponseType(typeof(PrescriptionResponse), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> CreatePrescription([FromBody] DTOs.CreatePrescriptionRequest request)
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
            
            // Verify consultation exists and belongs to this doctor
            var consultation = await _context.Consultations
                .Include(c => c.Patient)
                .FirstOrDefaultAsync(c => c.Id == request.ConsultationId);
            
            if (consultation == null)
            {
                return NotFound(new { error = "Consultation not found" });
            }
            
            if (consultation.DoctorId != doctor.Id)
            {
                return Forbid(); // Doctor can only create prescriptions for their own consultations
            }
            
            var prescription = new Prescription
            {
                ConsultationId = request.ConsultationId,
                PatientId = consultation.PatientId,
                DoctorId = doctor.Id,
                MongoDocumentId = request.MongoDocumentId,
                Status = PrescriptionStatus.Created
            };
            
            _context.Prescriptions.Add(prescription);
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Prescription created: {PrescriptionId} for Consultation {ConsultationId}", 
                prescription.Id, request.ConsultationId);
            
            var response = await MapToResponse(prescription);
            return CreatedAtAction(nameof(GetPrescriptionById), new { id = prescription.Id }, response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating prescription");
            return StatusCode(500, new { error = "Failed to create prescription", details = ex.Message });
        }
    }
    
    /// <summary>
    /// Get prescription by ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(PrescriptionResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetPrescriptionById(long id)
    {
        try
        {
            var prescription = await _context.Prescriptions
                .Include(p => p.Consultation)
                .FirstOrDefaultAsync(p => p.Id == id);
            
            if (prescription == null)
            {
                return NotFound(new { error = "Prescription not found" });
            }
            
            var response = await MapToResponse(prescription);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting prescription {PrescriptionId}", id);
            return StatusCode(500, new { error = "Failed to get prescription" });
        }
    }
    
    /// <summary>
    /// List prescriptions with pagination and filters
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PrescriptionListResponse), 200)]
    public async Task<IActionResult> ListPrescriptions(
        [FromQuery] long? patientId = null,
        [FromQuery] long? doctorId = null,
        [FromQuery] long? pharmacyId = null,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        try
        {
            var query = _context.Prescriptions
                .Include(p => p.Consultation)
                .AsQueryable();
            
            // Apply filters
            if (patientId.HasValue)
                query = query.Where(p => p.PatientId == patientId.Value);
            
            if (doctorId.HasValue)
                query = query.Where(p => p.DoctorId == doctorId.Value);
            
            if (pharmacyId.HasValue)
                query = query.Where(p => p.SharedWithPharmacyId == pharmacyId.Value);
            
            if (!string.IsNullOrEmpty(status) && Enum.TryParse<PrescriptionStatus>(status, true, out var statusEnum))
                query = query.Where(p => p.Status == statusEnum);
            
            // Get total count
            var totalCount = await query.CountAsync();
            
            // Get paginated results
            var prescriptions = await query
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            
            var responses = new List<PrescriptionResponse>();
            foreach (var prescription in prescriptions)
            {
                responses.Add(await MapToResponse(prescription));
            }
            
            var result = new PrescriptionListResponse
            {
                TotalCount = totalCount,
                PageSize = pageSize,
                CurrentPage = page,
                Prescriptions = responses
            };
            
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error listing prescriptions");
            return StatusCode(500, new { error = "Failed to list prescriptions" });
        }
    }
    
    /// <summary>
    /// Share prescription with a pharmacy
    /// </summary>
    [HttpPost("{id}/share")]
    [Authorize(Roles = "Doctor,Patient")]
    [ProducesResponseType(typeof(PrescriptionResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> SharePrescription(long id, [FromBody] DTOs.SharePrescriptionRequest request)
    {
        try
        {
            var prescription = await _context.Prescriptions
                .Include(p => p.Consultation)
                .FirstOrDefaultAsync(p => p.Id == id);
            
            if (prescription == null)
            {
                return NotFound(new { error = "Prescription not found" });
            }
            
            // Verify pharmacy exists
            var pharmacy = await _context.Pharmacies.FindAsync(request.PharmacyId);
            if (pharmacy == null)
            {
                return NotFound(new { error = "Pharmacy not found" });
            }
            
            // Update prescription
            prescription.SharedWithPharmacyId = request.PharmacyId;
            prescription.SharedAt = DateTime.UtcNow;
            prescription.Status = PrescriptionStatus.SharedWithPharmacy;
            
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Prescription {PrescriptionId} shared with Pharmacy {PharmacyId}", 
                id, request.PharmacyId);
            
            var response = await MapToResponse(prescription);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sharing prescription {PrescriptionId}", id);
            return StatusCode(500, new { error = "Failed to share prescription", details = ex.Message });
        }
    }
    
    /// <summary>
    /// Update prescription status (pharmacy workflow)
    /// </summary>
    [HttpPatch("{id}/status")]
    [Authorize(Roles = "Pharmacy,Doctor")]
    [ProducesResponseType(typeof(PrescriptionResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> UpdateStatus(long id, [FromBody] PrescriptionStatusUpdateRequest request)
    {
        try
        {
            var prescription = await _context.Prescriptions
                .Include(p => p.Consultation)
                .FirstOrDefaultAsync(p => p.Id == id);
            
            if (prescription == null)
            {
                return NotFound(new { error = "Prescription not found" });
            }
            
            // Parse and validate status
            if (!Enum.TryParse<PrescriptionStatus>(request.Status, true, out var newStatus))
            {
                return BadRequest(new { error = "Invalid prescription status" });
            }
            
            // Validate status transition
            if (!IsValidStatusTransition(prescription.Status, newStatus))
            {
                return BadRequest(new { 
                    error = "Invalid status transition", 
                    currentStatus = prescription.Status.ToString(),
                    requestedStatus = newStatus.ToString()
                });
            }
            
            prescription.Status = newStatus;
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Prescription {PrescriptionId} status updated to {Status}", 
                id, newStatus);
            
            var response = await MapToResponse(prescription);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating prescription status {PrescriptionId}", id);
            return StatusCode(500, new { error = "Failed to update status", details = ex.Message });
        }
    }
    
    /// <summary>
    /// Get prescriptions for a specific patient
    /// </summary>
    [HttpGet("patient/{patientId}")]
    [ProducesResponseType(typeof(List<PrescriptionResponse>), 200)]
    public async Task<IActionResult> GetPatientPrescriptions(long patientId, [FromQuery] int limit = 50)
    {
        try
        {
            var prescriptions = await _context.Prescriptions
                .Include(p => p.Consultation)
                .Where(p => p.PatientId == patientId)
                .OrderByDescending(p => p.CreatedAt)
                .Take(limit)
                .ToListAsync();
            
            var responses = new List<PrescriptionResponse>();
            foreach (var prescription in prescriptions)
            {
                responses.Add(await MapToResponse(prescription));
            }
            
            return Ok(responses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting prescriptions for patient {PatientId}", patientId);
            return StatusCode(500, new { error = "Failed to get prescriptions" });
        }
    }
    
    /// <summary>
    /// Get prescriptions shared with a pharmacy
    /// </summary>
    [HttpGet("pharmacy/{pharmacyId}")]
    [Authorize(Roles = "Pharmacy")]
    [ProducesResponseType(typeof(List<PrescriptionResponse>), 200)]
    public async Task<IActionResult> GetPharmacyPrescriptions(long pharmacyId, [FromQuery] string? status = null, [FromQuery] int limit = 50)
    {
        try
        {
            var query = _context.Prescriptions
                .Include(p => p.Consultation)
                .Where(p => p.SharedWithPharmacyId == pharmacyId);
            
            if (!string.IsNullOrEmpty(status) && Enum.TryParse<PrescriptionStatus>(status, true, out var statusEnum))
            {
                query = query.Where(p => p.Status == statusEnum);
            }
            
            var prescriptions = await query
                .OrderByDescending(p => p.SharedAt)
                .Take(limit)
                .ToListAsync();
            
            var responses = new List<PrescriptionResponse>();
            foreach (var prescription in prescriptions)
            {
                responses.Add(await MapToResponse(prescription));
            }
            
            return Ok(responses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting prescriptions for pharmacy {PharmacyId}", pharmacyId);
            return StatusCode(500, new { error = "Failed to get prescriptions" });
        }
    }
    
    /// <summary>
    /// Delete prescription (admin only)
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DeletePrescription(long id)
    {
        try
        {
            var prescription = await _context.Prescriptions.FindAsync(id);
            
            if (prescription == null)
            {
                return NotFound(new { error = "Prescription not found" });
            }
            
            _context.Prescriptions.Remove(prescription);
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Prescription deleted: {PrescriptionId}", id);
            
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting prescription {PrescriptionId}", id);
            return StatusCode(500, new { error = "Failed to delete prescription" });
        }
    }
    
    // ============================================================================
    // HELPER METHODS
    // ============================================================================
    
    private async Task<PrescriptionResponse> MapToResponse(Prescription prescription)
    {
        // Load consultation if not already loaded
        if (prescription.Consultation == null)
        {
            await _context.Entry(prescription).Reference(p => p.Consultation).LoadAsync();
        }
        
        return new PrescriptionResponse
        {
            Id = prescription.Id,
            ConsultationId = prescription.ConsultationId ?? 0,
            PatientId = prescription.PatientId,
            DoctorId = prescription.DoctorId ?? 0,
            MongoDocumentId = prescription.MongoDocumentId,
            Status = prescription.Status.ToString(),
            SharedWithPharmacyId = prescription.SharedWithPharmacyId,
            SharedAt = prescription.SharedAt,
            CreatedAt = prescription.CreatedAt
        };
    }
    
    private bool IsValidStatusTransition(PrescriptionStatus current, PrescriptionStatus next)
    {
        // Define valid status transitions
        return (current, next) switch
        {
            (PrescriptionStatus.Created, PrescriptionStatus.SharedWithPharmacy) => true,
            (PrescriptionStatus.SharedWithPharmacy, PrescriptionStatus.Processing) => true,
            (PrescriptionStatus.Processing, PrescriptionStatus.Ready) => true,
            (PrescriptionStatus.Ready, PrescriptionStatus.OutForDelivery) => true,
            (PrescriptionStatus.OutForDelivery, PrescriptionStatus.Delivered) => true,
            (_, PrescriptionStatus.Cancelled) => true, // Can cancel from any status
            (_, _) when current == next => true, // Allow same status
            _ => false
        };
    }

    /// <summary>
    /// Refine prescription OCR on the whole image or a selected region, using the configured Pro model.
    /// A failure is recorded in the admin Error Log and the user gets a plain message with its reference.
    /// </summary>
    [HttpPost("{id}/refine")]
    [ProducesResponseType(typeof(ScannedPrescriptionResponse), 200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> RefinePrescriptionOcr(string id, [FromBody] RefineRegionRequest request)
    {
        try
        {
            _logger.LogInformation("Refining prescription OCR for {PrescriptionId}", id);

            var result = await _prescriptionScanService.RefinePrescriptionOcrAsync(id, request);

            return Ok(new { success = true, data = _vitalsPolicy.Apply(result, User) });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Prescription not found: {PrescriptionId}", id);
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refining prescription OCR for {PrescriptionId}", id);
            var reference = await _errorLog.LogAsync("Prescription refine", id, ex, HttpContext);
            return StatusCode(500, new { error = RefineFailureMessage.For(request?.Region != null, reference), reference });
        }
    }
}

// DTO for updating prescription status
public class PrescriptionStatusUpdateRequest
{
    public required string Status { get; set; }
}
