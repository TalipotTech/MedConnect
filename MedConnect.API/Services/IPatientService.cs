namespace MedConnect.API.Services;

public interface IPatientService
{
    Task<PatientDto?> FindByPhoneAsync(string phone);
    Task<PatientDto> CreatePatientAsync(CreatePatientRequest request);
    Task<PatientDto?> GetByIdAsync(long id);
}

public record CreatePatientRequest
{
    public required string Phone { get; init; }
    public required string FullName { get; init; }
    public DateTime? DateOfBirth { get; init; }
    public string? Gender { get; init; }
    public string? Address { get; init; }
}

public record PatientDto
{
    public long Id { get; init; }
    public long UserId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public DateTime? DateOfBirth { get; init; }
    public string? Gender { get; init; }
    public string? Address { get; init; }
}
