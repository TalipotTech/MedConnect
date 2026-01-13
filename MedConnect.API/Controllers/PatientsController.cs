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
    
    public PatientsController(
        MedConnectDbContext context,
        ILogger<PatientsController> logger)
    {
        _context = context;
        _logger = logger;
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
            // Check if patient with phone already exists
            var existing = await _context.Patients
                .FirstOrDefaultAsync(p => p.Phone == request.Phone);
            
            if (existing != null)
            {
                return Conflict(new { error = "Patient with this phone number already exists" });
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

            // Get patient IDs that have consultations with this doctor
            var patientIdsWithConsultations = _context.Consultations
                .Where(c => c.DoctorId == doctor.Id)
                .Select(c => c.PatientId)
                .Distinct();

            IQueryable<Patient> patientsQuery = _context.Patients
                .Where(p => patientIdsWithConsultations.Contains(p.Id));
            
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
    
    private PatientResponse MapToResponse(Patient patient)
    {
        int? age = null;
        if (patient.DateOfBirth.HasValue)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            age = today.Year - patient.DateOfBirth.Value.Year;
            if (patient.DateOfBirth.Value > today.AddYears(-age.Value))
                age--;
        }
        
        LocationDto? locationDto = null;
        if (patient.Location != null)
        {
            locationDto = new LocationDto
            {
                Latitude = patient.Location.Y,
                Longitude = patient.Location.X
            };
        }
        
        return new PatientResponse
        {
            Id = patient.Id,
            UserId = patient.UserId,
            Phone = patient.Phone,
            FullName = patient.FullName,
            DateOfBirth = patient.DateOfBirth,
            Age = age,
            Gender = patient.Gender,
            BloodGroup = patient.BloodGroup,
            EmergencyContact = patient.EmergencyContact,
            Location = locationDto,
            CreatedAt = patient.CreatedAt
        };
    }
}
