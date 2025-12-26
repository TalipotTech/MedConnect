using MedConnect.API.Models.MongoDB;

namespace MedConnect.API.DTOs;

// Request DTOs

public class CreateDiagnosisSessionRequest
{
    public long ConsultationId { get; set; }
}

// Response DTOs

public class DiagnosisSessionResponse
{
    public long Id { get; set; }
    public long ConsultationId { get; set; }
    public string MongoDocumentId { get; set; } = "";
    public int CurrentVersion { get; set; }
    public string Status { get; set; } = "";
    public bool IsHipaaCompliant { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class DiagnosisVersionResponse
{
    public long Id { get; set; }
    public long DiagnosisSessionId { get; set; }
    public int VersionNumber { get; set; }
    public string MongoDocumentId { get; set; } = "";
    public string? DoctorNotes { get; set; }
    public int ImageCount { get; set; }
    public string? AiModelUsed { get; set; }
    public double? AiConfidence { get; set; }
    public List<CapturedImageData> CapturedImages { get; set; } = new();
    public ExtractedDiagnosisData ExtractedData { get; set; } = new();
    public AiDiagnosisSuggestions? AiSuggestions { get; set; }
    public DateTime CreatedAt { get; set; }
}
