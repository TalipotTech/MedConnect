using Microsoft.EntityFrameworkCore;
using MedConnect.Api;
using MedConnect.Api.Data;
using MedConnect.Api.Models;

namespace MedConnect.Api.Services;

public class PatientService : IPatientService
{
    private readonly MedConnectDbContext _context;
    private readonly ILogger<PatientService> _logger;
    
    public PatientService(MedConnectDbContext context, ILogger<PatientService> logger)
    {
        _context = context;
        _logger = logger;
    }
    
    public async Task<PatientDto?> FindByPhoneAsync(string phone)
    {
        var patient = await _context.Patients
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Phone == phone);
        
        if (patient == null)
            return null;
        
        return MapToDto(patient);
    }
    
    public async Task<PatientDto> CreatePatientAsync(CreatePatientRequest request)
    {
        _logger.LogInformation("Creating patient with phone {Phone}", request.Phone);
        
        // Check if user already exists
        var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Phone == request.Phone);
        if (existingUser != null)
        {
            throw new InvalidOperationException($"User with phone {request.Phone} already exists");
        }
        
        // Create user
        var user = new User
        {
            Phone = request.Phone,
            Role = UserRole.Patient,
            PasswordHash = string.Empty, // Will be set when user registers
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        
        // Create patient
        var patient = new Patient
        {
            UserId = user.Id,
            Phone = request.Phone,
            FullName = request.FullName,
            DateOfBirth = request.DateOfBirth.HasValue ? DateOnly.FromDateTime(request.DateOfBirth.Value) : null,
            Gender = request.Gender,
            CreatedAt = DateTime.UtcNow
        };
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();
        
        _logger.LogInformation("Patient {Id} created successfully", patient.Id);
        
        return MapToDto(patient);
    }
    
    public async Task<PatientDto?> GetByIdAsync(long id)
    {
        var patient = await _context.Patients
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Id == id);
        
        if (patient == null)
            return null;
        
        return MapToDto(patient);
    }
    
    private static PatientDto MapToDto(Patient patient)
    {
        return new PatientDto
        {
            Id = patient.Id,
            UserId = patient.UserId ?? 0,
            FullName = patient.FullName ?? "Unknown",
            Phone = patient.Phone,
            DateOfBirth = patient.DateOfBirth.HasValue ? patient.DateOfBirth.Value.ToDateTime(TimeOnly.MinValue) : null,
            Gender = patient.Gender,
            Address = null // Address not available in Patient entity
        };
    }
}
