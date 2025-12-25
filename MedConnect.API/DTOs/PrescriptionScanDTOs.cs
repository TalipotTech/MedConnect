using System.Text.Json.Serialization;

namespace MedConnect.API.DTOs;

// ============================================================================
// PRESCRIPTION SCAN DTOs
// ============================================================================

public class ProviderScanRequest
{
    public required string ProviderId { get; set; }
    public required string PatientPhone { get; set; }
    public string? PatientName { get; set; }
    // Image will be uploaded via form data
}

public class PatientScanRequest
{
    public long PatientId { get; set; }
    public long? DoctorId { get; set; }
    public long? ConsultationId { get; set; }
    // Image will be uploaded via form data
}

public class ScannedPrescriptionResponse
{
    public string Id { get; set; } = string.Empty; // MongoDB ObjectId
    public long? PrescriptionId { get; set; } // SQL prescription ID
    public string ImageUrl { get; set; } = string.Empty;
    public OcrDataDto OcrData { get; set; } = new();
    public List<MedicineDto> Medicines { get; set; } = new();
    public string Status { get; set; } = "pending";
    public DateTime CreatedAt { get; set; }
}

public class OcrDataDto
{
    public string? DoctorName { get; set; }
    public string? PatientName { get; set; }
    public int? PatientAge { get; set; }
    public DateTime? PrescriptionDate { get; set; }
    public string? Diagnosis { get; set; }
    public double Confidence { get; set; }
}

public class MedicineDto
{
    public string Name { get; set; } = string.Empty;
    public string? GenericName { get; set; }
    public string? Dosage { get; set; }
    public string? Frequency { get; set; }
    public string? Duration { get; set; }
    public string? Instructions { get; set; }
    public string? Timing { get; set; }
    public bool AiEnriched { get; set; }
}

// ============================================================================
// MEDICINE INFORMATION DTOs
// ============================================================================

public class MedicineInfoRequest
{
    public required string MedicineName { get; set; }
    public int? PatientAge { get; set; }
}

public class MedicineInfoResponse
{
    public string Name { get; set; } = string.Empty;
    
    [JsonPropertyName("genericName")]
    public string? GenericName { get; set; }
    
    [JsonPropertyName("description")]
    public string? Description { get; set; }
    
    [JsonPropertyName("dosageByAge")]
    public MedicineDosageByAgeDto? DosageByAge { get; set; }
    
    [JsonPropertyName("sideEffects")]
    public List<string> SideEffects { get; set; } = new();
    
    [JsonPropertyName("warnings")]
    public List<string> Warnings { get; set; } = new();
    
    [JsonPropertyName("interactions")]
    public List<string> Interactions { get; set; } = new();
    
    [JsonPropertyName("storageInstructions")]
    public string? StorageInstructions { get; set; }
}

public class MedicineDosageByAgeDto
{
    [JsonPropertyName("infant")]
    public string? Infant { get; set; }
    
    [JsonPropertyName("child")]
    public string? Child { get; set; }
    
    [JsonPropertyName("teen")]
    public string? Teen { get; set; }
    
    [JsonPropertyName("adult")]
    public string? Adult { get; set; }
    
    [JsonPropertyName("elderly")]
    public string? Elderly { get; set; }
    
    [JsonPropertyName("pregnant")]
    public string? Pregnant { get; set; }
    
    [JsonPropertyName("breastfeeding")]
    public string? Breastfeeding { get; set; }
}

// ============================================================================
// AI CHATBOT DTOs
// ============================================================================

public class ChatRequest
{
    public long UserId { get; set; }
    public required string Message { get; set; }
    public string? PrescriptionId { get; set; }
    public List<string>? MedicineNames { get; set; }
}

public class ChatResponse
{
    public string Reply { get; set; } = string.Empty;
    public string ChatId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

// ============================================================================
// PRESCRIPTION SHARING DTOs
// ============================================================================

public class ShareScannedPrescriptionRequest
{
    public required string PrescriptionId { get; set; }
    public required List<string> ProviderIds { get; set; }
    public string? Notes { get; set; }
}

public class ShareScannedPrescriptionResponse
{
    public string PrescriptionId { get; set; } = string.Empty;
    public int SharedWithCount { get; set; }
    public List<SharedProviderDto> SharedWith { get; set; } = new();
}

public class SharedProviderDto
{
    public string ProviderId { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string ProviderType { get; set; } = string.Empty;
    public string Status { get; set; } = "pending";
    public DateTime SharedAt { get; set; }
}

// ============================================================================
// PRESCRIPTION LIST DTOs
// ============================================================================

public class ScannedPrescriptionListItemDto
{
    public string Id { get; set; } = string.Empty;
    public string? DoctorName { get; set; }
    public DateTime? PrescriptionDate { get; set; }
    public int MedicineCount { get; set; }
    public string Status { get; set; } = "pending";
    public string ImageUrl { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

// ============================================================================
// PROVIDER PRESCRIPTION DTOs
// ============================================================================

public class ProviderPrescriptionListDto
{
    public string Id { get; set; } = string.Empty;
    public long? SqlPrescriptionId { get; set; } // SQL Server prescription ID
    public string PatientName { get; set; } = string.Empty;
    public string? PatientPhone { get; set; }
    public DateTime? PrescriptionDate { get; set; }
    public int MedicineCount { get; set; }
    public string Status { get; set; } = "pending";
    public DateTime ReceivedAt { get; set; }
}

public class UpdatePrescriptionStatusRequest
{
    public required string PrescriptionId { get; set; }
    public required string Status { get; set; } // "fulfilled", "cancelled"
    public string? Notes { get; set; }
}
