using MedConnect.API.Models.MongoDB;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Google.Apis.Auth.OAuth2;

namespace MedConnect.API.Services;

/// <summary>
/// Clinical Decision Support using Vertex AI Gemini via HTTP API
/// HIPAA Compliant - No PHI sent to external APIs in logs
/// </summary>
public class GeminiDiagnosisService : IAiDiagnosisService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<GeminiDiagnosisService> _logger;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly string _projectId;
    private readonly string _location;
    private readonly string _model;

    public GeminiDiagnosisService(
        IConfiguration configuration,
        ILogger<GeminiDiagnosisService> logger,
        IHttpClientFactory httpClientFactory)
    {
        _configuration = configuration;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
        
        _projectId = configuration["GCP:ProjectId"] 
            ?? throw new InvalidOperationException("GCP ProjectId not configured");
        _location = configuration["GCP:Location"] ?? "us-central1";
        _model = configuration["VertexAI:FlashModel"] ?? "gemini-2.5-flash";
        
        _logger.LogInformation("GeminiDiagnosisService initialized with model: {Model}", _model);
    }

    public async Task<AiDiagnosisSuggestions> GetDiagnosisSuggestionsAsync(
        ExtractedDiagnosisData extractedData,
        List<CapturedImageData> images)
    {
        try
        {
            _logger.LogInformation("Generating AI diagnosis suggestions using Gemini for consultation with {ImageCount} images", 
                images.Count);

            var systemPrompt = GetClinicalDecisionSupportSystemPrompt();
            var userPrompt = BuildDiagnosisPrompt(extractedData, images);
            
            // Get access token
            var accessToken = await GetAccessTokenAsync();
            
            // Prepare the API request
            var endpoint = $"https://{_location}-aiplatform.googleapis.com/v1/projects/{_projectId}/locations/{_location}/publishers/google/models/{_model}:generateContent";
            
            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new[]
                        {
                            new { text = $"{systemPrompt}\n\n{userPrompt}" }
                        }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.2,
                    maxOutputTokens = 8192,
                    topP = 0.95,
                    topK = 40
                }
            };
            
            var jsonRequest = JsonSerializer.Serialize(requestBody, new JsonSerializerOptions 
            { 
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull 
            });
            
            // Make the HTTP request
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.DefaultRequestHeaders.Authorization = 
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
            httpClient.Timeout = TimeSpan.FromMinutes(3);
            
            var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");
            
            _logger.LogDebug("Sending diagnosis request to Vertex AI Gemini");
            var response = await httpClient.PostAsync(endpoint, content);
            
            var responseContent = await response.Content.ReadAsStringAsync();
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Vertex AI API error: {StatusCode} - {Response}", 
                    response.StatusCode, responseContent);
                throw new Exception($"Vertex AI API returned {response.StatusCode}: {responseContent}");
            }

            // Parse response
            var geminiResponse = JsonSerializer.Deserialize<GeminiResponse>(responseContent);
            var responseText = geminiResponse?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text ?? "";
                
            if (string.IsNullOrWhiteSpace(responseText))
            {
                _logger.LogError("Empty response from Gemini API. Full response: {Response}", responseContent);
                throw new Exception("Empty response from Gemini API");
            }

            _logger.LogInformation("✅ Successfully generated AI diagnosis suggestions using Gemini");
            _logger.LogDebug("Gemini response text (first 1000 chars): {ResponseText}", 
                responseText.Substring(0, Math.Min(1000, responseText.Length)));

            return ParseDiagnosisSuggestions(responseText);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating AI diagnosis suggestions with Gemini");
            throw;
        }
    }

    private async Task<string> GetAccessTokenAsync()
    {
        GoogleCredential credential;

        if (_configuration.GetValue<bool>("GCP:UseApplicationDefaultCredentials"))
        {
            credential = await GoogleCredential.GetApplicationDefaultAsync();
        }
        else
        {
            var keyPath = _configuration["GCP:ServiceAccountKeyPath"];
            if (string.IsNullOrEmpty(keyPath))
            {
                throw new InvalidOperationException("GCP service account key path not configured");
            }

            using var stream = new FileStream(keyPath, FileMode.Open, FileAccess.Read);
            credential = GoogleCredential.FromStream(stream);
        }

        credential = credential.CreateScoped(new[] { "https://www.googleapis.com/auth/cloud-platform" });

        var token = await credential.UnderlyingCredential.GetAccessTokenForRequestAsync();
        return token ?? throw new InvalidOperationException("Failed to get access token");
    }

    private string GetClinicalDecisionSupportSystemPrompt()
    {
        return @"You are an expert Clinical Decision Support System designed to assist physicians in India with diagnostic and treatment recommendations.

CORE PRINCIPLES:
1. Evidence-Based Medicine: Base all recommendations on current medical guidelines and best practices
2. Indian Healthcare Context: Consider local disease epidemiology (dengue, malaria, TB, typhoid, etc.)
3. Defensive Medicine: Err on the side of caution, identify red flags requiring immediate attention
4. Medication Availability: Suggest medications commonly available in Indian pharmacies
5. Cost-Effectiveness: Balance treatment efficacy with affordability when appropriate
6. HIPAA Compliance: Maintain patient privacy and data security

DIAGNOSTIC APPROACH:
- Analyze symptoms, vital signs, and examination findings systematically
- Consider differential diagnoses based on probability and severity
- Identify critical findings that require immediate intervention
- Suggest appropriate investigations to confirm or rule out diagnoses

TREATMENT RECOMMENDATIONS:
- Use generic drug names with common Indian brand names
- Provide evidence-based dosing regimens
- Include precautions, contraindications, and drug interactions
- Prioritize safety and efficacy

LAB TEST PRIORITIZATION:
- Urgent: Life-threatening conditions, immediate results needed
- High: Significantly impacts treatment decisions, results needed within 24-48 hours
- Routine: Important but not urgent, can wait 3-5 days

OUTPUT FORMAT:
- Provide structured JSON output only
- Include confidence scores for diagnostic certainty
- Clearly state clinical reasoning
- Highlight red flags and urgent concerns
- Provide specific follow-up recommendations

MEDICAL DISCLAIMER:
All AI-generated recommendations are for reference purposes only. The treating physician must exercise independent clinical judgment, verify all information, and make final treatment decisions based on complete patient assessment.";
    }

    private string BuildDiagnosisPrompt(ExtractedDiagnosisData extractedData, List<CapturedImageData> images)
    {
        var sb = new StringBuilder();
        
        sb.AppendLine("=== PATIENT CLINICAL DATA ===");
        sb.AppendLine();
        
        sb.AppendLine("=== CHIEF COMPLAINT ===");
        if (extractedData.ChiefComplaints.Any())
        {
            foreach (var complaint in extractedData.ChiefComplaints)
            {
                sb.AppendLine($"- {complaint}");
            }
        }
        else
        {
            sb.AppendLine("Not documented");
        }
        sb.AppendLine();
        
        sb.AppendLine("=== SYMPTOMS ===");
        if (extractedData.Symptoms.Any())
        {
            foreach (var symptom in extractedData.Symptoms)
            {
                sb.AppendLine($"- {symptom}");
            }
        }
        else
        {
            sb.AppendLine("Not documented");
        }
        sb.AppendLine();
        
        sb.AppendLine("=== VITAL SIGNS ===");
        if (extractedData.Vitals.Any())
        {
            foreach (var vital in extractedData.Vitals)
            {
                sb.AppendLine($"{vital.Key}: {vital.Value}");
            }
        }
        else
        {
            sb.AppendLine("Not documented");
        }
        sb.AppendLine();
        
        sb.AppendLine("=== PHYSICAL EXAMINATION ===");
        if (extractedData.PhysicalExamination.Any())
        {
            foreach (var exam in extractedData.PhysicalExamination)
            {
                sb.AppendLine($"{exam.Key}: {exam.Value}");
            }
        }
        else
        {
            sb.AppendLine("Not documented");
        }
        sb.AppendLine();
        
        sb.AppendLine("=== PRELIMINARY DIAGNOSIS (Doctor's Initial Assessment) ===");
        if (extractedData.PreliminaryDiagnosis.Any())
        {
            foreach (var diag in extractedData.PreliminaryDiagnosis)
            {
                sb.AppendLine($"- {diag}");
            }
        }
        else
        {
            sb.AppendLine("Not documented");
        }
        sb.AppendLine();
        
        sb.AppendLine($"=== OCR DATA FROM {images.Count} IMAGE(S) ===");
        for (int i = 0; i < images.Count; i++)
        {
            var image = images[i];
            sb.AppendLine($"Image {i + 1} ({image.ImageType}):");
            if (image.OcrResult != null)
            {
                sb.AppendLine($"OCR Confidence: {image.OcrResult.Confidence:P1}");
                if (!string.IsNullOrWhiteSpace(image.OcrResult.RawText))
                {
                    sb.AppendLine($"Extracted Text: {image.OcrResult.RawText}");
                }
            }
            sb.AppendLine();
        }
        
        sb.AppendLine(@"

Based on the above clinical data, provide comprehensive diagnostic and treatment suggestions in the following JSON format:

{
  ""confidence_score"": 0.85,
  ""suggested_diagnoses"": [
    {
      ""diagnosis_name"": ""Primary diagnosis"",
      ""icd_10_code"": ""A00.0"",
      ""confidence"": 0.9,
      ""reasoning"": ""Clinical reasoning based on symptoms, vitals, and examination"",
      ""differential_diagnoses"": [""Alternative diagnosis 1"", ""Alternative diagnosis 2""]
    }
  ],
  ""recommended_medicines"": [
    {
      ""medicine_name"": ""Paracetamol"",
      ""generic_name"": ""Acetaminophen"",
      ""dosage"": ""500mg"",
      ""frequency"": ""TID (Three times daily)"",
      ""duration"": ""5 days"",
      ""route"": ""Oral"",
      ""rationale"": ""For fever and pain management"",
      ""precautions"": [""Monitor liver function"", ""Avoid alcohol""],
      ""contraindications"": [""Severe liver disease"", ""Allergy to paracetamol""]
    }
  ],
  ""recommended_lab_tests"": [
    {
      ""test_name"": ""Complete Blood Count (CBC)"",
      ""test_type"": ""Hematology"",
      ""priority"": ""High"",
      ""reason"": ""To assess infection and anemia"",
      ""expected_turnaround"": ""24 hours""
    }
  ],
  ""recommended_procedures"": [
    {
      ""procedure_name"": ""Chest X-Ray"",
      ""procedure_type"": ""Imaging"",
      ""priority"": ""Routine"",
      ""reason"": ""To rule out pneumonia"",
      ""specialist_referral"": null
    }
  ],
  ""clinical_reasoning"": ""Detailed explanation of diagnostic approach and treatment rationale"",
  ""red_flags"": [""Warning sign 1 requiring immediate attention"", ""Critical finding 2""],
  ""follow_up_recommendations"": ""Follow up in 3 days if symptoms persist. Return immediately if [specific conditions]. Review lab results when available.""
}

IMPORTANT INSTRUCTIONS:
1. Provide 2-4 differential diagnoses ranked by likelihood
2. Suggest evidence-based medications commonly available in India
3. Include dosing appropriate for adults (adjust if patient age is specified)
4. Prioritize lab tests (Urgent, High, Routine) based on clinical urgency
5. Identify RED FLAGS that require immediate medical attention
6. Consider Indian disease epidemiology (dengue, malaria, TB, etc.)
7. Use generic names with common Indian brand names when relevant
8. Include appropriate precautions and contraindications
9. Provide clear follow-up recommendations
10. Return ONLY the JSON object, no additional text or markdown formatting

Generate the diagnosis suggestions now:");

        return sb.ToString();
    }

    private AiDiagnosisSuggestions ParseDiagnosisSuggestions(string jsonResponse)
    {
        try
        {
            _logger.LogInformation("Parsing AI diagnosis response (length: {Length} chars)", jsonResponse.Length);
            
            // Clean the response - remove markdown formatting if present
            var cleanedJson = jsonResponse.Trim();
            if (cleanedJson.StartsWith("```json"))
            {
                cleanedJson = cleanedJson.Substring(7);
            }
            if (cleanedJson.StartsWith("```"))
            {
                cleanedJson = cleanedJson.Substring(3);
            }
            if (cleanedJson.EndsWith("```"))
            {
                cleanedJson = cleanedJson.Substring(0, cleanedJson.Length - 3);
            }
            cleanedJson = cleanedJson.Trim();

            _logger.LogDebug("Cleaned JSON (first 500 chars): {Json}", 
                cleanedJson.Substring(0, Math.Min(500, cleanedJson.Length)));

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var result = JsonSerializer.Deserialize<AiDiagnosisSuggestions>(cleanedJson, options);
            
            if (result == null)
            {
                _logger.LogError("Deserialization returned null. JSON: {Json}", 
                    cleanedJson.Substring(0, Math.Min(1000, cleanedJson.Length)));
                throw new Exception("Failed to deserialize AI suggestions");
            }

            _logger.LogInformation("Successfully parsed AI suggestions: {DiagnosesCount} diagnoses, {MedicinesCount} medicines",
                result.SuggestedDiagnoses?.Count ?? 0,
                result.RecommendedMedicines?.Count ?? 0);

            return result;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse AI diagnosis suggestions. Response: {Response}", 
                jsonResponse.Substring(0, Math.Min(500, jsonResponse.Length)));
            
            // Return a safe fallback with error information
            return new AiDiagnosisSuggestions
            {
                ConfidenceScore = 0.0,
                ClinicalReasoning = "Error parsing AI response. Please review manually.",
                RedFlags = new List<string> { "AI parsing error - manual review required" }
            };
        }
    }

    // Helper classes for Gemini API response
    private class GeminiResponse
    {
        [JsonPropertyName("candidates")]
        public List<GeminiCandidate>? Candidates { get; set; }
    }

    private class GeminiCandidate
    {
        [JsonPropertyName("content")]
        public GeminiContent? Content { get; set; }
    }

    private class GeminiContent
    {
        [JsonPropertyName("parts")]
        public List<GeminiPart>? Parts { get; set; }
    }

    private class GeminiPart
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = "";
    }
}
