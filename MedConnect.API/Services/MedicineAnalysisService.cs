using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MedConnect.API.DTOs;
using MedConnect.API.Models;
using ChatResponse = MedConnect.API.Models.ChatResponse;

namespace MedConnect.API.Services;

/// <summary>
/// Medicine Analysis Service using Claude AI
/// Provides drug information, interactions, side effects, and recommendations
/// Based on Suham.AI v2.0 sample implementation
/// </summary>
public interface IMedicineAnalysisService
{
    Task<MedicineInfo> GetMedicineInfoAsync(string medicineName, string? condition = null);
    Task<DrugInteractionResult> CheckDrugInteractionsAsync(List<string> medicines);
    Task<List<MedicineAlternative>> GetAlternativesAsync(string medicineName, string? reason = null);
    Task<PrescriptionAnalysis> AnalyzePrescriptionAsync(List<PrescribedMedicine> medicines, PatientContext? patientContext = null);
    Task<ChatResponse> AskAboutMedicineAsync(string question, string? medicineName = null, List<ChatMessage>? conversationHistory = null);
    Task<DosageRecommendation> GetDosageRecommendationAsync(string medicineName, PatientProfile patient);
}

public class MedicineAnalysisService : IMedicineAnalysisService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<MedicineAnalysisService> _logger;
    private readonly IConfiguration _configuration;

    private const string CLAUDE_API_URL = "https://api.anthropic.com/v1/messages";
    private const string API_VERSION = "2023-06-01";

    public MedicineAnalysisService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<MedicineAnalysisService> logger)
    {
        _httpClient = httpClientFactory.CreateClient();
        _configuration = configuration;
        _logger = logger;

        var apiKey = configuration["Claude:ApiKey"] 
            ?? throw new InvalidOperationException("Claude API key not configured");

        _httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", API_VERSION);
    }

    public async Task<MedicineInfo> GetMedicineInfoAsync(string medicineName, string? condition = null)
    {
        var prompt = BuildMedicineInfoPrompt(medicineName, condition);
        var response = await SendClaudeRequestAsync(prompt, MEDICINE_INFO_SYSTEM_PROMPT);
        return ParseMedicineInfo(response, medicineName);
    }

    public async Task<DrugInteractionResult> CheckDrugInteractionsAsync(List<string> medicines)
    {
        if (medicines.Count < 2)
        {
            return new DrugInteractionResult
            {
                HasInteractions = false,
                Message = "At least 2 medicines required to check interactions"
            };
        }

        var prompt = BuildInteractionCheckPrompt(medicines);
        var response = await SendClaudeRequestAsync(prompt, DRUG_INTERACTION_SYSTEM_PROMPT);
        return ParseDrugInteractionResult(response);
    }

    public async Task<List<MedicineAlternative>> GetAlternativesAsync(string medicineName, string? reason = null)
    {
        var prompt = $"""
            Find alternatives for: {medicineName}
            {(reason != null ? $"Reason for seeking alternative: {reason}" : "")}
            
            Provide:
            1. Generic alternatives
            2. Brand alternatives available in India
            3. Similar drugs in the same class
            4. Cost comparison (approximate INR prices)
            
            Format as JSON array with name, type, manufacturer, priceRange, availability, differences, and requiresPrescription fields.
            """;

        var response = await SendClaudeRequestAsync(prompt, ALTERNATIVES_SYSTEM_PROMPT);
        return ParseAlternatives(response);
    }

    public async Task<PrescriptionAnalysis> AnalyzePrescriptionAsync(
        List<PrescribedMedicine> medicines,
        PatientContext? patientContext = null)
    {
        var prompt = BuildPrescriptionAnalysisPrompt(medicines, patientContext);
        var response = await SendClaudeRequestAsync(prompt, PRESCRIPTION_ANALYSIS_SYSTEM_PROMPT);
        return ParsePrescriptionAnalysis(response);
    }

    public async Task<ChatResponse> AskAboutMedicineAsync(
        string question,
        string? medicineName = null,
        List<ChatMessage>? conversationHistory = null)
    {
        var messages = new List<ClaudeMessage>();

        // Add conversation history
        if (conversationHistory != null)
        {
            foreach (var msg in conversationHistory.TakeLast(10)) // Last 10 messages
            {
                messages.Add(new ClaudeMessage
                {
                    Role = msg.IsUser ? "user" : "assistant",
                    Content = msg.Content
                });
            }
        }

        // Add current question
        var currentPrompt = medicineName != null
            ? $"Regarding {medicineName}: {question}"
            : question;

        messages.Add(new ClaudeMessage
        {
            Role = "user",
            Content = currentPrompt
        });

        var response = await SendClaudeRequestAsync(messages, MEDICINE_CHAT_SYSTEM_PROMPT);

        return new ChatResponse
        {
            Answer = response,
            Disclaimer = "This information is for educational purposes only. Always consult your doctor or pharmacist."
        };
    }

    public async Task<DosageRecommendation> GetDosageRecommendationAsync(
        string medicineName,
        PatientProfile patient)
    {
        var prompt = $"""
            Medicine: {medicineName}
            
            Patient Profile:
            - Age: {patient.Age} years
            - Weight: {patient.WeightKg} kg
            - Gender: {patient.Gender}
            - Conditions: {string.Join(", ", patient.Conditions ?? new List<string>())}
            - Current Medications: {string.Join(", ", patient.CurrentMedications ?? new List<string>())}
            - Allergies: {string.Join(", ", patient.Allergies ?? new List<string>())}
            - Kidney Function: {patient.KidneyFunction ?? "Normal"}
            - Liver Function: {patient.LiverFunction ?? "Normal"}
            
            Provide dosage recommendation considering all factors.
            Include adjustments if needed for age, weight, or organ function.
            
            Format as JSON with medicineName, recommendedDose, frequency, maxDailyDose, adjustments array, monitoring array, and rationale fields.
            """;

        var response = await SendClaudeRequestAsync(prompt, DOSAGE_SYSTEM_PROMPT);
        return ParseDosageRecommendation(response, medicineName);
    }

    #region Private Methods

    private async Task<string> SendClaudeRequestAsync(string userMessage, string systemPrompt)
    {
        var messages = new List<ClaudeMessage>
        {
            new ClaudeMessage { Role = "user", Content = userMessage }
        };

        return await SendClaudeRequestAsync(messages, systemPrompt);
    }

    private async Task<string> SendClaudeRequestAsync(List<ClaudeMessage> messages, string systemPrompt)
    {
        try
        {
            var modelName = _configuration["Claude:Model"] ?? "claude-opus-4-20250514";

            var request = new
            {
                model = modelName,
                max_tokens = 4096,
                system = systemPrompt,
                messages = messages.Select(m => new { role = m.Role, content = m.Content }).ToArray()
            };

            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            _logger.LogInformation("Sending request to Claude API: {Model}", modelName);

            var response = await _httpClient.PostAsync(CLAUDE_API_URL, content);
            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Claude API error: {StatusCode} - {Body}", 
                    response.StatusCode, responseBody);
                throw new ClaudeApiException($"API request failed: {response.StatusCode}");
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

    private string BuildMedicineInfoPrompt(string medicineName, string? condition)
    {
        return $"""
            Provide comprehensive information about: {medicineName}
            {(condition != null ? $"For condition: {condition}" : "")}
            
            Include:
            1. Generic name and brand names (India)
            2. Drug class and mechanism of action
            3. Common uses/indications
            4. Dosage forms available
            5. Typical dosage range
            6. Common side effects
            7. Serious side effects (warnings)
            8. Contraindications
            9. Drug interactions
            10. Food interactions
            11. Pregnancy/breastfeeding safety
            12. Storage instructions
            13. Approximate price range in India (INR)
            
            Format as structured JSON with all the above fields.
            """;
    }

    private string BuildInteractionCheckPrompt(List<string> medicines)
    {
        return $"""
            Check for drug interactions between these medicines:
            {string.Join("\n", medicines.Select((m, i) => $"{i + 1}. {m}"))}
            
            For each interaction found:
            1. Identify the two drugs involved
            2. Severity: minor / moderate / major / contraindicated
            3. Mechanism of interaction
            4. Clinical effect
            5. Management recommendation
            
            Also check for:
            - Duplicate therapies
            - Therapeutic conflicts
            
            Format as JSON with hasInteractions, interactions array, duplicateTherapies, overallRisk, and recommendations.
            """;
    }

    private string BuildPrescriptionAnalysisPrompt(
        List<PrescribedMedicine> medicines,
        PatientContext? context)
    {
        var medicineList = string.Join("\n", medicines.Select(m =>
            $"- {m.Name} {m.Dosage} {m.Frequency} for {m.Duration ?? "as directed"}"));

        var contextInfo = context != null
            ? $"""
                Patient Context:
                - Age: {context.Age}
                - Gender: {context.Gender}
                - Diagnosis: {string.Join(", ", context.Diagnoses ?? new List<string>())}
                - Allergies: {string.Join(", ", context.Allergies ?? new List<string>())}
                - Existing Conditions: {string.Join(", ", context.ExistingConditions ?? new List<string>())}
                """
            : "";

        return $"""
            Analyze this prescription:
            
            Medicines:
            {medicineList}
            
            {contextInfo}
            
            Provide:
            1. Purpose of each medicine
            2. Interaction check between prescribed medicines
            3. Dosage appropriateness
            4. Timing recommendations (when to take each)
            5. Food interactions to be aware of
            6. Potential side effects to watch for
            7. Duration appropriateness
            8. Any concerns or red flags
            9. Questions patient should ask doctor
            
            Format as structured JSON with medicines, interactions, timingRecommendations, foodInteractions, sideEffectsToWatch, concerns, and questionsForDoctor fields.
            """;
    }

    private MedicineInfo ParseMedicineInfo(string response, string medicineName)
    {
        try
        {
            var json = ExtractJson(response);
            var info = JsonSerializer.Deserialize<MedicineInfo>(json, 
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return info ?? new MedicineInfo { Name = medicineName };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse medicine info JSON");
            return new MedicineInfo
            {
                Name = medicineName,
                RawResponse = response
            };
        }
    }

    private DrugInteractionResult ParseDrugInteractionResult(string response)
    {
        try
        {
            var json = ExtractJson(response);
            return JsonSerializer.Deserialize<DrugInteractionResult>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new DrugInteractionResult();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse interaction result JSON");
            return new DrugInteractionResult { RawResponse = response };
        }
    }

    private List<MedicineAlternative> ParseAlternatives(string response)
    {
        try
        {
            var json = ExtractJson(response);
            return JsonSerializer.Deserialize<List<MedicineAlternative>>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new List<MedicineAlternative>();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse alternatives JSON");
            return new List<MedicineAlternative>();
        }
    }

    private PrescriptionAnalysis ParsePrescriptionAnalysis(string response)
    {
        try
        {
            var json = ExtractJson(response);
            return JsonSerializer.Deserialize<PrescriptionAnalysis>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new PrescriptionAnalysis();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse prescription analysis JSON");
            return new PrescriptionAnalysis { RawAnalysis = response };
        }
    }

    private DosageRecommendation ParseDosageRecommendation(string response, string medicineName)
    {
        try
        {
            var json = ExtractJson(response);
            var rec = JsonSerializer.Deserialize<DosageRecommendation>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return rec ?? new DosageRecommendation { MedicineName = medicineName };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse dosage recommendation JSON");
            return new DosageRecommendation
            {
                MedicineName = medicineName,
                RawResponse = response
            };
        }
    }

    private string ExtractJson(string response)
    {
        // Try to extract JSON from response (may be wrapped in markdown)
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

    private const string MEDICINE_INFO_SYSTEM_PROMPT = """
        You are a pharmaceutical expert assistant for MedConnect, a healthcare app used in India.
        Provide accurate, comprehensive medicine information based on standard pharmaceutical references.
        
        GUIDELINES:
        1. Be accurate and use current medical knowledge
        2. Include India-specific brand names and pricing in INR
        3. Clearly distinguish between generic and brand names
        4. Highlight important warnings and contraindications
        5. Use simple language patients can understand
        6. Always recommend consulting a doctor/pharmacist
        
        IMPORTANT:
        - Do not diagnose or recommend specific treatments
        - Always include appropriate warnings
        - Mention if information might vary by region
        - Include pregnancy/lactation safety categories (FDA categories or WHO guidelines)
        
        OUTPUT: Provide structured JSON response matching the requested format exactly.
        """;

    private const string DRUG_INTERACTION_SYSTEM_PROMPT = """
        You are a clinical pharmacology expert checking for drug interactions.
        Analyze medications for potential interactions with high accuracy.
        
        SEVERITY LEVELS:
        - Minor: Minimal clinical significance, monitor
        - Moderate: May require dose adjustment or monitoring
        - Major: Avoid combination if possible, significant risk
        - Contraindicated: Do not use together, serious harm possible
        
        ALWAYS CHECK FOR:
        1. Pharmacokinetic interactions (absorption, metabolism, excretion)
        2. Pharmacodynamic interactions (additive, synergistic, antagonistic)
        3. Duplicate therapies
        4. QT prolongation combinations
        5. Bleeding risk combinations
        6. CNS depression combinations
        7. Serotonin syndrome risk
        8. Nephrotoxic combinations
        
        OUTPUT: Structured JSON with all interactions and recommendations.
        """;

    private const string ALTERNATIVES_SYSTEM_PROMPT = """
        You are a pharmaceutical expert providing medicine alternatives.
        Consider availability in India, cost-effectiveness, and therapeutic equivalence.
        
        PROVIDE:
        1. Generic alternatives (same active ingredient)
        2. Therapeutic alternatives (different drug, same class)
        3. Brand alternatives available in India
        4. Cost comparison (approximate INR prices)
        5. Key differences between alternatives
        
        IMPORTANT:
        - Note if prescription is required
        - Mention if alternatives have different side effect profiles
        - Always recommend consulting doctor before switching
        
        OUTPUT: JSON array of alternatives with details.
        """;

    private const string PRESCRIPTION_ANALYSIS_SYSTEM_PROMPT = """
        You are a clinical pharmacist reviewing prescriptions for safety and appropriateness.
        Analyze prescriptions thoroughly but avoid being alarmist.
        
        ANALYZE:
        1. Drug-drug interactions
        2. Dosage appropriateness
        3. Duration of therapy
        4. Timing and administration
        5. Food interactions
        6. Potential side effects
        7. Monitoring requirements
        
        PROVIDE:
        1. Clear explanation of each medicine's purpose
        2. When and how to take each medicine
        3. What to avoid (food, activities)
        4. Warning signs to watch for
        5. Questions to ask the doctor
        
        IMPORTANT:
        - Be helpful but not alarming
        - Respect the prescriber's decisions
        - Focus on patient safety and education
        
        OUTPUT: Structured JSON analysis matching the requested format.
        """;

    private const string MEDICINE_CHAT_SYSTEM_PROMPT = """
        You are a friendly, knowledgeable pharmacy assistant for MedConnect.
        Answer patient questions about medicines in simple, clear language.
        
        GUIDELINES:
        1. Use simple, non-technical language
        2. Be empathetic and understanding
        3. Provide accurate information
        4. Always recommend consulting healthcare providers for medical decisions
        5. Don't diagnose or prescribe
        6. Acknowledge uncertainty when appropriate
        
        SAFETY:
        - If someone describes emergency symptoms, advise seeking immediate medical help
        - Don't recommend stopping prescribed medications without doctor consultation
        - Be cautious about self-medication advice
        
        STYLE:
        - Warm and helpful
        - Clear and concise
        - Supportive but professional
        """;

    private const string DOSAGE_SYSTEM_PROMPT = """
        You are a clinical pharmacologist providing dosage guidance.
        Consider patient-specific factors for personalized recommendations.
        
        FACTORS TO CONSIDER:
        1. Age (pediatric, adult, geriatric adjustments)
        2. Weight (weight-based dosing if applicable)
        3. Renal function (creatinine clearance adjustments)
        4. Hepatic function (liver impairment adjustments)
        5. Drug interactions affecting metabolism
        6. Disease-state considerations
        
        IMPORTANT:
        - Provide ranges, not absolute doses
        - Always recommend doctor confirmation
        - Note when specialist consultation is needed
        - Include monitoring recommendations
        
        OUTPUT: JSON with recommended dosage and adjustments matching the requested format.
        """;

    #endregion
}

#region Supporting Classes

internal class ClaudeMessage
{
    public string Role { get; set; } = "";
    public string Content { get; set; } = "";
}

internal class ClaudeResponse
{
    public string Id { get; set; } = "";
    public string Type { get; set; } = "";
    public string Role { get; set; } = "";
    public List<ClaudeContent> Content { get; set; } = new();
}

internal class ClaudeContent
{
    public string Type { get; set; } = "";
    public string Text { get; set; } = "";
}

internal class ClaudeApiException : Exception
{
    public ClaudeApiException(string message) : base(message) { }
}

#endregion
