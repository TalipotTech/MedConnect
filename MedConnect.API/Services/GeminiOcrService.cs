using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Google.Apis.Auth.OAuth2;

namespace MedConnect.API.Services;

// DTOs for extracted data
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
    public string? Flag { get; set; }
}

public class PrescriptionExtractedData
{
    [JsonPropertyName("medicines")]
    public List<MedicineOcrDto> Medicines { get; set; } = new();
    
    [JsonPropertyName("additional_instructions")]
    public string? AdditionalInstructions { get; set; }
    
    [JsonPropertyName("diet_advice")]
    public string? DietAdvice { get; set; }
    
    [JsonPropertyName("follow_up")]
    public string? FollowUp { get; set; }
}

public class MedicineOcrDto
{
    [JsonPropertyName("drug_name")]
    public string? DrugName { get; set; }
    
    [JsonPropertyName("brand_name")]
    public string? BrandName { get; set; }
    
    [JsonPropertyName("strength")]
    public string? Strength { get; set; }
    
    [JsonPropertyName("form")]
    public string? Form { get; set; }
    
    [JsonPropertyName("frequency")]
    public string? Frequency { get; set; }
    
    [JsonPropertyName("duration")]
    public string? Duration { get; set; }
    
    [JsonPropertyName("quantity")]
    public string? Quantity { get; set; }
    
    [JsonPropertyName("instructions")]
    public string? Instructions { get; set; }
}

public class OcrProcessingResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string? RawText { get; set; }
    public string? ModelUsed { get; set; }
    public ConsultationExtractedData? ExtractedData { get; set; }
}

public interface IGeminiOcrService
{
    Task<ConsultationExtractedData> ExtractConsultationDataAsync(byte[] imageBytes, string contentType, string? model = null);
    Task<LabResultExtractedData> ExtractLabResultDataAsync(byte[] imageBytes, string contentType, string? model = null);
    Task<PrescriptionExtractedData> ExtractPrescriptionDataAsync(byte[] imageBytes, string contentType, string? model = null);
    Task<OcrProcessingResult> ProcessConsultationImageAsync(byte[] imageBytes, string contentType, string? model = null);
}

public class GeminiOcrService : IGeminiOcrService
{
    private readonly ILogger<GeminiOcrService> _logger;
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly string _projectId;
    private readonly string _location;
    private readonly string _model;
    private readonly double _temperature;
    private readonly int _maxRetries;
    
    public GeminiOcrService(
        IConfiguration configuration,
        ILogger<GeminiOcrService> logger,
        IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
        
        _projectId = configuration["GCP:ProjectId"] ?? throw new Exception("GCP:ProjectId not configured");
        _location = configuration["GCP:Location"] ?? "us-central1";
        _model = configuration["VertexAI:Model"] ?? "gemini-2.5-flash";
        _temperature = configuration.GetValue<double>("VertexAI:Temperature", 0.1);
        _maxRetries = configuration.GetValue<int>("VertexAI:MaxRetries", 3);
    }
    
    public async Task<ConsultationExtractedData> ExtractConsultationDataAsync(
        byte[] imageBytes,
        string contentType,
        string? model = null)
    {
        var selectedModel = model ?? _model;
        _logger.LogInformation("Starting consultation OCR extraction with model: {Model}", selectedModel);
        
        var systemPrompt = """
            You are an expert AI Medical Scribe and OCR specialist for analyzing 
            doctor's handwritten consultation notes.
            
            CRITICAL EXTRACTION RULES:
            1. ACCURACY OVER COMPLETENESS - If text is illegible, return null. Never guess.
            2. CLEAN DATA - Extract numbers without suffixes:
               - Age: "28" not "28yn" or "28 years" 
               - Vitals: "120/80" not "120/80 mmHg"
               - Remove units from numeric values in vitals
            3. CONTEXT AWARENESS - Distinguish Patient Name from Doctor Name by position.
            4. DATE FORMAT - Always use YYYY-MM-DD format.
            5. GENDER - Use single letter: "M", "F", or null.
            6. VITALS - Extract clean numeric values:
               - BP: "120/80" (no units)
               - Temp: "98.6" (no °F)
               - Pulse: "72" (no bpm or /mt)
               - Weight: "70" (no kg)
               - SPO2: "98" (no %)
            
            Return valid JSON with this structure:
            {
              "document_type": "consultation",
              "ocr_confidence": 0.85,
              "patient_info": {
                "name": "Patient Name",
                "age": "35",
                "gender": "M",
                "date_of_visit": "2024-01-15"
              },
              "vitals": {
                "blood_pressure": "120/80",
                "temperature": "98.6",
                "pulse": "72",
                "weight": "70",
                "spo2": "98"
              },
              "chief_complaint": "Fever and cough",
              "symptoms": ["fever", "cough", "body ache"],
              "diagnosis": ["Upper Respiratory Tract Infection"],
              "clinical_notes": "Patient presents with..."
            }
            """;
        
        var prompt = "Extract all medical information from this consultation note image.";
        
        var rawData = await ExtractDataAsync<ConsultationExtractedData>(
            imageBytes, 
            contentType, 
            systemPrompt, 
            prompt,
            selectedModel);
        
        // Clean and validate the extracted data
        return OcrDataValidator.CleanConsultationData(rawData);
    }
    
    public async Task<LabResultExtractedData> ExtractLabResultDataAsync(
        byte[] imageBytes,
        string contentType,
        string? model = null)
    {
        var selectedModel = model ?? _model;
        _logger.LogInformation("Starting lab result OCR extraction with model: {Model}", selectedModel);
        
        var systemPrompt = """
            You are an expert AI Lab Report Analyzer. Extract structured data from 
            medical laboratory reports.
            
            CRITICAL EXTRACTION RULES:
            1. CLEAN NUMERIC VALUES - Extract numbers without trailing text:
               - "13.1" not "13.1 g%" (put units in separate field)
               - "7400" not "7400 cells/cumm"
            2. PATIENT NAME - Extract exact name, handle OCR errors carefully.
            3. DATE FORMAT - Always use YYYY-MM-DD.
            4. TEST PARAMETERS - For each test:
               - test_name: Exact name from report (standardize common abbreviations)
               - value: Numeric value ONLY (no units)
               - unit: Unit in separate field (g%, mg/dL, cells/cumm, etc.)
               - reference_range: Normal range if visible
               - flag: "Normal", "High", "Low", "Critical", or null
            5. ACCURACY - If value or unit is unclear, use null.
            6. HANDLE VARIATIONS - Different labs use different formats, extract consistently.
            
            Return valid JSON with this structure:
            {
              "lab_name": "Lab Name",
              "test_date": "2024-01-15",
              "patient_name": "Patient Name",
              "parameters": [
                {
                  "test_name": "Hemoglobin",
                  "value": "14.2",
                  "unit": "g/dL",
                  "reference_range": "13-17",
                  "flag": "Normal"
                }
              ]
            }
            """;
        
        var prompt = "Extract all test results from this lab report.";
        
        var rawData = await ExtractDataAsync<LabResultExtractedData>(
            imageBytes,
            contentType,
            systemPrompt,
            prompt,
            selectedModel);
        
        // Clean and validate the extracted data
        return OcrDataValidator.CleanLabResultData(rawData);
    }
    
    public async Task<PrescriptionExtractedData> ExtractPrescriptionDataAsync(
        byte[] imageBytes,
        string contentType,
        string? model = null)
    {
        var selectedModel = model ?? _model;
        _logger.LogInformation("Starting prescription OCR extraction with model: {Model}", selectedModel);
        
        var systemPrompt = """
            You are an expert AI Medical Scribe specialized in reading prescriptions.
            
            CRITICAL EXTRACTION RULES:
            1. MEDICINE EXTRACTION - For each medication:
               - drug_name: Generic or brand name (clean, no extra text)
               - strength: Dosage with unit ("500mg", "10ml", "5%")
               - form: Tablet, Capsule, Syrup, Injection, etc.
               - frequency: Keep exact notation ("1-0-1", "BD", "TID", "1+0+1")
               - duration: "5 days", "2 weeks", "1 month"
               - instructions: "after food", "before sleep", "SOS", etc.
            2. CLEAN DATA - Remove OCR artifacts:
               - Fix obvious OCR errors in common drugs
               - "lubd" might be "1BD" or unclear - use null if uncertain
               - "Yul" in strength suggests OCR error - use null if unclear
               - Validate strength formats (number + unit)
            3. ACCURACY - If handwriting is illegible, use null rather than guess.
            4. SPECIAL NOTATIONS:
               - "SOS" = as needed
               - "BD" = twice daily
               - "TID" = three times daily
               - "QID" = four times daily
               - "1-0-1" = morning-afternoon-night pattern
            5. CONTEXT - Use medical knowledge to validate drug names:
               - Common antibiotics: Amoxicillin, Azithromycin
               - Pain relievers: Paracetamol, Ibuprofen
               - If uncertain, keep original OCR text
            
            Return valid JSON with this structure:
            {
              "medicines": [
                {
                  "drug_name": "Paracetamol",
                  "brand_name": "Crocin",
                  "strength": "500mg",
                  "form": "Tablet",
                  "frequency": "1-0-1",
                  "duration": "5 days",
                  "quantity": "10",
                  "instructions": "After food"
                }
              ],
              "additional_instructions": "Rest and plenty of fluids",
              "diet_advice": "Avoid spicy food",
              "follow_up": "If symptoms persist after 5 days"
            }
            """;
        
        var prompt = "Extract all medicines and instructions from this prescription.";
        
        var rawData = await ExtractDataAsync<PrescriptionExtractedData>(
            imageBytes,
            contentType,
            systemPrompt,
            prompt,
            selectedModel);
        
        // Clean and validate the extracted data
        return OcrDataValidator.CleanPrescriptionData(rawData);
    }
    
    private async Task<T> ExtractDataAsync<T>(
        byte[] imageBytes,
        string contentType,
        string systemPrompt,
        string userPrompt,
        string modelName) where T : new()
    {
        var retryCount = 0;
        Exception? lastException = null;
        
        while (retryCount < _maxRetries)
        {
            try
            {
                _logger.LogInformation("Calling Vertex AI Gemini API (attempt {Attempt}/{MaxRetries})", 
                    retryCount + 1, _maxRetries);
                
                // Get access token
                var accessToken = await GetAccessTokenAsync();
                
                // Prepare the API request
                var endpoint = $"https://{_location}-aiplatform.googleapis.com/v1/projects/{_projectId}/locations/{_location}/publishers/google/models/{modelName}:generateContent";
                
                var requestBody = BuildVertexAIRequest(imageBytes, contentType, systemPrompt, userPrompt);
                var jsonRequest = JsonSerializer.Serialize(requestBody, new JsonSerializerOptions 
                { 
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull 
                });
                
                // Make the HTTP request
                var httpClient = _httpClientFactory.CreateClient();
                httpClient.DefaultRequestHeaders.Authorization = 
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
                httpClient.Timeout = TimeSpan.FromSeconds(120);
                
                var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");
                var response = await httpClient.PostAsync(endpoint, content);
                
                var responseContent = await response.Content.ReadAsStringAsync();
                
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Vertex AI API error: {StatusCode} - {Response}", 
                        response.StatusCode, responseContent);
                    throw new Exception($"Vertex AI API returned {response.StatusCode}: {responseContent}");
                }
                
                // Parse response
                var result = ParseVertexAIResponse<T>(responseContent);
                
                _logger.LogInformation("✅ Successfully extracted data from Vertex AI Gemini");
                return result;
            }
            catch (Exception ex)
            {
                lastException = ex;
                retryCount++;
                
                _logger.LogWarning(ex, "Vertex AI API call failed (attempt {Attempt}/{MaxRetries})", 
                    retryCount, _maxRetries);
                
                if (retryCount < _maxRetries)
                {
                    var delayMs = (int)Math.Pow(2, retryCount) * 1000; // Exponential backoff
                    _logger.LogInformation("Retrying in {DelayMs}ms...", delayMs);
                    await Task.Delay(delayMs);
                }
            }
        }
        
        _logger.LogError(lastException, "Failed to extract data after {MaxRetries} attempts", _maxRetries);
        throw new Exception($"Failed to extract data after {_maxRetries} attempts", lastException);
    }
    
    private async Task<string> GetAccessTokenAsync()
    {
        try
        {
            var credential = await GoogleCredential.GetApplicationDefaultAsync();
            
            if (credential.IsCreateScopedRequired)
            {
                credential = credential.CreateScoped("https://www.googleapis.com/auth/cloud-platform");
            }
            
            var token = await credential.UnderlyingCredential.GetAccessTokenForRequestAsync();
            return token;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to obtain access token");
            throw new Exception("Failed to authenticate with Google Cloud", ex);
        }
    }
    
    private object BuildVertexAIRequest(byte[] imageBytes, string contentType, string systemPrompt, string userPrompt)
    {
        // Convert image to base64
        var base64Image = Convert.ToBase64String(imageBytes);
        
        // Determine MIME type
        var mimeType = contentType.ToLower() switch
        {
            "image/jpeg" or "image/jpg" => "image/jpeg",
            "image/png" => "image/png",
            "image/webp" => "image/webp",
            "image/gif" => "image/gif",
            _ => "image/jpeg"
        };
        
        return new
        {
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new object[]
                    {
                        new { text = systemPrompt },
                        new { text = userPrompt },
                        new
                        {
                            inline_data = new
                            {
                                mime_type = mimeType,
                                data = base64Image
                            }
                        }
                    }
                }
            },
            generation_config = new
            {
                temperature = _temperature,
                top_p = 0.95,
                top_k = 40,
                max_output_tokens = 8192,
                response_mime_type = "application/json"
            },
            safety_settings = new[]
            {
                new { category = "HARM_CATEGORY_HATE_SPEECH", threshold = "BLOCK_ONLY_HIGH" },
                new { category = "HARM_CATEGORY_DANGEROUS_CONTENT", threshold = "BLOCK_ONLY_HIGH" },
                new { category = "HARM_CATEGORY_SEXUALLY_EXPLICIT", threshold = "BLOCK_ONLY_HIGH" },
                new { category = "HARM_CATEGORY_HARASSMENT", threshold = "BLOCK_ONLY_HIGH" }
            }
        };
    }
    
    private T ParseVertexAIResponse<T>(string responseJson) where T : new()
    {
        try
        {
            var jsonDoc = JsonDocument.Parse(responseJson);
            
            // Navigate to the text content: candidates[0].content.parts[0].text
            if (jsonDoc.RootElement.TryGetProperty("candidates", out var candidates) &&
                candidates.GetArrayLength() > 0)
            {
                var firstCandidate = candidates[0];
                if (firstCandidate.TryGetProperty("content", out var content) &&
                    content.TryGetProperty("parts", out var parts) &&
                    parts.GetArrayLength() > 0)
                {
                    var firstPart = parts[0];
                    if (firstPart.TryGetProperty("text", out var text))
                    {
                        var extractedText = text.GetString();
                        if (string.IsNullOrWhiteSpace(extractedText))
                        {
                            _logger.LogWarning("Empty text response from Vertex AI");
                            return new T();
                        }
                        
                        // Clean the JSON text (remove markdown code blocks if present)
                        extractedText = CleanJsonResponse(extractedText);
                        
                        // Parse the extracted JSON
                        var options = new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true,
                            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                        };
                        
                        var result = JsonSerializer.Deserialize<T>(extractedText, options);
                        return result ?? new T();
                    }
                }
            }
            
            // Check for errors
            if (jsonDoc.RootElement.TryGetProperty("error", out var error))
            {
                var errorMessage = error.TryGetProperty("message", out var msg) 
                    ? msg.GetString() 
                    : "Unknown error";
                throw new Exception($"Vertex AI returned error: {errorMessage}");
            }
            
            _logger.LogWarning("Unexpected response format from Vertex AI");
            return new T();
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse Vertex AI response or extracted JSON");
            throw new Exception("Failed to parse OCR results", ex);
        }
    }
    
    public async Task<OcrProcessingResult> ProcessConsultationImageAsync(
        byte[] imageBytes,
        string contentType,
        string? model = null)
    {
        try
        {
            var extractedData = await ExtractConsultationDataAsync(imageBytes, contentType, model);
            
            return new OcrProcessingResult
            {
                Success = true,
                ExtractedData = extractedData,
                ModelUsed = model ?? _model,
                RawText = $"Extracted consultation data with {extractedData?.Diagnosis?.Count ?? 0} diagnoses and {extractedData?.Symptoms?.Count ?? 0} symptoms"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process consultation image");
            return new OcrProcessingResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }
    
    private static string CleanJsonResponse(string jsonText)
    {
        // Remove markdown code blocks if present
        jsonText = jsonText.Trim();
        
        if (jsonText.StartsWith("```json"))
        {
            jsonText = jsonText[7..]; // Remove ```json
        }
        else if (jsonText.StartsWith("```"))
        {
            jsonText = jsonText[3..]; // Remove ```
        }
        
        if (jsonText.EndsWith("```"))
        {
            jsonText = jsonText[..^3]; // Remove trailing ```
        }
        
        return jsonText.Trim();
    }
}
