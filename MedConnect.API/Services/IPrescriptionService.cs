namespace MedConnect.API.Services;

public interface IPrescriptionService
{
    Task<CreatePrescriptionResponse> CreatePrescriptionAsync(CreatePrescriptionRequest request);
    Task<PrescriptionDetailDto?> GetPrescriptionAsync(long id);
    Task<List<PrescriptionSummaryDto>> GetPatientPrescriptionsAsync(long patientId);
    Task<SharePrescriptionResponse> ShareWithPharmacyAsync(SharePrescriptionRequest request);
}

public record CreatePrescriptionRequest
{
    public required long ConsultationId { get; init; }
    public required long PatientId { get; init; }
    public required long DoctorId { get; init; }
    public required byte[] ImageBytes { get; init; }
    public required string ContentType { get; init; }
    public required PrescriptionExtractedData ExtractedData { get; init; }
}

public record CreatePrescriptionResponse
{
    public required long PrescriptionId { get; init; }
    public required string MongoDocumentId { get; init; }
    public required string ImageUrl { get; init; }
    public int MedicineCount { get; init; }
}

public record PrescriptionDetailDto
{
    public long Id { get; init; }
    public long ConsultationId { get; init; }
    public long PatientId { get; init; }
    public string? PatientName { get; init; }
    public long DoctorId { get; init; }
    public string? DoctorName { get; init; }
    public string ImageUrl { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public PrescriptionExtractedData? ExtractedData { get; init; }
}

public record PrescriptionSummaryDto
{
    public long Id { get; init; }
    public string? DoctorName { get; init; }
    public DateTime CreatedAt { get; init; }
    public int MedicineCount { get; init; }
    public string Status { get; init; } = string.Empty;
}

public record SharePrescriptionRequest
{
    public required long PrescriptionId { get; init; }
    public required long PharmacyId { get; init; }
    public string? DeliveryAddress { get; init; }
}

public record SharePrescriptionResponse
{
    public required long PrescriptionId { get; init; }
    public required long PharmacyId { get; init; }
    public required string PharmacyName { get; init; }
    public DateTime SharedAt { get; init; }
    public bool DeliveryRequested { get; init; }
}
