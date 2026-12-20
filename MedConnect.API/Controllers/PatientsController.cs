using MedConnect.API.Data;
using MedConnect.API.DTOs;
using MedConnect.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace MedConnect.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PatientsController : ControllerBase
{
    private readonly MedConnectDbContext _context;
    private readonly ILogger<PatientsController> _logger;
    private readonly MedConnect.API.Services.IPatientLookupService _lookupService;
    private readonly MedConnect.API.Services.IConsultationSummaryService _summaryService;
    private readonly MedConnect.API.Services.IErrorLogService _errorLog;
    
    public PatientsController(
        MedConnectDbContext context,
        ILogger<PatientsController> logger,
        MedConnect.API.Services.IPatientLookupService lookupService,
        MedConnect.API.Services.IConsultationSummaryService summaryService,
        MedConnect.API.Services.IErrorLogService errorLog)
    {
        _context = context;
        _logger = logger;
        _lookupService = lookupService;
        _summaryService = summaryService;
        _errorLog = errorLog;
    }

    /// <summary>
    /// The latest AI analysis of the patient's current health state and immediate actions, or 204
    /// when none has been made. "stale" is true when records were added after it was made.
    /// </summary>
    [HttpGet("{id}/health-state")]
    [Authorize(Roles = "Doctor,Admin")]
    [ProducesResponseType(typeof(MedConnect.API.Models.MongoDB.PatientHealthStateDocument), 200)]
    [ProducesResponseType(204)]
    public async Task<IActionResult> GetHealthState(long id)
    {
        var state = await _summaryService.GetPatientStateAsync(id);
        return state == null ? NoContent() : Ok(state);
    }

    /// <summary>
    /// Make a new analysis from everything already read for the patient (consultation notes, lab
    /// and scan reports, prescriptions). The photos are not read again.
    /// </summary>
    [HttpPost("{id}/health-state")]
    [Authorize(Roles = "Doctor,Admin")]
    [ProducesResponseType(typeof(MedConnect.API.Models.MongoDB.PatientHealthStateDocument), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> CreateHealthState(long id)
    {
        try
        {
            var userId = long.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : 0;
            return Ok(await _summaryService.GeneratePatientStateAsync(id, userId));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Patient not found" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error making the health state for patient {PatientId}", id);
            var reference = await _errorLog.LogAsync("Patient health state", id.ToString(), ex, HttpContext);
            var message = ex is InvalidOperationException ? ex.Message : "The health state could not be worked out. Try again.";
            return StatusCode(500, new
            {
                message = reference == null ? message : $"{message} (ref {reference})",
                reference
            });
        }
    }

    /// <summary>Lab reports added through New Consultation for this patient, newest first.</summary>
    [HttpGet("{id}/lab-reports")]
    [Authorize(Roles = "Doctor,Admin")]
    [ProducesResponseType(typeof(List<PatientLabResultItemDto>), 200)]
    public async Task<IActionResult> GetLabReports(long id) =>
        Ok(await _lookupService.GetConsultationLabReportsAsync(id));

    /// <summary>
    /// A doctor's patient dashboard for one phone number: the registered patient (if any),
    /// prescriptions scanned at any facility or uploaded, lab results, consultations, latest
    /// vitals, and demographics read from scans to pre-fill the patient form.
    /// </summary>
    [HttpGet("lookup")]
    [Authorize(Roles = "Doctor,Admin")]
    [ProducesResponseType(typeof(PatientLookupResponse), 200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> LookupByPhone([FromQuery] string? phone)
    {
        if (MedConnect.API.Services.IPatientLookupService.NormalizePhone(phone) is not { } last10)
            return BadRequest(new { error = "Enter a phone number with at least 10 digits" });

        try
        {
            var result = await _lookupService.LookupByPhoneAsync(last10, User);
            _logger.LogInformation(
                "Patient lookup by user {UserId} for phone ending {PhoneEnd}: patient {PatientId}, {Count} prescriptions",
                User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, last10[^4..],
                result.Patient?.Id, result.Prescriptions.Count);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error looking up patient by phone ending {PhoneEnd}", last10[^4..]);
            return StatusCode(500, new { error = "Patient lookup failed" });
        }
    }
    
    /// <summary>
    /// Create a new patient profile (doctors can create "shadow" patients)
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Doctor,Patient")]
    [ProducesResponseType(typeof(PatientResponse), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> CreatePatient([FromBody] CreatePatientRequest request)
    {
        try
        {
            // Check if patient with phone already exists ("9876543211" and "+919876543211" are the same phone)
            var last10 = MedConnect.API.Services.IPatientLookupService.NormalizePhone(request.Phone);
            var existing = await _context.Patients
                .FirstOrDefaultAsync(p => p.Phone == request.Phone || (last10 != null && p.Phone.EndsWith(last10)));
            
            if (existing != null)
            {
                return Conflict(new
                {
                    error = "Patient with this phone number already exists",
                    patient = MapToResponse(existing)
                });
            }
            
            // Create Point geometry if location provided
            Point? location = null;
            if (request.Latitude.HasValue && request.Longitude.HasValue)
            {
                location = new Point(request.Longitude.Value, request.Latitude.Value) { SRID = 4326 };
            }
            
            var patient = new Patient
            {
                Phone = request.Phone,
                FullName = request.FullName,
                DateOfBirth = request.DateOfBirth,
                Gender = request.Gender,
                BloodGroup = request.BloodGroup,
                EmergencyContact = request.EmergencyContact,
                Location = location
            };
            
            _context.Patients.Add(patient);
            await _context.SaveChangesAsync();
            await LinkToCurrentDoctorAsync(patient.Id, "Created");
            
            _logger.LogInformation("Patient created: {PatientId} - {Phone}", patient.Id, patient.Phone);
            
            var response = MapToResponse(patient);
            return CreatedAtAction(nameof(GetPatientById), new { id = patient.Id }, response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating patient");
            return StatusCode(500, new { error = "Failed to create patient", details = ex.Message });
        }
    }
    
    /// <summary>
    /// Get patient by ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(PatientResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetPatientById(long id)
    {
        try
        {
            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.Id == id);
            
            if (patient == null)
            {
                return NotFound(new { error = "Patient not found" });
            }
            
            var response = MapToResponse(patient);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting patient {PatientId}", id);
            return StatusCode(500, new { error = "Failed to get patient" });
        }
    }
    
    /// <summary>
    /// Search patients by phone or name (for doctors). Returns only patients with consultations by the logged-in doctor.
    /// </summary>
    [HttpGet("search")]
    [Authorize(Roles = "Doctor")]
    [ProducesResponseType(typeof(List<PatientResponse>), 200)]
    public async Task<IActionResult> SearchPatients([FromQuery] string? query, [FromQuery] int limit = 20)
    {
        try
        {
            // Get the logged-in doctor's ID
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !long.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { error = "Invalid user ID" });
            }

            // Get the doctor profile ID
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);
            if (doctor == null)
            {
                return NotFound(new { error = "Doctor profile not found" });
            }

            // Patients with consultations by this doctor, plus patients this doctor registered or saved
            var patientIdsWithConsultations = _context.Consultations
                .Where(c => c.DoctorId == doctor.Id)
                .Select(c => c.PatientId);
            var linkedPatientIds = _context.DoctorPatientLinks
                .Where(l => l.DoctorId == doctor.Id)
                .Select(l => l.PatientId);

            IQueryable<Patient> patientsQuery = _context.Patients
                .Where(p => patientIdsWithConsultations.Contains(p.Id) || linkedPatientIds.Contains(p.Id));
            
            // If query is provided, filter by phone or name
            if (!string.IsNullOrWhiteSpace(query))
            {
                patientsQuery = patientsQuery.Where(p => 
                    p.Phone.Contains(query) || 
                    (p.FullName != null && p.FullName.Contains(query)));
            }
            
            var patients = await patientsQuery
                .OrderByDescending(p => p.CreatedAt)
                .Take(limit)
                .ToListAsync();
            
            var response = patients.Select(MapToResponse).ToList();
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching patients");
            return StatusCode(500, new { error = "Search failed" });
        }
    }
    
    /// <summary>
    /// Update patient profile
    /// </summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "Doctor,Patient")]
    [ProducesResponseType(typeof(PatientResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> UpdatePatient(long id, [FromBody] UpdatePatientRequest request)
    {
        try
        {
            var patient = await _context.Patients.FindAsync(id);
            
            if (patient == null)
            {
                return NotFound(new { error = "Patient not found" });
            }
            
            // Update fields if provided
            if (request.FullName != null)
                patient.FullName = request.FullName;
            
            if (request.DateOfBirth.HasValue)
                patient.DateOfBirth = request.DateOfBirth;
            
            if (request.Gender != null)
                patient.Gender = request.Gender;
            
            if (request.BloodGroup != null)
                patient.BloodGroup = request.BloodGroup;
            
            if (request.EmergencyContact != null)
                patient.EmergencyContact = request.EmergencyContact;
            
            // Update location if provided
            if (request.Latitude.HasValue && request.Longitude.HasValue)
            {
                patient.Location = new Point(request.Longitude.Value, request.Latitude.Value) { SRID = 4326 };
            }
            
            await _context.SaveChangesAsync();
            await LinkToCurrentDoctorAsync(patient.Id, "Updated");
            
            _logger.LogInformation("Patient updated: {PatientId}", patient.Id);
            
            var response = MapToResponse(patient);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating patient {PatientId}", id);
            return StatusCode(500, new { error = "Failed to update patient", details = ex.Message });
        }
    }
    
    /// <summary>
    /// Delete patient (soft delete by setting UserId to null)
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Doctor,Admin")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DeletePatient(long id)
    {
        try
        {
            var patient = await _context.Patients.FindAsync(id);
            
            if (patient == null)
            {
                return NotFound(new { error = "Patient not found" });
            }
            
            // Soft delete: remove user association
            patient.UserId = null;
            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Patient soft-deleted: {PatientId}", patient.Id);
            
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting patient {PatientId}", id);
            return StatusCode(500, new { error = "Failed to delete patient" });
        }
    }
    
    /// <summary>
    /// Get patient's consultation history
    /// </summary>
    [HttpGet("{id}/consultations")]
    [ProducesResponseType(typeof(List<ConsultationResponse>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetPatientConsultations(long id, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        try
        {
            var patient = await _context.Patients.FindAsync(id);
            if (patient == null)
            {
                return NotFound(new { error = "Patient not found" });
            }
            
            var consultations = await _context.Consultations
                .Include(c => c.Doctor)
                .Where(c => c.PatientId == id)
                .OrderByDescending(c => c.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new ConsultationResponse
                {
                    Id = c.Id,
                    DoctorId = c.DoctorId,
                    DoctorName = c.Doctor.FullName,
                    PatientId = c.PatientId,
                    PatientName = patient.FullName,
                    OriginalImageUrl = c.OriginalImageUrl,
                    MongoDocumentId = c.MongoDocumentId,
                    SummaryTags = c.SummaryTags,
                    ConfidenceScore = c.OcrConfidence,
                    CreatedAt = c.CreatedAt
                })
                .ToListAsync();
            
            return Ok(consultations);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting consultations for patient {PatientId}", id);
            return StatusCode(500, new { error = "Failed to get consultations" });
        }
    }
    
    // ============================================================================
    // HELPER METHODS
    // ============================================================================
    
    private static PatientResponse MapToResponse(Patient patient) => PatientResponse.FromEntity(patient);

    /// <summary>
    /// When the caller is a doctor, remember that they registered/saved this patient so the patient
    /// shows in their "My Patients". Never fails the request: a missing link only hides the patient
    /// from that list.
    /// </summary>
    private async Task LinkToCurrentDoctorAsync(long patientId, string linkedBy)
    {
        if (!User.IsInRole("Doctor")) return;
        try
        {
            long? doctorId = long.TryParse(User.FindFirst("DoctorId")?.Value, out var claimId) ? claimId : null;
            if (doctorId == null
                && long.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var userId))
            {
                doctorId = await _context.Doctors.Where(d => d.UserId == userId).Select(d => (long?)d.Id).FirstOrDefaultAsync();
            }
            if (doctorId == null) return;

            var exists = await _context.DoctorPatientLinks.AnyAsync(l => l.DoctorId == doctorId && l.PatientId == patientId);
            if (exists) return;

            _context.DoctorPatientLinks.Add(new DoctorPatientLink
            {
                DoctorId = doctorId.Value,
                PatientId = patientId,
                LinkedBy = linkedBy
            });
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not link patient {PatientId} to the current doctor", patientId);
        }
    }
}
