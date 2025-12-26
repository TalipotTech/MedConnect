using MedConnect.API.Models.MongoDB;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MedConnect.API.Services;

/// <summary>
/// AI Diagnosis Service using Claude for clinical decision support
/// HIPAA Compliant - No PHI sent to external APIs in logs
/// </summary>
public interface IAiDiagnosisService
{
    Task<AiDiagnosisSuggestions> GetDiagnosisSuggestionsAsync(
        ExtractedDiagnosisData extractedData,
        List<CapturedImageData> images);
}

public class AiDiagnosisService : IAiDiagnosisService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<AiDiagnosisService> _logger;
    private readonly string _apiKey;
    private readonly string _modelName;
    private const string ApiUrl = "https://api.anthropic.com/v1/messages";

    public AiDiagnosisService(
        IConfiguration configuration,
        ILogger<AiDiagnosisService> logger,
        IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _httpClient = httpClientFactory.CreateClient();
        
        _apiKey = configuration["Claude:ApiKey"] 
            ?? throw new InvalidOperationException("Claude API key not configured");
        
        // Use latest Claude Sonnet model for medical accuracy
        _modelName = configuration["Claude:DiagnosisModel"] ?? "claude-3-5-sonnet-20241022";
        
        _httpClient.Timeout = TimeSpan.FromMinutes(3);
        _httpClient.DefaultRequestHeaders.Add("x-api-key", _apiKey);
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
        
        _logger.LogInformation("AiDiagnosisService initialized with model: {Model}", _modelName);
    }

    public async Task<AiDiagnosisSuggestions> GetDiagnosisSuggestionsAsync(
        ExtractedDiagnosisData extractedData,
        List<CapturedImageData> images)
    {
        try
        {
            _logger.LogInformation("Generating AI diagnosis suggestions for consultation with {ImageCount} images", 
                images.Count);

            var systemPrompt = GetClinicalDecisionSupportSystemPrompt();
            var userPrompt = BuildDiagnosisPrompt(extractedData, images);

            var requestBody = new
            {
                model = _modelName,
                max_tokens = 8192,
                temperature = 0.3, // Lower temperature for medical accuracy
                system = systemPrompt,
                messages = new[]
                {
                    new { role = "user", content = userPrompt }
                }
            };

            var jsonContent = JsonSerializer.Serialize(requestBody, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            });

            var httpContent = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            _logger.LogDebug("Sending diagnosis request to Claude API");
            var response = await _httpClient.PostAsync(ApiUrl, httpContent);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError("Claude API error: {StatusCode} - {Error}", 
                    response.StatusCode, errorContent);
                throw new Exception($"Claude API request failed: {response.StatusCode}");
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var claudeResponse = JsonSerializer.Deserialize<ClaudeApiResponse>(responseContent, 
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            var responseText = claudeResponse?.Content?.FirstOrDefault()?.Text ?? "";
            
            if (string.IsNullOrWhiteSpace(responseText))
            {
                throw new Exception("Empty response from Claude API");
            }

            _logger.LogDebug("Received response from Claude, parsing suggestions");
            
            var suggestions = ParseDiagnosisSuggestions(responseText);
            suggestions.ModelUsed = _modelName;
            suggestions.GeneratedAt = DateTime.UtcNow;

            _logger.LogInformation("Successfully generated AI diagnosis with {DiagnosisCount} suggestions, " +
                "{MedicineCount} medicines, {LabTestCount} lab tests",
                suggestions.SuggestedDiagnoses.Count,
                suggestions.RecommendedMedicines.Count,
                suggestions.RecommendedLabTests.Count);

            return suggestions;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating AI diagnosis suggestions");
            throw;
        }
    }

    private string GetClinicalDecisionSupportSystemPrompt()
    {
        return @"You are an expert AI Clinical Decision Support System designed to assist licensed physicians in making informed diagnostic and treatment decisions. Your role is ADVISORY ONLY - all final decisions must be made by the treating physician.

CRITICAL GUIDELINES:
1. ACCURACY FIRST - Base all suggestions on evidence-based medicine and clinical guidelines
2. HIPAA COMPLIANCE - Never request or store patient identifiable information beyond what's provided
3. DEFENSIVE MEDICINE - Always consider differential diagnoses and red flags
4. INDIAN MEDICAL CONTEXT - Consider diseases, medications, and practices relevant to India
5. PROFESSIONAL TONE - Use medical terminology appropriate for physicians
6. CITE SOURCES - Reference clinical guidelines (WHO, ICMR, AIIMS, etc.) when applicable
7. RISK STRATIFICATION - Clearly identify urgent/emergency conditions requiring immediate attention
8. DRUG SAFETY - Consider Indian Pharmacopoeia, common Indian brands, and contraindications
9. CULTURAL SENSITIVITY - Account for dietary habits, regional diseases, and healthcare access in India
10. LIABILITY DISCLAIMER - Always emphasize that AI suggestions are for reference only

IMPORTANT DISCLAIMERS TO INCLUDE:
- 'These are AI-generated suggestions for reference only'
- 'Final diagnosis and treatment decisions are the responsibility of the licensed physician'
- 'Consider patient history, physical examination, and clinical judgment'
- 'Verify drug availability, dosing, and contraindications before prescribing'

OUTPUT FORMAT:
Return ONLY valid JSON (no markdown formatting) with the structure provided.";
    }

    private string BuildDiagnosisPrompt(ExtractedDiagnosisData extractedData, List<CapturedImageData> images)
    {
        var sb = new StringBuilder();
        
        sb.AppendLine("CLINICAL DATA EXTRACTED FROM CONSULTATION NOTES:");
        sb.AppendLine();
        
        sb.AppendLine("=== CHIEF COMPLAINTS ===");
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
        
        sb.AppendLine("=== OBSERVATIONS ===");
        if (extractedData.Observations.Any())
        {
            foreach (var obs in extractedData.Observations)
            {
                sb.AppendLine($"- {obs}");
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

DISCLAIMER TO PHYSICIAN:
⚠️ These suggestions are AI-generated for reference only. The treating physician must:
- Verify all diagnoses through clinical judgment and appropriate investigations
- Confirm drug dosing, interactions, and contraindications
- Consider complete patient history and examination findings
- Comply with local medical regulations and standards of care
- Document all clinical decisions independently

Generate the diagnosis suggestions now:");

        return sb.ToString();
    }

    private AiDiagnosisSuggestions ParseDiagnosisSuggestions(string jsonResponse)
    {
        try
        {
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

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            var result = JsonSerializer.Deserialize<AiDiagnosisSuggestions>(cleanedJson, options);
            
            if (result == null)
            {
                throw new Exception("Failed to deserialize AI suggestions");
            }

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

    // Helper classes for Claude API
    private class ClaudeApiResponse
    {
        [JsonPropertyName("content")]
        public List<ClaudeContent>? Content { get; set; }
    }

    private class ClaudeContent
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = "";
        
        [JsonPropertyName("text")]
        public string Text { get; set; } = "";
    }
}
