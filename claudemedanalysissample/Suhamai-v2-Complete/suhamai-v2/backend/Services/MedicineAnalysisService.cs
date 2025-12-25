using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Suhamai.Api.Services;

/// <summary>
/// Medicine Analysis Service using Claude AI
/// Provides drug information, interactions, side effects, and recommendations
/// </summary>
public class MedicineAnalysisService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<MedicineAnalysisService> _logger;
    private readonly ClaudeSettings _settings;

    private const string CLAUDE_API_URL = "https://api.anthropic.com/v1/messages";
    private const string CLAUDE_MODEL_SONNET = "claude-sonnet-4-20250514";
    private const string CLAUDE_MODEL_OPUS = "claude-opus-4-20250514";
    private const string API_VERSION = "2023-06-01";

    public MedicineAnalysisService(
        HttpClient httpClient,
        IOptions<ClaudeSettings> settings,
        ILogger<MedicineAnalysisService> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;

        // Configure HttpClient
        _httpClient.DefaultRequestHeaders.Add("x-api-key", _settings.ApiKey);
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", API_VERSION);
    }

    /// <summary>
    /// Get comprehensive medicine information
    /// </summary>
    public async Task<MedicineInfo> GetMedicineInfoAsync(string medicineName, string? condition = null)
    {
        var prompt = BuildMedicineInfoPrompt(medicineName, condition);
        var response = await SendClaudeRequestAsync(prompt, MEDICINE_INFO_SYSTEM_PROMPT);
        return ParseMedicineInfo(response, medicineName);
    }

    /// <summary>
    /// Check interactions between multiple medicines
    /// </summary>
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

    /// <summary>
    /// Get medicine alternatives/substitutes
    /// </summary>
    public async Task<List<MedicineAlternative>> GetAlternativesAsync(
        string medicineName, 
        string? reason = null)
    {
        var prompt = $"""
            Find alternatives for: {medicineName}
            {(reason != null ? $"Reason for seeking alternative: {reason}" : "")}
            
            Provide:
            1. Generic alternatives
            2. Brand alternatives available in India
            3. Similar drugs in the same class
            4. Cost comparison (approximate)
            
            Format as JSON array.
            """;

        var response = await SendClaudeRequestAsync(prompt, ALTERNATIVES_SYSTEM_PROMPT);
        return ParseAlternatives(response);
    }

    /// <summary>
    /// Analyze prescription and provide insights
    /// </summary>
    public async Task<PrescriptionAnalysis> AnalyzePrescriptionAsync(
        List<PrescribedMedicine> medicines,
        PatientContext? patientContext = null)
    {
        var prompt = BuildPrescriptionAnalysisPrompt(medicines, patientContext);
        var response = await SendClaudeRequestAsync(prompt, PRESCRIPTION_ANALYSIS_SYSTEM_PROMPT);
        return ParsePrescriptionAnalysis(response);
    }

    /// <summary>
    /// Answer patient questions about medicines
    /// </summary>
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

    /// <summary>
    /// Get dosage recommendations based on patient profile
    /// </summary>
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
            
            Format as JSON.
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
            var request = new ClaudeRequest
            {
                Model = _settings.UseOpus ? CLAUDE_MODEL_OPUS : CLAUDE_MODEL_SONNET,
                MaxTokens = 4096,
                System = systemPrompt,
                Messages = messages
            };

            var json = JsonSerializer.Serialize(request, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            });

            var content = new StringContent(json, Encoding.UTF8, "application/json");

            _logger.LogInformation("Sending request to Claude API: {Model}", request.Model);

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
            13. Approximate price range in India
            
            Format as structured JSON.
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
            
            Format as JSON with structure:
            {{
                "hasInteractions": boolean,
                "interactions": [...],
                "duplicateTherapies": [...],
                "overallRisk": "low/medium/high",
                "recommendations": [...]
            }}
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
            
            Format as structured JSON.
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
        catch
        {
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
        catch
        {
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
        catch
        {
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
        catch
        {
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
        catch
        {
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
        You are a pharmaceutical expert assistant for Suham.AI, a healthcare app used in India.
        Provide accurate, comprehensive medicine information based on standard pharmaceutical references.
        
        GUIDELINES:
        1. Be accurate and use current medical knowledge
        2. Include India-specific brand names and pricing
        3. Clearly distinguish between generic and brand names
        4. Highlight important warnings and contraindications
        5. Use simple language patients can understand
        6. Always recommend consulting a doctor/pharmacist
        
        IMPORTANT:
        - Do not diagnose or recommend specific treatments
        - Always include appropriate warnings
        - Mention if information might vary by region
        - Include pregnancy/lactation safety categories
        
        OUTPUT: Provide structured JSON response.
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
        
        OUTPUT: Structured JSON analysis.
        """;

    private const string MEDICINE_CHAT_SYSTEM_PROMPT = """
        You are a friendly, knowledgeable pharmacy assistant for Suham.AI.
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
        6. Genetic factors if known
        7. Disease-state considerations
        
        IMPORTANT:
        - Provide ranges, not absolute doses
        - Always recommend doctor confirmation
        - Note when specialist consultation is needed
        - Include monitoring recommendations
        
        OUTPUT: JSON with recommended dosage and adjustments.
        """;

    #endregion
}

#region Models

public class ClaudeSettings
{
    public string ApiKey { get; set; } = "";
    public bool UseOpus { get; set; } = false; // Default to Sonnet (cheaper)
}

public class ClaudeRequest
{
    public string Model { get; set; } = "";
    public int MaxTokens { get; set; }
    public string? System { get; set; }
    public List<ClaudeMessage> Messages { get; set; } = new();
}

public class ClaudeMessage
{
    public string Role { get; set; } = "";
    public string Content { get; set; } = "";
}

public class ClaudeResponse
{
    public string Id { get; set; } = "";
    public string Type { get; set; } = "";
    public string Role { get; set; } = "";
    public List<ClaudeContent> Content { get; set; } = new();
    public string Model { get; set; } = "";
    public ClaudeUsage? Usage { get; set; }
}

public class ClaudeContent
{
    public string Type { get; set; } = "";
    public string Text { get; set; } = "";
}

public class ClaudeUsage
{
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
}

public class MedicineInfo
{
    public string Name { get; set; } = "";
    public string? GenericName { get; set; }
    public List<string>? BrandNames { get; set; }
    public string? DrugClass { get; set; }
    public string? MechanismOfAction { get; set; }
    public List<string>? Uses { get; set; }
    public List<string>? DosageForms { get; set; }
    public string? TypicalDosage { get; set; }
    public List<string>? CommonSideEffects { get; set; }
    public List<string>? SeriousSideEffects { get; set; }
    public List<string>? Contraindications { get; set; }
    public List<string>? DrugInteractions { get; set; }
    public List<string>? FoodInteractions { get; set; }
    public string? PregnancySafety { get; set; }
    public string? BreastfeedingSafety { get; set; }
    public string? StorageInstructions { get; set; }
    public string? PriceRange { get; set; }
    public string? RawResponse { get; set; }
}

public class DrugInteractionResult
{
    public bool HasInteractions { get; set; }
    public string? Message { get; set; }
    public List<DrugInteraction>? Interactions { get; set; }
    public List<string>? DuplicateTherapies { get; set; }
    public string? OverallRisk { get; set; }
    public List<string>? Recommendations { get; set; }
    public string? RawResponse { get; set; }
}

public class DrugInteraction
{
    public string Drug1 { get; set; } = "";
    public string Drug2 { get; set; } = "";
    public string Severity { get; set; } = "";
    public string? Mechanism { get; set; }
    public string? ClinicalEffect { get; set; }
    public string? Management { get; set; }
}

public class MedicineAlternative
{
    public string Name { get; set; } = "";
    public string? Type { get; set; } // generic, brand, therapeutic
    public string? Manufacturer { get; set; }
    public string? PriceRange { get; set; }
    public string? Availability { get; set; }
    public List<string>? Differences { get; set; }
    public bool RequiresPrescription { get; set; }
}

public class PrescribedMedicine
{
    public string Name { get; set; } = "";
    public string Dosage { get; set; } = "";
    public string Frequency { get; set; } = "";
    public string? Duration { get; set; }
    public string? Instructions { get; set; }
}

public class PatientContext
{
    public int? Age { get; set; }
    public string? Gender { get; set; }
    public List<string>? Diagnoses { get; set; }
    public List<string>? Allergies { get; set; }
    public List<string>? ExistingConditions { get; set; }
}

public class PatientProfile
{
    public int Age { get; set; }
    public double WeightKg { get; set; }
    public string Gender { get; set; } = "";
    public List<string>? Conditions { get; set; }
    public List<string>? CurrentMedications { get; set; }
    public List<string>? Allergies { get; set; }
    public string? KidneyFunction { get; set; }
    public string? LiverFunction { get; set; }
}

public class PrescriptionAnalysis
{
    public List<MedicineAnalysisItem>? Medicines { get; set; }
    public List<DrugInteraction>? Interactions { get; set; }
    public List<TimingRecommendation>? TimingRecommendations { get; set; }
    public List<string>? FoodInteractions { get; set; }
    public List<string>? SideEffectsToWatch { get; set; }
    public List<string>? Concerns { get; set; }
    public List<string>? QuestionsForDoctor { get; set; }
    public string? RawAnalysis { get; set; }
}

public class MedicineAnalysisItem
{
    public string Name { get; set; } = "";
    public string? Purpose { get; set; }
    public string? DosageAssessment { get; set; }
    public string? DurationAssessment { get; set; }
}

public class TimingRecommendation
{
    public string Medicine { get; set; } = "";
    public string WhenToTake { get; set; } = "";
    public string? WithFood { get; set; }
    public string? SpecialInstructions { get; set; }
}

public class DosageRecommendation
{
    public string MedicineName { get; set; } = "";
    public string? RecommendedDose { get; set; }
    public string? Frequency { get; set; }
    public string? MaxDailyDose { get; set; }
    public List<string>? Adjustments { get; set; }
    public List<string>? Monitoring { get; set; }
    public string? Rationale { get; set; }
    public string? RawResponse { get; set; }
}

public class ChatMessage
{
    public bool IsUser { get; set; }
    public string Content { get; set; } = "";
    public DateTime Timestamp { get; set; }
}

public class ChatResponse
{
    public string Answer { get; set; } = "";
    public string? Disclaimer { get; set; }
}

public class ClaudeApiException : Exception
{
    public ClaudeApiException(string message) : base(message) { }
}

#endregion
