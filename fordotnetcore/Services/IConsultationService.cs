using MedConnect.Api;

namespace MedConnect.Api.Services;

public interface IConsultationService
{
    Task<CreateConsultationResponse> CreateConsultationAsync(CreateConsultationRequest request);
    Task<ConsultationDetailDto?> GetConsultationAsync(long id);
    Task<List<ConsultationSummaryDto>> GetPatientConsultationsAsync(long patientId);
}

public record CreateConsultationRequest
{
    public required long DoctorId { get; init; }
    public string? PatientPhone { get; init; }
    public required byte[] ImageBytes { get; init; }
    public required string ContentType { get; init; }
    public required ConsultationExtractedData ExtractedData { get; init; }
}

public record CreateConsultationResponse
{
    public required long ConsultationId { get; init; }
    public required long PatientId { get; init; }
    public required string MongoDocumentId { get; init; }
    public required string ImageUrl { get; init; }
    public double? OcrConfidence { get; init; }
}

public record ConsultationDetailDto
{
    public long Id { get; init; }
    public long DoctorId { get; init; }
    public string? DoctorName { get; init; }
    public long PatientId { get; init; }
    public string? PatientName { get; init; }
    public string ImageUrl { get; init; } = string.Empty;
    public string MongoDocumentId { get; init; } = string.Empty;
    public double? OcrConfidence { get; init; }
    public DateTime ConsultationDate { get; init; }
    public ConsultationExtractedData? ExtractedData { get; init; }
}

public record ConsultationSummaryDto
{
    public long Id { get; init; }
    public string? DoctorName { get; init; }
    public DateTime ConsultationDate { get; init; }
    public string? ChiefComplaint { get; init; }
    public List<string> Diagnosis { get; init; } = new();
}
