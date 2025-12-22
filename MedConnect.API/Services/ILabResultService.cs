namespace MedConnect.API.Services;

public interface ILabResultService
{
    Task<CreateLabResultResponse> CreateLabResultAsync(CreateLabResultRequest request);
    Task<LabResultDetailDto?> GetLabResultAsync(long id);
    Task<List<LabResultSummaryDto>> GetPatientLabResultsAsync(long patientId);
}

public record CreateLabResultRequest
{
    public required long PatientId { get; init; }
    public long? LabId { get; init; }
    public required byte[] ImageBytes { get; init; }
    public required string ContentType { get; init; }
    public required LabResultExtractedData ExtractedData { get; init; }
}

public record CreateLabResultResponse
{
    public required long LabResultId { get; init; }
    public required string MongoDocumentId { get; init; }
    public required string ImageUrl { get; init; }
    public int TestCount { get; init; }
    public double? OcrConfidence { get; init; }
}

public record LabResultDetailDto
{
    public long Id { get; init; }
    public long PatientId { get; init; }
    public string? PatientName { get; init; }
    public long? LabId { get; init; }
    public string? LabName { get; init; }
    public string ImageUrl { get; init; } = string.Empty;
    public string ResultType { get; init; } = string.Empty;
    public double? OcrConfidence { get; init; }
    public DateTime TestDate { get; init; }
    public DateTime CreatedAt { get; init; }
    public LabResultExtractedData? ExtractedData { get; init; }
}

public record LabResultSummaryDto
{
    public long Id { get; init; }
    public string? LabName { get; init; }
    public string ResultType { get; init; } = string.Empty;
    public DateTime TestDate { get; init; }
    public int ParameterCount { get; init; }
    public int AbnormalCount { get; init; }
}
