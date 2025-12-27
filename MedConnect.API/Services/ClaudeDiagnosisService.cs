using MedConnect.API.Models.MongoDB;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MedConnect.API.Services;

/// <summary>
/// Clinical Decision Support using Claude 3.5 Sonnet via Anthropic API
/// HIPAA Compliant - No PHI sent to external APIs in logs
/// Parallel implementation for model comparison with Gemini
/// </summary>
public class ClaudeDiagnosisService : IAiDiagnosisService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<ClaudeDiagnosisService> _logger;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly string _apiKey;
    private readonly string _model;

    public ClaudeDiagnosisService(
        IConfiguration configuration,
        ILogger<ClaudeDiagnosisService> logger,
        IHttpClientFactory httpClientFactory)
    {
        _configuration = configuration;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
        
        _apiKey = configuration["Claude:ApiKey"] 
            ?? throw new InvalidOperationException("Claude API Key not configured");
        _model = configuration["Claude:DiagnosisModel"] ?? "claude-3-5-sonnet-20241022";
        
        _logger.LogInformation("ClaudeDiagnosisService initialized with model: {Model}", _model);
    }

    public async Task<AiDiagnosisSuggestions> GetDiagnosisSuggestionsAsync(
        ExtractedDiagnosisData extractedData,
        List<CapturedImageData> images)
    {
        try
        {
            _logger.LogInformation("Generating AI diagnosis suggestions using Claude for consultation with {ImageCount} images", 
                images.Count);

            var systemPrompt = GetClinicalDecisionSupportSystemPrompt();
            var userPrompt = BuildDiagnosisPrompt(extractedData, images);
            
            // Prepare the API request for Claude
            var endpoint = "https://api.anthropic.com/v1/messages";
            
            var requestBody = new
            {
                model = _model,
                max_tokens = 8192,
                temperature = 0.2,
                system = systemPrompt,
                messages = new[]
                {
                    new
                    {
                        role = "user",
                        content = userPrompt
                    }
                }
            };
            
            var jsonRequest = JsonSerializer.Serialize(requestBody, new JsonSerializerOptions 
            { 
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull 
            });
            
            // Make the HTTP request
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.DefaultRequestHeaders.Add("x-api-key", _apiKey);
            httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
            httpClient.Timeout = TimeSpan.FromMinutes(3);
            
            var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");
            
            _logger.LogDebug("Sending diagnosis request to Claude API");
            var response = await httpClient.PostAsync(endpoint, content);
            
            var responseContent = await response.Content.ReadAsStringAsync();
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Claude API error: {StatusCode} - {Response}", 
                    response.StatusCode, responseContent);
                throw new InvalidOperationException($"Claude API error: {response.StatusCode}");
            }
            
            // Parse Claude response
            var claudeResponse = JsonSerializer.Deserialize<ClaudeApiResponse>(responseContent, 
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            
            if (claudeResponse?.Content == null || claudeResponse.Content.Length == 0)
            {
                throw new InvalidOperationException("Empty response from Claude API");
            }
            
            var responseText = claudeResponse.Content[0].Text;
            
            _logger.LogDebug("Raw Claude response received, parsing JSON");
            
            // Extract JSON from response (Claude sometimes wraps it in markdown)
            var jsonText = ExtractJsonFromResponse(responseText);
            
            // Parse the diagnosis suggestions
            var suggestions = JsonSerializer.Deserialize<AiDiagnosisSuggestions>(jsonText,
                new JsonSerializerOptions 
                { 
                    PropertyNameCaseInsensitive = true,
                    PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
                });
            
            if (suggestions == null)
            {
                throw new InvalidOperationException("Failed to parse diagnosis suggestions from Claude");
            }
            
            // Set model metadata
            suggestions.ModelUsed = $"claude/{_model}";
            suggestions.GeneratedAt = DateTime.UtcNow;
            
            _logger.LogInformation("Successfully generated diagnosis suggestions using Claude");
            
            return suggestions;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating diagnosis suggestions with Claude");
            throw;
        }
    }

    private string GetClinicalDecisionSupportSystemPrompt()
    {
        return @"You are an expert Clinical Decision Support System (CDSS) AI assistant designed to help doctors make informed diagnostic and treatment decisions. 

CRITICAL REQUIREMENTS:
1. Your suggestions are for CLINICAL DECISION SUPPORT ONLY - the final diagnosis and treatment decisions must be made by licensed healthcare professionals
2. Consider patient safety as the highest priority
3. Base recommendations on current medical evidence and clinical guidelines
4. Flag any critical findings that require immediate attention
5. Acknowledge diagnostic uncertainty and provide differential diagnoses when appropriate
6. Consider contraindications, drug interactions, and patient-specific factors

MEDICAL EXPERTISE AREAS:
- Differential diagnosis based on symptoms, signs, and test results
- Evidence-based treatment recommendations
- Laboratory test interpretation and recommendations
- Imaging study recommendations
- Medication selection considering efficacy, safety, and drug interactions
- Procedure recommendations based on clinical indications
- Risk stratification and prognosis assessment

OUTPUT FORMAT:
You must respond with a valid JSON object following this exact structure:
{
  ""suggested_diagnoses"": [
    {
      ""diagnosis_name"": ""string"",
      ""icd_10_code"": ""string"",
      ""confidence_level"": ""high|moderate|low"",
      ""clinical_reasoning"": ""string"",
      ""severity"": ""critical|high|moderate|low"",
      ""red_flags"": [""string""],
      ""differential_diagnoses"": [""string""]
    }
  ],
  ""recommended_medicines"": [
    {
      ""medicine_name"": ""string"",
      ""generic_name"": ""string"",
      ""dosage"": ""string"",
      ""frequency"": ""string"",
      ""duration"": ""string"",
      ""route"": ""string"",
      ""indication"": ""string"",
      ""contraindications"": [""string""],
      ""drug_interactions"": [""string""],
      ""monitoring_required"": [""string""],
      ""priority"": ""high|moderate|low""
    }
  ],
  ""recommended_lab_tests"": [
    {
      ""test_name"": ""string"",
      ""test_code"": ""string"",
      ""clinical_indication"": ""string"",
      ""priority"": ""urgent|routine|follow_up"",
      ""expected_findings"": ""string"",
      ""timing"": ""string""
    }
  ],
  ""recommended_procedures"": [
    {
      ""procedure_name"": ""string"",
      ""procedure_code"": ""string"",
      ""clinical_indication"": ""string"",
      ""urgency"": ""immediate|urgent|elective"",
      ""expected_benefit"": ""string"",
      ""risks"": [""string""],
      ""alternatives"": [""string""]
    }
  ],
  ""clinical_summary"": ""string"",
  ""critical_alerts"": [""string""],
  ""follow_up_recommendations"": ""string"",
  ""confidence_score"": 0.0-1.0
}

IMPORTANT: Return ONLY the JSON object, no markdown formatting, no explanations outside the JSON.";
    }

    private string BuildDiagnosisPrompt(ExtractedDiagnosisData extractedData, List<CapturedImageData> images)
    {
        var prompt = new StringBuilder();
        prompt.AppendLine("Please analyze the following clinical information and provide evidence-based diagnostic and treatment recommendations:");
        prompt.AppendLine();
        
        // Chief Complaints
        if (extractedData.ChiefComplaints?.Any() == true)
        {
            prompt.AppendLine("CHIEF COMPLAINTS:");
            foreach (var complaint in extractedData.ChiefComplaints)
            {
                prompt.AppendLine($"- {complaint}");
            }
            prompt.AppendLine();
        }
        
        // Observations
        if (extractedData.Observations?.Any() == true)
        {
            prompt.AppendLine("CLINICAL OBSERVATIONS:");
            foreach (var observation in extractedData.Observations)
            {
                prompt.AppendLine($"- {observation}");
            }
            prompt.AppendLine();
        }
        
        // Symptoms
        if (extractedData.Symptoms?.Any() == true)
        {
            prompt.AppendLine("PRESENTING SYMPTOMS:");
            foreach (var symptom in extractedData.Symptoms)
            {
                prompt.AppendLine($"- {symptom}");
            }
            prompt.AppendLine();
        }
        
        // Vital Signs
        if (extractedData.Vitals?.Any() == true)
        {
            prompt.AppendLine("VITAL SIGNS:");
            foreach (var vital in extractedData.Vitals)
            {
                prompt.AppendLine($"- {vital.Key}: {vital.Value}");
            }
            prompt.AppendLine();
        }
        
        // Physical Examination
        if (extractedData.PhysicalExamination?.Any() == true)
        {
            prompt.AppendLine("PHYSICAL EXAMINATION FINDINGS:");
            foreach (var exam in extractedData.PhysicalExamination)
            {
                prompt.AppendLine($"- {exam.Key}: {exam.Value}");
            }
            prompt.AppendLine();
        }
        
        // Preliminary Diagnosis
        if (extractedData.PreliminaryDiagnosis?.Any() == true)
        {
            prompt.AppendLine("PRELIMINARY DIAGNOSES:");
            foreach (var diagnosis in extractedData.PreliminaryDiagnosis)
            {
                prompt.AppendLine($"- {diagnosis}");
            }
            prompt.AppendLine();
        }
        
        prompt.AppendLine("Based on the above clinical information, please provide:");
        prompt.AppendLine("1. Most likely diagnoses with ICD-10 codes and clinical reasoning");
        prompt.AppendLine("2. Evidence-based medication recommendations with specific dosing");
        prompt.AppendLine("3. Recommended laboratory tests to confirm diagnosis or monitor treatment");
        prompt.AppendLine("4. Recommended procedures or interventions if indicated");
        prompt.AppendLine("5. Critical alerts for any life-threatening findings");
        prompt.AppendLine("6. Follow-up recommendations");
        prompt.AppendLine();
        prompt.AppendLine("Provide your response as a valid JSON object following the specified structure.");
        
        return prompt.ToString();
    }

    private string ExtractJsonFromResponse(string response)
    {
        // Remove markdown code blocks if present
        if (response.Contains("```json"))
        {
            var startIndex = response.IndexOf("```json") + 7;
            var endIndex = response.LastIndexOf("```");
            if (endIndex > startIndex)
            {
                response = response.Substring(startIndex, endIndex - startIndex).Trim();
            }
        }
        else if (response.Contains("```"))
        {
            var startIndex = response.IndexOf("```") + 3;
            var endIndex = response.LastIndexOf("```");
            if (endIndex > startIndex)
            {
                response = response.Substring(startIndex, endIndex - startIndex).Trim();
            }
        }
        
        return response.Trim();
    }

    // Claude API response models
    private class ClaudeApiResponse
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }
        
        [JsonPropertyName("type")]
        public string? Type { get; set; }
        
        [JsonPropertyName("role")]
        public string? Role { get; set; }
        
        [JsonPropertyName("content")]
        public ClaudeContent[]? Content { get; set; }
        
        [JsonPropertyName("model")]
        public string? Model { get; set; }
        
        [JsonPropertyName("stop_reason")]
        public string? StopReason { get; set; }
        
        [JsonPropertyName("usage")]
        public ClaudeUsage? Usage { get; set; }
    }
    
    private class ClaudeContent
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }
        
        [JsonPropertyName("text")]
        public string? Text { get; set; }
    }
    
    private class ClaudeUsage
    {
        [JsonPropertyName("input_tokens")]
        public int InputTokens { get; set; }
        
        [JsonPropertyName("output_tokens")]
        public int OutputTokens { get; set; }
    }
}
