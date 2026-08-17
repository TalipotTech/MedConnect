using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Suhamai.Api.Data.Mongo;

namespace Suhamai.Api.Services;

/// <summary>
/// Gemini OCR Service using Google Vertex AI
/// Supports Gemini 2.5 Flash and Pro models
/// </summary>
public interface IGeminiOcrService
{
    Task<OcrServiceResult> ExtractPrescriptionAsync(byte[] imageBytes, bool useProModel = false);
}

public class GeminiOcrService : IGeminiOcrService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GeminiOcrService> _logger;
    
    private const string FLASH_MODEL = "gemini-2.5-flash";
    private const string PRO_MODEL = "gemini-2.5-pro";
    private const double CONFIDENCE_THRESHOLD = 0.85;

    public GeminiOcrService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<GeminiOcrService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<OcrServiceResult> ExtractPrescriptionAsync(byte[] imageBytes, bool useProModel = false)
    {
        var model = useProModel ? PRO_MODEL : FLASH_MODEL;
        
        try
        {
            _logger.LogInformation("Starting OCR with model: {Model}", model);
            
            var result = await CallGeminiApiAsync(imageBytes, model);
            
            // If Flash model has low confidence, retry with Pro
            if (!useProModel && result.Success && result.Confidence < CONFIDENCE_THRESHOLD)
            {
                _logger.LogInformation("Low confidence ({Confidence}), retrying with Pro model", result.Confidence);
                return await ExtractPrescriptionAsync(imageBytes, useProModel: true);
            }
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OCR extraction failed with model {Model}", model);
            
            // Fallback to Pro model on Flash failure
            if (!useProModel)
            {
                _logger.LogInformation("Falling back to Pro model due to error");
                return await ExtractPrescriptionAsync(imageBytes, useProModel: true);
            }
            
            return OcrServiceResult.Failure($"OCR failed: {ex.Message}");
        }
    }

    private async Task<OcrServiceResult> CallGeminiApiAsync(byte[] imageBytes, string model)
    {
        var projectId = _configuration["VertexAI:ProjectId"] 
            ?? Environment.GetEnvironmentVariable("GCP_PROJECT_ID");
        var location = _configuration["VertexAI:Location"] ?? "asia-south1";
        
        if (string.IsNullOrEmpty(projectId))
        {
            return OcrServiceResult.Failure("GCP Project ID not configured");
        }

        var base64Image = Convert.ToBase64String(imageBytes);
        var mimeType = DetectMimeType(imageBytes);

        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new object[]
                    {
                        new { text = GetOcrPrompt() },
                        new
                        {
                            inlineData = new
                            {
                                mimeType = mimeType,
                                data = base64Image
                            }
                        }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 0.1,
                maxOutputTokens = 4096,
                responseMimeType = "application/json"
            },
            safetySettings = new[]
            {
                new { category = "HARM_CATEGORY_MEDICAL", threshold = "BLOCK_NONE" }
            }
        };

        var url = $"https://{location}-aiplatform.googleapis.com/v1/projects/{projectId}/locations/{location}/publishers/google/models/{model}:generateContent";

        var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Content = new StringContent(
            JsonSerializer.Serialize(requestBody), 
            Encoding.UTF8, 
            "application/json"
        );

        // Add authentication (uses default credentials in GCP)
        var accessToken = await GetAccessTokenAsync();
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

        var response = await _httpClient.SendAsync(request);
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Gemini API error: {StatusCode} - {Content}", response.StatusCode, responseContent);
            return OcrServiceResult.Failure($"API error: {response.StatusCode}");
        }

        return ParseGeminiResponse(responseContent, model);
    }

    private OcrServiceResult ParseGeminiResponse(string responseContent, string model)
    {
        try
        {
            var geminiResponse = JsonSerializer.Deserialize<GeminiResponse>(responseContent, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            var textContent = geminiResponse?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text;

            if (string.IsNullOrEmpty(textContent))
            {
                return OcrServiceResult.Failure("No content extracted from image");
            }

            // Clean JSON if wrapped in markdown
            textContent = CleanJsonResponse(textContent);

            var extractedData = JsonSerializer.Deserialize<ExtractedPrescriptionData>(textContent, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (extractedData == null)
            {
                return OcrServiceResult.Failure("Failed to parse prescription data");
            }

            // Calculate confidence based on extracted fields
            var confidence = CalculateConfidence(extractedData);

            return new OcrServiceResult
            {
                Success = true,
                Model = model,
                Confidence = confidence,
                ExtractedData = extractedData,
                RawText = textContent
            };
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse Gemini response as JSON");
            return OcrServiceResult.Failure("Failed to parse AI response");
        }
    }

    private string GetOcrPrompt()
    {
        return @"You are a medical prescription OCR assistant. Analyze this prescription image and extract all information in the following JSON format:

{
  ""patientName"": ""string or null"",
  ""patientAge"": ""string or null"",
  ""patientGender"": ""string or null"",
  ""doctorName"": ""string or null"",
  ""doctorSpecialty"": ""string or null"",
  ""clinicName"": ""string or null"",
  ""clinicAddress"": ""string or null"",
  ""prescriptionDate"": ""YYYY-MM-DD or null"",
  ""diagnosis"": ""string or null"",
  ""medications"": [
    {
      ""name"": ""medicine brand name"",
      ""genericName"": ""generic/salt name if visible"",
      ""strength"": ""e.g., 500mg, 10mg/5ml"",
      ""dosage"": ""e.g., 1 tablet, 5ml"",
      ""frequency"": ""e.g., twice daily, every 8 hours"",
      ""duration"": ""e.g., 5 days, 1 week"",
      ""timing"": ""e.g., before meals, after food, bedtime"",
      ""quantity"": ""number of units prescribed"",
      ""instructions"": ""any special instructions""
    }
  ],
  ""labTests"": [""list of tests if prescribed""],
  ""followUp"": ""follow-up instructions if mentioned""
}

Important instructions:
1. Extract ALL medications visible in the prescription
2. For handwritten text, make your best interpretation
3. If a field is not visible or unclear, set it to null
4. Include dosage instructions exactly as written
5. Identify generic names when visible (in parentheses or below brand name)
6. Return ONLY valid JSON, no markdown or additional text
7. For Indian prescriptions, look for:
   - Rx symbol
   - Medicine names with strength
   - Frequency in Hindi/English (e.g., ""1-0-1"" means morning-afternoon-night)
   - Duration markers (e.g., ""x 5 days"")";
    }

    private double CalculateConfidence(ExtractedPrescriptionData data)
    {
        var score = 0.0;
        var totalChecks = 5.0;

        // Check key fields
        if (!string.IsNullOrEmpty(data.DoctorName)) score += 1;
        if (!string.IsNullOrEmpty(data.PatientName)) score += 1;
        if (data.Medications?.Any() == true) score += 1;
        if (data.Medications?.Any(m => !string.IsNullOrEmpty(m.Strength)) == true) score += 1;
        if (data.Medications?.Any(m => !string.IsNullOrEmpty(m.Frequency)) == true) score += 1;

        return score / totalChecks;
    }

    private string CleanJsonResponse(string text)
    {
        // Remove markdown code blocks if present
        if (text.StartsWith("```json"))
        {
            text = text.Substring(7);
        }
        else if (text.StartsWith("```"))
        {
            text = text.Substring(3);
        }
        
        if (text.EndsWith("```"))
        {
            text = text.Substring(0, text.Length - 3);
        }
        
        return text.Trim();
    }

    private async Task<string> GetAccessTokenAsync()
    {
        // In GCP environment, use default credentials
        // For local dev, use service account key
        var credential = await Google.Apis.Auth.OAuth2.GoogleCredential.GetApplicationDefaultAsync();
        var token = await credential.UnderlyingCredential.GetAccessTokenForRequestAsync();
        return token;
    }

    private string DetectMimeType(byte[] imageBytes)
    {
        if (imageBytes.Length >= 2)
        {
            if (imageBytes[0] == 0xFF && imageBytes[1] == 0xD8) return "image/jpeg";
            if (imageBytes[0] == 0x89 && imageBytes[1] == 0x50) return "image/png";
            if (imageBytes[0] == 0x47 && imageBytes[1] == 0x49) return "image/gif";
            if (imageBytes[0] == 0x52 && imageBytes[1] == 0x49) return "image/webp";
        }
        return "image/jpeg";
    }
}

// ============================================
// MODELS
// ============================================

public class OcrServiceResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public string? Model { get; set; }
    public double Confidence { get; set; }
    public ExtractedPrescriptionData? ExtractedData { get; set; }
    public string? RawText { get; set; }

    public static OcrServiceResult Failure(string error) => new() { Success = false, Error = error };
}

public class GeminiResponse
{
    public List<GeminiCandidate>? Candidates { get; set; }
}

public class GeminiCandidate
{
    public GeminiContent? Content { get; set; }
}

public class GeminiContent
{
    public List<GeminiPart>? Parts { get; set; }
}

public class GeminiPart
{
    public string? Text { get; set; }
}
