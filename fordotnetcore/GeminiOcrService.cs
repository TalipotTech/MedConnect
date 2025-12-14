using Google.GenAI;
using Google.GenAI.Types;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MedConnect.Api.Services;

// ============================================================================
// GEMINI OCR SERVICE - Medical Document Extraction
// ============================================================================

public interface IGeminiOcrService
{
    Task<ConsultationExtractedData> ExtractConsultationDataAsync(byte[] imageBytes, string contentType);
    Task<LabResultExtractedData> ExtractLabResultDataAsync(byte[] imageBytes, string contentType);
    Task<PrescriptionExtractedData> ExtractPrescriptionDataAsync(byte[] imageBytes, string contentType);
}

public class GeminiOcrService : IGeminiOcrService
{
    private readonly Client _geminiClient;
    private readonly ILogger<GeminiOcrService> _logger;
    private const string MODEL_NAME = "gemini-1.5-pro";
    
    public GeminiOcrService(Client geminiClient, ILogger<GeminiOcrService> logger)
    {
        _geminiClient = geminiClient;
        _logger = logger;
    }
    
    // ========================================================================
    // CONSULTATION EXTRACTION
    // ========================================================================
    public async Task<ConsultationExtractedData> ExtractConsultationDataAsync(
        byte[] imageBytes, 
        string contentType)
    {
        _logger.LogInformation("Starting consultation OCR extraction");
        
        var systemPrompt = """
            You are an expert AI Medical Scribe and OCR specialist for analyzing 
            doctor's handwritten consultation notes.
            
            RULES:
            1. ACCURACY IS PARAMOUNT. If text is illegible, return null for that field.
            2. CONTEXT AWARENESS. Distinguish Patient Name from Doctor Name based on layout.
            3. Extract ALL visible information systematically.
            4. For medicines, capture exact dosage notation (e.g., "1-0-1", "BD").
            5. Do NOT hallucinate or guess - only extract what is clearly visible.
            """;
        
        // Define strict JSON schema for response
        var responseSchema = CreateConsultationSchema();
        
        var config = new GenerateContentConfig
        {
            SystemInstruction = new Content
            {
                Parts = [new Part { Text = systemPrompt }]
            },
            ResponseSchema = responseSchema,
            ResponseMimeType = "application/json",
            Temperature = 0.1,  // Low temperature for accuracy
            MaxOutputTokens = 4096
        };
        
        var imageContent = new Content
        {
            Parts =
            [
                new Part
                {
                    InlineData = new Blob
                    {
                        MimeType = contentType,
                        Data = Convert.ToBase64String(imageBytes)
                    }
                },
                new Part
                {
                    Text = "Extract all medical information from this consultation note image."
                }
            ]
        };
        
        try
        {
            var response = await _geminiClient.Models.GenerateContentAsync(
                model: MODEL_NAME,
                contents: imageContent,
                config: config);
            
            var jsonText = response.Candidates?[0].Content?.Parts?[0].Text;
            
            if (string.IsNullOrEmpty(jsonText))
            {
                _logger.LogWarning("Empty response from Gemini");
                return new ConsultationExtractedData();
            }
            
            var result = JsonSerializer.Deserialize<ConsultationExtractedData>(
                jsonText,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            
            _logger.LogInformation("Consultation extraction completed with confidence: {Confidence}",
                result?.OcrConfidence);
            
            return result ?? new ConsultationExtractedData();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting consultation data");
            throw;
        }
    }
    
    // ========================================================================
    // LAB RESULT EXTRACTION
    // ========================================================================
    public async Task<LabResultExtractedData> ExtractLabResultDataAsync(
        byte[] imageBytes, 
        string contentType)
    {
        _logger.LogInformation("Starting lab result OCR extraction");
        
        var systemPrompt = """
            You are an expert AI Lab Report Analyzer. Extract structured data from 
            medical laboratory reports.
            
            RULES:
            1. Extract lab name, test date, and patient information.
            2. For each test parameter, extract: name, value, unit, reference range.
            3. Flag abnormal values (High, Low, Critical).
            4. Handle variable formats from different labs.
            5. If text is unclear, mark as null.
            """;
        
        var responseSchema = CreateLabResultSchema();
        
        var config = new GenerateContentConfig
        {
            SystemInstruction = new Content
            {
                Parts = [new Part { Text = systemPrompt }]
            },
            ResponseSchema = responseSchema,
            ResponseMimeType = "application/json",
            Temperature = 0.1,
            MaxOutputTokens = 8192  // Lab reports can be long
        };
        
        var imageContent = new Content
        {
            Parts =
            [
                new Part
                {
                    InlineData = new Blob
                    {
                        MimeType = contentType,
                        Data = Convert.ToBase64String(imageBytes)
                    }
                },
                new Part { Text = "Extract all test results from this lab report." }
            ]
        };
        
        try
        {
            var response = await _geminiClient.Models.GenerateContentAsync(
                model: MODEL_NAME,
                contents: imageContent,
                config: config);
            
            var jsonText = response.Candidates?[0].Content?.Parts?[0].Text;
            
            var result = JsonSerializer.Deserialize<LabResultExtractedData>(
                jsonText ?? "{}",
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            
            return result ?? new LabResultExtractedData();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting lab result data");
            throw;
        }
    }
    
    // ========================================================================
    // PRESCRIPTION EXTRACTION
    // ========================================================================
    public async Task<PrescriptionExtractedData> ExtractPrescriptionDataAsync(
        byte[] imageBytes,
        string contentType)
    {
        _logger.LogInformation("Starting prescription OCR extraction");
        
        var systemPrompt = """
            You are an expert AI Medical Scribe specialized in reading prescriptions.
            
            RULES:
            1. Extract EVERY medicine with exact spelling.
            2. Capture dosage notation exactly as written (e.g., "1-0-1", "BD", "TID").
            3. Include duration and special instructions.
            4. Note timing instructions (before/after food, etc.).
            5. If handwriting is unclear, mark as null but include what is legible.
            """;
        
        var responseSchema = CreatePrescriptionSchema();
        
        var config = new GenerateContentConfig
        {
            SystemInstruction = new Content
            {
                Parts = [new Part { Text = systemPrompt }]
            },
            ResponseSchema = responseSchema,
            ResponseMimeType = "application/json",
            Temperature = 0.1,
            MaxOutputTokens = 4096
        };
        
        var imageContent = new Content
        {
            Parts =
            [
                new Part
                {
                    InlineData = new Blob
                    {
                        MimeType = contentType,
                        Data = Convert.ToBase64String(imageBytes)
                    }
                },
                new Part { Text = "Extract all medicines and instructions from this prescription." }
            ]
        };
        
        try
        {
            var response = await _geminiClient.Models.GenerateContentAsync(
                model: MODEL_NAME,
                contents: imageContent,
                config: config);
            
            var jsonText = response.Candidates?[0].Content?.Parts?[0].Text;
            
            var result = JsonSerializer.Deserialize<PrescriptionExtractedData>(
                jsonText ?? "{}",
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            
            return result ?? new PrescriptionExtractedData();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting prescription data");
            throw;
        }
    }
    
    // ========================================================================
    // SCHEMA DEFINITIONS
    // ========================================================================
    
    private static Schema CreateConsultationSchema()
    {
        return new Schema
        {
            Type = Google.GenAI.Types.Type.OBJECT,
            Properties = new Dictionary<string, Schema>
            {
                ["document_type"] = new() { Type = Google.GenAI.Types.Type.STRING },
                ["ocr_confidence"] = new() { Type = Google.GenAI.Types.Type.NUMBER },
                ["patient_info"] = new()
                {
                    Type = Google.GenAI.Types.Type.OBJECT,
                    Properties = new Dictionary<string, Schema>
                    {
                        ["name"] = new() { Type = Google.GenAI.Types.Type.STRING },
                        ["age"] = new() { Type = Google.GenAI.Types.Type.STRING },
                        ["gender"] = new() { Type = Google.GenAI.Types.Type.STRING },
                        ["date_of_visit"] = new() { Type = Google.GenAI.Types.Type.STRING }
                    }
                },
                ["vitals"] = new()
                {
                    Type = Google.GenAI.Types.Type.OBJECT,
                    Properties = new Dictionary<string, Schema>
                    {
                        ["blood_pressure"] = new() { Type = Google.GenAI.Types.Type.STRING },
                        ["temperature"] = new() { Type = Google.GenAI.Types.Type.STRING },
                        ["pulse"] = new() { Type = Google.GenAI.Types.Type.STRING },
                        ["weight"] = new() { Type = Google.GenAI.Types.Type.STRING },
                        ["spo2"] = new() { Type = Google.GenAI.Types.Type.STRING }
                    }
                },
                ["chief_complaint"] = new() { Type = Google.GenAI.Types.Type.STRING },
                ["symptoms"] = new()
                {
                    Type = Google.GenAI.Types.Type.ARRAY,
                    Items = new Schema { Type = Google.GenAI.Types.Type.STRING }
                },
                ["diagnosis"] = new()
                {
                    Type = Google.GenAI.Types.Type.ARRAY,
                    Items = new Schema { Type = Google.GenAI.Types.Type.STRING }
                },
                ["clinical_notes"] = new() { Type = Google.GenAI.Types.Type.STRING }
            }
        };
    }
    
    private static Schema CreateLabResultSchema()
    {
        return new Schema
        {
            Type = Google.GenAI.Types.Type.OBJECT,
            Properties = new Dictionary<string, Schema>
            {
                ["lab_name"] = new() { Type = Google.GenAI.Types.Type.STRING },
                ["test_date"] = new() { Type = Google.GenAI.Types.Type.STRING },
                ["patient_name"] = new() { Type = Google.GenAI.Types.Type.STRING },
                ["parameters"] = new()
                {
                    Type = Google.GenAI.Types.Type.ARRAY,
                    Items = new Schema
                    {
                        Type = Google.GenAI.Types.Type.OBJECT,
                        Properties = new Dictionary<string, Schema>
                        {
                            ["test_name"] = new() { Type = Google.GenAI.Types.Type.STRING },
                            ["value"] = new() { Type = Google.GenAI.Types.Type.STRING },
                            ["unit"] = new() { Type = Google.GenAI.Types.Type.STRING },
                            ["reference_range"] = new() { Type = Google.GenAI.Types.Type.STRING },
                            ["flag"] = new() { Type = Google.GenAI.Types.Type.STRING }
                        }
                    }
                }
            }
        };
    }
    
    private static Schema CreatePrescriptionSchema()
    {
        return new Schema
        {
            Type = Google.GenAI.Types.Type.OBJECT,
            Properties = new Dictionary<string, Schema>
            {
                ["medicines"] = new()
                {
                    Type = Google.GenAI.Types.Type.ARRAY,
                    Items = new Schema
                    {
                        Type = Google.GenAI.Types.Type.OBJECT,
                        Properties = new Dictionary<string, Schema>
                        {
                            ["drug_name"] = new() { Type = Google.GenAI.Types.Type.STRING },
                            ["brand_name"] = new() { Type = Google.GenAI.Types.Type.STRING },
                            ["strength"] = new() { Type = Google.GenAI.Types.Type.STRING },
                            ["form"] = new() { Type = Google.GenAI.Types.Type.STRING },
                            ["frequency"] = new() { Type = Google.GenAI.Types.Type.STRING },
                            ["duration"] = new() { Type = Google.GenAI.Types.Type.STRING },
                            ["quantity"] = new() { Type = Google.GenAI.Types.Type.STRING },
                            ["instructions"] = new() { Type = Google.GenAI.Types.Type.STRING }
                        }
                    }
                },
                ["additional_instructions"] = new() { Type = Google.GenAI.Types.Type.STRING },
                ["diet_advice"] = new() { Type = Google.GenAI.Types.Type.STRING },
                ["follow_up"] = new() { Type = Google.GenAI.Types.Type.STRING }
            }
        };
    }
}

// ============================================================================
// DATA TRANSFER OBJECTS
// ============================================================================

public class ConsultationExtractedData
{
    [JsonPropertyName("document_type")]
    public string? DocumentType { get; set; }
    
    [JsonPropertyName("ocr_confidence")]
    public double? OcrConfidence { get; set; }
    
    [JsonPropertyName("patient_info")]
    public PatientInfoDto? PatientInfo { get; set; }
    
    [JsonPropertyName("vitals")]
    public VitalsDto? Vitals { get; set; }
    
    [JsonPropertyName("chief_complaint")]
    public string? ChiefComplaint { get; set; }
    
    [JsonPropertyName("symptoms")]
    public List<string> Symptoms { get; set; } = new();
    
    [JsonPropertyName("diagnosis")]
    public List<string> Diagnosis { get; set; } = new();
    
    [JsonPropertyName("clinical_notes")]
    public string? ClinicalNotes { get; set; }
}

public class PatientInfoDto
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
    
    [JsonPropertyName("age")]
    public string? Age { get; set; }
    
    [JsonPropertyName("gender")]
    public string? Gender { get; set; }
    
    [JsonPropertyName("date_of_visit")]
    public string? DateOfVisit { get; set; }
}

public class VitalsDto
{
    [JsonPropertyName("blood_pressure")]
    public string? BloodPressure { get; set; }
    
    [JsonPropertyName("temperature")]
    public string? Temperature { get; set; }
    
    [JsonPropertyName("pulse")]
    public string? Pulse { get; set; }
    
    [JsonPropertyName("weight")]
    public string? Weight { get; set; }
    
    [JsonPropertyName("spo2")]
    public string? SpO2 { get; set; }
}

public class LabResultExtractedData
{
    [JsonPropertyName("lab_name")]
    public string? LabName { get; set; }
    
    [JsonPropertyName("test_date")]
    public string? TestDate { get; set; }
    
    [JsonPropertyName("patient_name")]
    public string? PatientName { get; set; }
    
    [JsonPropertyName("parameters")]
    public List<LabParameterDto> Parameters { get; set; } = new();
}

public class LabParameterDto
{
    [JsonPropertyName("test_name")]
    public string? TestName { get; set; }
    
    [JsonPropertyName("value")]
    public string? Value { get; set; }
    
    [JsonPropertyName("unit")]
    public string? Unit { get; set; }
    
    [JsonPropertyName("reference_range")]
    public string? ReferenceRange { get; set; }
    
    [JsonPropertyName("flag")]
    public string? Flag { get; set; }  // Normal, High, Low, Critical
}

public class PrescriptionExtractedData
{
    [JsonPropertyName("medicines")]
    public List<MedicineDto> Medicines { get; set; } = new();
    
    [JsonPropertyName("additional_instructions")]
    public string? AdditionalInstructions { get; set; }
    
    [JsonPropertyName("diet_advice")]
    public string? DietAdvice { get; set; }
    
    [JsonPropertyName("follow_up")]
    public string? FollowUp { get; set; }
}

public class MedicineDto
{
    [JsonPropertyName("drug_name")]
    public string? DrugName { get; set; }
    
    [JsonPropertyName("brand_name")]
    public string? BrandName { get; set; }
    
    [JsonPropertyName("strength")]
    public string? Strength { get; set; }
    
    [JsonPropertyName("form")]
    public string? Form { get; set; }  // Tablet, Syrup, Injection
    
    [JsonPropertyName("frequency")]
    public string? Frequency { get; set; }  // "1-0-1", "BD", "TID"
    
    [JsonPropertyName("duration")]
    public string? Duration { get; set; }  // "5 days", "1 week"
    
    [JsonPropertyName("quantity")]
    public string? Quantity { get; set; }
    
    [JsonPropertyName("instructions")]
    public string? Instructions { get; set; }  // "After food", "Before bed"
    
    /// <summary>
    /// Normalized frequency for display (computed from raw frequency)
    /// </summary>
    [JsonIgnore]
    public string NormalizedFrequency => FrequencyMapper.Normalize(Frequency);
}

/// <summary>
/// Helper to normalize doctor shorthand to readable frequency
/// </summary>
public static class FrequencyMapper
{
    private static readonly Dictionary<string, string> FrequencyMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["1-0-1"] = "Morning and Night",
        ["1-1-1"] = "Three times daily",
        ["1-0-0"] = "Morning only",
        ["0-0-1"] = "Night only",
        ["0-1-0"] = "Afternoon only",
        ["1-1-0"] = "Morning and Afternoon",
        ["0-1-1"] = "Afternoon and Night",
        ["bd"] = "Twice daily",
        ["bid"] = "Twice daily",
        ["tid"] = "Three times daily",
        ["qid"] = "Four times daily",
        ["od"] = "Once daily",
        ["hs"] = "At bedtime",
        ["prn"] = "As needed",
        ["sos"] = "If needed",
        ["stat"] = "Immediately",
        ["ac"] = "Before meals",
        ["pc"] = "After meals"
    };
    
    public static string Normalize(string? frequency)
    {
        if (string.IsNullOrWhiteSpace(frequency))
            return "As directed";
        
        var normalized = frequency.Trim().ToLowerInvariant().Replace(" ", "");
        
        return FrequencyMap.TryGetValue(normalized, out var mapped) 
            ? mapped 
            : frequency;  // Return original if no mapping found
    }
}
