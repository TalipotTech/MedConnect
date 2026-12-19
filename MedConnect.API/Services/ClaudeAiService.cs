using MedConnect.API.DTOs;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MedConnect.API.Services;

/// <summary>
/// Claude AI Service for medicine information and chatbot functionality
/// Based on PRD-SuhamAI-v2.0 specifications
/// Uses direct HTTP API calls instead of SDK
/// </summary>
public interface IClaudeAiService
{
    Task<List<MedicineEnrichedInfo>> GetMedicineInformationAsync(List<MedicationDto> medications);
    Task<string> ChatWithContextAsync(string prescriptionContext, string userMessage, List<ChatMessageDto>? chatHistory = null, int maxTokens = 1024, string? model = null);
}

public class ClaudeAiService : IClaudeAiService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ClaudeAiService> _logger;
    private readonly IClaudeUsageMonitorService _usageMonitor;
    private readonly string _apiKey;
    private readonly string _modelName;
    private const string ApiUrl = "https://api.anthropic.com/v1/messages";

    public ClaudeAiService(
        IConfiguration configuration, 
        ILogger<ClaudeAiService> logger, 
        IHttpClientFactory httpClientFactory,
        IClaudeUsageMonitorService usageMonitor)
    {
        _logger = logger;
        _httpClient = httpClientFactory.CreateClient();
        _usageMonitor = usageMonitor;
        
        _apiKey = configuration["Claude:ApiKey"] 
            ?? throw new InvalidOperationException("Claude API key not configured");
        
        _modelName = configuration["Claude:Model"] ?? "claude-haiku-4-5";
        
        // Set extended timeout for comprehensive medicine queries (up to 5 minutes)
        _httpClient.Timeout = TimeSpan.FromMinutes(5);
        
        _httpClient.DefaultRequestHeaders.Add("x-api-key", _apiKey);
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
    }

    public async Task<List<MedicineEnrichedInfo>> GetMedicineInformationAsync(List<MedicationDto> medications)
    {
        try
        {
            var medicineList = medications
                .Where(m => !string.IsNullOrEmpty(m.DrugName))
                .Select(m => $"- {m.DrugName} {m.Dosage}")
                .ToList();

            if (!medicineList.Any())
            {
                return new List<MedicineEnrichedInfo>();
            }

            var prompt = $@"You are a pharmaceutical expert providing detailed medicine information for pharmacists.

Medications to analyze:
{string.Join("\n", medicineList)}

For EACH medication, provide comprehensive information in this EXACT JSON structure:
{{
    ""medicines"": [
        {{
            ""medicineName"": ""<exact name from prescription>"",
            ""genericName"": ""<generic/chemical name>"",
            ""brandNames"": [""brand1"", ""brand2""],
            ""category"": ""<therapeutic category>"",
            ""description"": ""<brief description of what this medicine does>"",
            ""usedFor"": [""indication1"", ""indication2""],
            ""dosageByAge"": {{
                ""adults"": ""<typical adult dosage>"",
                ""children6To12"": ""<children 6-12 years dosage>"",
                ""children2To6"": ""<children 2-6 years dosage>"",
                ""infants"": ""<infants dosage or 'Not recommended'>"",
                ""maxDaily"": ""<maximum daily dose>""
            }},
            ""sideEffects"": {{
                ""common"": [""effect1"", ""effect2""],
                ""rare"": [""effect1""],
                ""serious"": [""effect1""]
            }},
            ""warnings"": [""warning1"", ""warning2""],
            ""contraindications"": [""condition1"", ""condition2""],
            ""interactions"": [""drug1"", ""drug2""],
            ""storageInstructions"": ""<storage requirements>""
        }}
    ]
}}

IMPORTANT RULES:
1. Be medically accurate and cite Indian Pharmacopoeia or WHO guidelines when relevant
2. Use clear, professional language suitable for pharmacists
3. Include both generic and brand names commonly used in India
4. Mention specific warnings for pregnancy, breastfeeding, children, elderly
5. If a medicine is not found or illegible, set all fields to null except medicineName
6. Return ONLY valid JSON, no markdown formatting
7. Include dosing for different age groups relevant to Indian medical practice";

            var requestBody = new Dictionary<string, object>
            {
                ["model"] = _modelName,
                ["max_tokens"] = 4096,
                ["messages"] = new[]
                {
                    new { role = "user", content = prompt }
                }
            };
            if (AcceptsTemperature(_modelName)) requestBody["temperature"] = 0.3;

            var jsonContent = JsonSerializer.Serialize(requestBody);
            var httpContent = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            _logger.LogInformation("Requesting medicine information from Claude for {Count} medications", medicineList.Count);

            var response = await _httpClient.PostAsync(ApiUrl, httpContent);
            response.EnsureSuccessStatusCode();

            var responseContent = await response.Content.ReadAsStringAsync();
            var claudeResponse = JsonSerializer.Deserialize<ClaudeApiResponse>(responseContent);

            // Record usage
            if (claudeResponse?.Usage != null)
            {
                _usageMonitor.RecordUsage(
                    claudeResponse.Usage.InputTokens,
                    claudeResponse.Usage.OutputTokens,
                    _modelName);
            }

            var responseText = ReplyText(claudeResponse);

            // Clean response (remove markdown if present)
            responseText = responseText.Replace("```json", "").Replace("```", "").Trim();

            // If response doesn't start with {, it's plain text - create simple response
            if (!responseText.StartsWith("{"))
            {
                _logger.LogWarning("Claude returned non-JSON response: {Response}", responseText.Substring(0, Math.Min(100, responseText.Length)));
                return new List<MedicineEnrichedInfo>();
            }

            // Parse JSON
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var result = JsonSerializer.Deserialize<MedicineInfoResponse>(responseText, options);

            if (result?.Medicines == null)
            {
                _logger.LogWarning("Claude returned null or invalid medicine information");
                return new List<MedicineEnrichedInfo>();
            }

            _logger.LogInformation("Successfully retrieved medicine information for {Count} medications", result.Medicines.Count);

            return result.Medicines;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting medicine information from Claude");
            return new List<MedicineEnrichedInfo>();
        }
    }

    public async Task<string> ChatWithContextAsync(string prescriptionContext, string userMessage, List<ChatMessageDto>? chatHistory = null, int maxTokens = 1024, string? model = null)
    {
        var modelName = string.IsNullOrWhiteSpace(model) ? _modelName : model;
        try
        {
            var systemPrompt = $@"You are an expert pharmaceutical assistant helping a pharmacist understand a prescription and answer medication-related questions.

PRESCRIPTION CONTEXT:
{prescriptionContext}

GUIDELINES:
1. Answer questions about the medications, dosages, interactions, and side effects
2. Be accurate and cite medical sources when possible
3. Recommend consulting a doctor for serious concerns or diagnosis
4. Use clear, professional language
5. Focus on practical pharmaceutical guidance
6. Mention any potential drug interactions or contraindications
7. If asked about patient-specific concerns (age, conditions), provide general guidance but recommend doctor consultation

Keep responses concise (2-3 paragraphs) unless asked for detailed information.";

            // Build system prompt with context
            var fullSystemPrompt = systemPrompt;
            if (!string.IsNullOrWhiteSpace(prescriptionContext))
            {
                fullSystemPrompt = $"{prescriptionContext}\n\n{systemPrompt}";
            }

            var messages = new List<object>();

            // Add chat history if provided (ensure alternating user/assistant)
            if (chatHistory != null && chatHistory.Any())
            {
                foreach (var msg in chatHistory.TakeLast(5)) // Last 5 messages for context
                {
                    messages.Add(new { role = msg.Role, content = msg.Content });
                }
            }

            // Add current user message
            messages.Add(new { role = "user", content = userMessage });

            // Ensure messages is not empty and starts with user
            if (!messages.Any())
            {
                _logger.LogError("No messages to send to Claude");
                return "Error: No message provided";
            }

            var requestBody = new Dictionary<string, object>
            {
                ["model"] = modelName,
                ["max_tokens"] = maxTokens,
                ["system"] = fullSystemPrompt,
                ["messages"] = messages.ToArray()
            };
            if (AcceptsTemperature(modelName)) requestBody["temperature"] = 0.7;

            var jsonContent = JsonSerializer.Serialize(requestBody);
            var httpContent = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            _logger.LogInformation("Sending chat message to Claude");
            _logger.LogDebug("Request payload: {Payload}", jsonContent);

            var response = await _httpClient.PostAsync(ApiUrl, httpContent);
            
            var responseContent = await response.Content.ReadAsStringAsync();
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Claude API error: {StatusCode} - {Response}", response.StatusCode, responseContent);
                return "I apologize, but I couldn't connect to the AI service. Please try again later.";
            }

            var claudeResponse = JsonSerializer.Deserialize<ClaudeApiResponse>(responseContent);

            // Record usage
            if (claudeResponse?.Usage != null)
            {
                _usageMonitor.RecordUsage(
                    claudeResponse.Usage.InputTokens,
                    claudeResponse.Usage.OutputTokens,
                    modelName);
            }

            var responseText = ReplyText(claudeResponse);
            if (string.IsNullOrEmpty(responseText))
                responseText = "I apologize, but I couldn't generate a response. Please try again.";

            return responseText;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in Claude chat");
            return "I apologize, but I encountered an error. Please try your question again.";
        }
    }

    /// <summary>
    /// Claude Opus 4.7 and later, and every 5-series model, reject temperature/top_p/top_k with a 400.
    /// Only the older models that accept it get it.
    /// </summary>
    private static bool AcceptsTemperature(string model) => TemperatureModels.IsMatch(model);

    // claude-3*, claude-haiku-4*, claude-sonnet-4*, and claude-opus-4 up to 4.6 (bare or dated IDs).
    private static readonly System.Text.RegularExpressions.Regex TemperatureModels = new(
        @"^claude-(3|haiku-4|sonnet-4|opus-4(-[0-6])?($|-\d{8}))",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    /// <summary>
    /// The reply's text. Current models (e.g. Opus 5.5) start with thinking blocks, so pick the
    /// blocks whose type is "text" instead of reading the first block.
    /// </summary>
    private static string ReplyText(ClaudeApiResponse? response) =>
        string.Concat(response?.Content?
            .Where(b => b.Type is null or "text")
            .Select(b => b.Text ?? "") ?? Enumerable.Empty<string>());

    // Helper classes for API communication
    private class ClaudeApiResponse
    {
        [JsonPropertyName("content")]
        public List<ContentBlock>? Content { get; set; }
        
        [JsonPropertyName("usage")]
        public UsageInfo? Usage { get; set; }
    }

    private class ContentBlock
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("text")]
        public string? Text { get; set; }
    }
    
    private class UsageInfo
    {
        [JsonPropertyName("input_tokens")]
        public int InputTokens { get; set; }
        
        [JsonPropertyName("output_tokens")]
        public int OutputTokens { get; set; }
    }

    private class MedicineInfoResponse
    {
        public List<MedicineEnrichedInfo> Medicines { get; set; } = new();
    }
}

