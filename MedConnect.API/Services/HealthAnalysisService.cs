using System.Text;
using System.Text.Json;
using MedConnect.API.Models;
using MedConnect.API.DTOs;

namespace MedConnect.API.Services;

/// <summary>
/// Health Analysis Service - Analyzes prescriptions and provides health insights
/// Uses Claude for medical reasoning and health recommendations
/// </summary>
public interface IHealthAnalysisService
{
    Task<HealthInsights> AnalyzePrescriptionHealthAsync(string prescriptionId, long patientId);
    Task<List<HealthAlert>> CheckHealthAlertsAsync(List<PrescribedMedicine> medicines, PatientContext? context);
    Task<HealthRecommendations> GetHealthRecommendationsAsync(List<PrescribedMedicine> medicines, PatientContext? context);
}

public class HealthAnalysisService : IHealthAnalysisService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<HealthAnalysisService> _logger;
    private readonly IConfiguration _configuration;
    private readonly IPrescriptionScanService _prescriptionScanService;

    private const string CLAUDE_API_URL = "https://api.anthropic.com/v1/messages";
    private const string API_VERSION = "2023-06-01";

    public HealthAnalysisService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<HealthAnalysisService> logger,
        IPrescriptionScanService prescriptionScanService)
    {
        _httpClient = httpClientFactory.CreateClient();
        _configuration = configuration;
        _logger = logger;
        _prescriptionScanService = prescriptionScanService;

        var apiKey = configuration["Claude:ApiKey"] 
            ?? throw new InvalidOperationException("Claude API key not configured");

        _httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", API_VERSION);
    }

    public async Task<HealthInsights> AnalyzePrescriptionHealthAsync(string prescriptionId, long patientId)
    {
        try
        {
            _logger.LogInformation("Analyzing health insights for prescription {PrescriptionId}", prescriptionId);

            // Get prescription details from MongoDB
            var prescription = await _prescriptionScanService.GetPrescriptionByIdAsync(prescriptionId);
            
            if (prescription == null)
            {
                throw new InvalidOperationException("Prescription not found");
            }

            // Convert to prescribed medicines
            var medicines = prescription.Medicines?.Select(m => new PrescribedMedicine
            {
                Name = m.Name ?? "",
                Dosage = m.Dosage ?? "",
                Frequency = m.Frequency ?? "",
                Duration = m.Duration
            }).ToList() ?? new List<PrescribedMedicine>();

            if (!medicines.Any())
            {
                return new HealthInsights
                {
                    Summary = "No medicines found in prescription",
                    Alerts = new List<HealthAlert>(),
                    Recommendations = new HealthRecommendations()
                };
            }

            var prompt = BuildHealthInsightsPrompt(medicines, prescription.OcrData?.PatientName);
            var response = await SendClaudeRequestAsync(prompt, HEALTH_INSIGHTS_SYSTEM_PROMPT);
            
            return ParseHealthInsights(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing health insights for prescription {PrescriptionId}", prescriptionId);
            throw;
        }
    }

    public async Task<List<HealthAlert>> CheckHealthAlertsAsync(
        List<PrescribedMedicine> medicines,
        PatientContext? context)
    {
        try
        {
            var prompt = BuildHealthAlertsPrompt(medicines, context);
            var response = await SendClaudeRequestAsync(prompt, HEALTH_ALERTS_SYSTEM_PROMPT);
            
            return ParseHealthAlerts(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking health alerts");
            return new List<HealthAlert>();
        }
    }

    public async Task<HealthRecommendations> GetHealthRecommendationsAsync(
        List<PrescribedMedicine> medicines,
        PatientContext? context)
    {
        try
        {
            var prompt = BuildHealthRecommendationsPrompt(medicines, context);
            var response = await SendClaudeRequestAsync(prompt, HEALTH_RECOMMENDATIONS_SYSTEM_PROMPT);
            
            return ParseHealthRecommendations(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting health recommendations");
            return new HealthRecommendations();
        }
    }

    #region Private Methods

    private async Task<string> SendClaudeRequestAsync(string userMessage, string systemPrompt)
    {
        try
        {
            var modelName = _configuration["Claude:Model"] ?? "claude-opus-4-20250514";

            var request = new
            {
                model = modelName,
                max_tokens = 4096,
                system = systemPrompt,
                messages = new[]
                {
                    new { role = "user", content = userMessage }
                }
            };

            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            _logger.LogInformation("Sending health analysis request to Claude API");

            var response = await _httpClient.PostAsync(CLAUDE_API_URL, content);
            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Claude API error: {StatusCode} - {Body}", 
                    response.StatusCode, responseBody);
                throw new Exception($"API request failed: {response.StatusCode}");
            }

            var claudeResponse = JsonSerializer.Deserialize<ClaudeResponse>(responseBody, 
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            var textContent = claudeResponse?.Content?.FirstOrDefault(c => c.Type == "text");
            return textContent?.Text ?? "";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Claude API");
            throw;
        }
    }

    private string BuildHealthInsightsPrompt(List<PrescribedMedicine> medicines, string? patientName)
    {
        var medicineList = string.Join("\n", medicines.Select(m =>
            $"- {m.Name} {m.Dosage} {m.Frequency} for {m.Duration ?? "as directed"}"));

        return $"""
            Analyze this prescription and provide comprehensive health insights:
            
            Medicines:
            {medicineList}
            
            Provide:
            1. Brief summary of what these medicines indicate about the patient's health condition
            2. Health alerts (critical warnings or concerns)
            3. Lifestyle recommendations
            4. Dietary recommendations
            5. Monitoring recommendations
            6. When to seek medical help
            7. Expected timeline for improvement
            
            Format as JSON with summary, likelyConditions, alerts, recommendations (with lifestyle, dietary, monitoring, seekHelpIf), and expectedTimeline fields.
            """;
    }

    private string BuildHealthAlertsPrompt(List<PrescribedMedicine> medicines, PatientContext? context)
    {
        var medicineList = string.Join("\n", medicines.Select(m =>
            $"- {m.Name} {m.Dosage} {m.Frequency}"));

        var contextInfo = context != null
            ? $"""
                Patient Context:
                - Age: {context.Age}
                - Gender: {context.Gender}
                - Allergies: {string.Join(", ", context.Allergies ?? new List<string>())}
                - Existing Conditions: {string.Join(", ", context.ExistingConditions ?? new List<string>())}
                """
            : "";

        return $"""
            Check for health alerts based on these medicines:
            
            {medicineList}
            
            {contextInfo}
            
            Identify critical health alerts including:
            1. Drug interactions
            2. Age-specific concerns
            3. Condition-specific warnings
            4. Allergy warnings
            5. Pregnancy/breastfeeding concerns
            6. Overdose risks
            
            Format as JSON array with severity, title, description, and actionRequired fields for each alert.
            """;
    }

    private string BuildHealthRecommendationsPrompt(List<PrescribedMedicine> medicines, PatientContext? context)
    {
        var medicineList = string.Join("\n", medicines.Select(m =>
            $"- {m.Name} {m.Dosage} {m.Frequency}"));

        var contextInfo = context != null
            ? $"""
                Patient Context:
                - Age: {context.Age}
                - Diagnoses: {string.Join(", ", context.Diagnoses ?? new List<string>())}
                """
            : "";

        return $"""
            Provide health recommendations for patient on these medicines:
            
            {medicineList}
            
            {contextInfo}
            
            Provide:
            1. Lifestyle modifications
            2. Dietary recommendations (foods to eat/avoid)
            3. Activity/exercise recommendations
            4. Sleep recommendations
            5. What to monitor
            6. When to seek medical help
            
            Format as JSON with lifestyle, dietary, activity, sleep, monitoring, and seekHelpIf arrays.
            """;
    }

    private HealthInsights ParseHealthInsights(string response)
    {
        try
        {
            var json = ExtractJson(response);
            return JsonSerializer.Deserialize<HealthInsights>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new HealthInsights();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse health insights JSON");
            return new HealthInsights
            {
                Summary = response,
                Alerts = new List<HealthAlert>(),
                Recommendations = new HealthRecommendations()
            };
        }
    }

    private List<HealthAlert> ParseHealthAlerts(string response)
    {
        try
        {
            var json = ExtractJson(response);
            return JsonSerializer.Deserialize<List<HealthAlert>>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new List<HealthAlert>();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse health alerts JSON");
            return new List<HealthAlert>();
        }
    }

    private HealthRecommendations ParseHealthRecommendations(string response)
    {
        try
        {
            var json = ExtractJson(response);
            return JsonSerializer.Deserialize<HealthRecommendations>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new HealthRecommendations();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse health recommendations JSON");
            return new HealthRecommendations();
        }
    }

    private string ExtractJson(string response)
    {
        response = response.Trim();
        
        // Remove markdown code blocks
        if (response.StartsWith("```"))
        {
            var lines = response.Split('\n');
            response = string.Join('\n', lines.Skip(1).SkipLast(1));
        }
        
        var jsonStart = response.IndexOf('{');
        var jsonEnd = response.LastIndexOf('}');
        
        if (jsonStart == -1)
        {
            jsonStart = response.IndexOf('[');
            jsonEnd = response.LastIndexOf(']');
        }

        if (jsonStart >= 0 && jsonEnd > jsonStart)
        {
            return response.Substring(jsonStart, jsonEnd - jsonStart + 1);
        }

        return response;
    }

    #endregion

    #region System Prompts

    private const string HEALTH_INSIGHTS_SYSTEM_PROMPT = """
        You are a healthcare AI assistant for MedConnect providing health insights based on prescriptions.
        Analyze prescribed medications to understand the patient's health condition and provide actionable guidance.
        
        GUIDELINES:
        1. Infer likely health conditions based on medication combinations
        2. Provide clear, actionable health recommendations
        3. Focus on patient safety and wellness
        4. Use simple, patient-friendly language
        5. Avoid alarming language but be clear about serious concerns
        6. Always recommend professional medical consultation for concerns
        
        IMPORTANT:
        - Do not diagnose conditions - only suggest likely conditions based on medications
        - Emphasize following doctor's instructions
        - Provide practical, India-specific recommendations
        - Consider cultural and dietary factors relevant to Indian patients
        
        OUTPUT: Structured JSON response matching the requested format.
        """;

    private const string HEALTH_ALERTS_SYSTEM_PROMPT = """
        You are a clinical safety expert identifying health alerts from medication regimens.
        Analyze for potential risks, interactions, and patient-specific concerns.
        
        SEVERITY LEVELS:
        - High: Immediate action required, potential serious harm
        - Medium: Important concern, discuss with doctor soon
        - Low: Monitor and be aware, mention at next visit
        
        CHECK FOR:
        1. Drug interactions and contraindications
        2. Age-specific risks (pediatric, geriatric)
        3. Gender-specific concerns
        4. Allergy-related warnings
        5. Dosage concerns
        6. Duplicate therapies
        7. Pregnancy/breastfeeding risks
        
        IMPORTANT:
        - Be specific about the concern
        - Provide clear action items
        - Don't create unnecessary alarm
        - Focus on patient safety
        
        OUTPUT: JSON array of alerts.
        """;

    private const string HEALTH_RECOMMENDATIONS_SYSTEM_PROMPT = """
        You are a holistic health advisor providing lifestyle and wellness recommendations.
        Based on prescribed medications, suggest supportive lifestyle modifications.
        
        PROVIDE RECOMMENDATIONS FOR:
        1. Lifestyle changes to support treatment
        2. Dietary modifications (Indian diet context)
        3. Physical activity appropriate for condition
        4. Sleep and stress management
        5. Symptoms/signs to monitor
        6. When to seek immediate medical help
        
        GUIDELINES:
        - Practical and achievable recommendations
        - Consider Indian cultural context
        - Be specific (e.g., "Avoid grapefruit" not "Avoid certain foods")
        - Supportive of prescribed treatment
        - Emphasize compliance with medication regimen
        
        OUTPUT: JSON with structured recommendations.
        """;

    #endregion
}
