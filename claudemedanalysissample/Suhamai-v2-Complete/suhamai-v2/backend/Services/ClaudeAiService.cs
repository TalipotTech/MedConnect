using System.Text;
using System.Text.Json;
using Suhamai.Api.Data.Mongo;

namespace Suhamai.Api.Services;

/// <summary>
/// Claude AI Service for medicine information and chatbot
/// Uses Anthropic Claude API (Claude 3.5 Sonnet/Haiku)
/// </summary>
public interface IClaudeAiService
{
    Task<MedicineInfoResult> GetMedicineInfoAsync(string medicineName, string? strength = null);
    Task<ChatResponse> ChatAsync(ChatRequest request);
    Task<List<MedicineDetail>> EnrichMedicationsAsync(List<ExtractedMedication> medications);
}

public class ClaudeAiService : IClaudeAiService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ClaudeAiService> _logger;
    private readonly MongoDbContext _mongoDb;
    
    private const string CLAUDE_API_URL = "https://api.anthropic.com/v1/messages";
    private const string SONNET_MODEL = "claude-3-5-sonnet-20241022";
    private const string HAIKU_MODEL = "claude-3-5-haiku-20241022";

    public ClaudeAiService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<ClaudeAiService> logger,
        MongoDbContext mongoDb)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
        _mongoDb = mongoDb;
    }

    /// <summary>
    /// Get detailed medicine information
    /// </summary>
    public async Task<MedicineInfoResult> GetMedicineInfoAsync(string medicineName, string? strength = null)
    {
        try
        {
            // Check cache first
            var cached = await GetCachedMedicineInfoAsync(medicineName);
            if (cached != null)
            {
                _logger.LogInformation("Returning cached info for {Medicine}", medicineName);
                return new MedicineInfoResult { Success = true, Info = cached };
            }

            var prompt = GetMedicineInfoPrompt(medicineName, strength);
            var response = await CallClaudeApiAsync(prompt, SONNET_MODEL, maxTokens: 2000);

            if (!response.Success)
            {
                return new MedicineInfoResult { Success = false, Error = response.Error };
            }

            var info = JsonSerializer.Deserialize<MedicineInfo>(response.Content!, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (info != null)
            {
                // Cache the result
                await CacheMedicineInfoAsync(medicineName, info);
            }

            return new MedicineInfoResult { Success = true, Info = info };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get medicine info for {Medicine}", medicineName);
            return new MedicineInfoResult { Success = false, Error = ex.Message };
        }
    }

    /// <summary>
    /// Enrich multiple medications with detailed info
    /// </summary>
    public async Task<List<MedicineDetail>> EnrichMedicationsAsync(List<ExtractedMedication> medications)
    {
        var results = new List<MedicineDetail>();
        
        foreach (var (medication, index) in medications.Select((m, i) => (m, i)))
        {
            var infoResult = await GetMedicineInfoAsync(medication.Name, medication.Strength);
            
            results.Add(new MedicineDetail
            {
                MedicationIndex = index,
                Name = medication.Name,
                EnrichedAt = DateTime.UtcNow,
                Info = infoResult.Info ?? new MedicineInfo()
            });
        }
        
        return results;
    }

    /// <summary>
    /// Chat with AI about prescription
    /// </summary>
    public async Task<ChatResponse> ChatAsync(ChatRequest request)
    {
        try
        {
            var systemPrompt = GetChatSystemPrompt(request.PrescriptionContext);
            var messages = BuildChatMessages(systemPrompt, request.Messages, request.NewMessage);
            
            // Use Haiku for quick Q&A, Sonnet for complex questions
            var model = request.Messages.Count > 3 ? SONNET_MODEL : HAIKU_MODEL;
            
            var response = await CallClaudeApiAsync(messages, model, maxTokens: 1000);

            return new ChatResponse
            {
                Success = response.Success,
                Content = response.Content,
                Error = response.Error,
                Model = model,
                TokenUsage = response.TokenUsage
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Chat failed");
            return new ChatResponse { Success = false, Error = ex.Message };
        }
    }

    private async Task<ClaudeApiResponse> CallClaudeApiAsync(string prompt, string model, int maxTokens = 1000)
    {
        var messages = new List<object>
        {
            new { role = "user", content = prompt }
        };
        
        return await CallClaudeApiAsync(messages, model, maxTokens);
    }

    private async Task<ClaudeApiResponse> CallClaudeApiAsync(List<object> messages, string model, int maxTokens = 1000)
    {
        var apiKey = _configuration["Claude:ApiKey"] 
            ?? Environment.GetEnvironmentVariable("CLAUDE_API_KEY");

        if (string.IsNullOrEmpty(apiKey))
        {
            return new ClaudeApiResponse { Success = false, Error = "Claude API key not configured" };
        }

        var requestBody = new
        {
            model = model,
            max_tokens = maxTokens,
            messages = messages
        };

        var request = new HttpRequestMessage(HttpMethod.Post, CLAUDE_API_URL);
        request.Content = new StringContent(
            JsonSerializer.Serialize(requestBody),
            Encoding.UTF8,
            "application/json"
        );
        request.Headers.Add("x-api-key", apiKey);
        request.Headers.Add("anthropic-version", "2023-06-01");

        var response = await _httpClient.SendAsync(request);
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Claude API error: {StatusCode} - {Content}", response.StatusCode, responseContent);
            return new ClaudeApiResponse { Success = false, Error = $"API error: {response.StatusCode}" };
        }

        var claudeResponse = JsonSerializer.Deserialize<ClaudeMessageResponse>(responseContent, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        var textContent = claudeResponse?.Content?.FirstOrDefault(c => c.Type == "text")?.Text;

        return new ClaudeApiResponse
        {
            Success = true,
            Content = textContent,
            TokenUsage = new TokenUsage
            {
                Input = claudeResponse?.Usage?.InputTokens ?? 0,
                Output = claudeResponse?.Usage?.OutputTokens ?? 0,
                Total = (claudeResponse?.Usage?.InputTokens ?? 0) + (claudeResponse?.Usage?.OutputTokens ?? 0)
            }
        };
    }

    private string GetMedicineInfoPrompt(string medicineName, string? strength)
    {
        var strengthInfo = !string.IsNullOrEmpty(strength) ? $" ({strength})" : "";
        
        return $@"You are a pharmaceutical information assistant. Provide detailed information about the medicine ""{medicineName}{strengthInfo}"" in the following JSON format.

Return ONLY valid JSON, no markdown or additional text:

{{
  ""genericName"": ""the generic/salt name"",
  ""brandNames"": [""list of common brand names in India""],
  ""category"": ""drug category (e.g., Analgesic, Antibiotic, Antacid)"",
  ""description"": ""brief 2-3 sentence description of the medicine"",
  ""usedFor"": [""list of primary uses/conditions it treats""],
  ""dosageByAge"": {{
    ""adults"": {{
      ""regular"": ""standard dosage"",
      ""maximum"": ""max daily dose"",
      ""notes"": ""any specific notes""
    }},
    ""children_6_12"": {{
      ""regular"": ""dosage for 6-12 years"",
      ""maximum"": ""max daily dose"",
      ""notes"": ""notes""
    }},
    ""children_2_6"": {{
      ""regular"": ""dosage for 2-6 years"",
      ""notes"": ""notes""
    }},
    ""infants"": {{
      ""regular"": ""dosage for infants"",
      ""notes"": ""consult pediatrician""
    }}
  }},
  ""sideEffects"": {{
    ""common"": [""frequently occurring side effects""],
    ""rare"": [""less common side effects""],
    ""serious"": [""serious side effects requiring medical attention""]
  }},
  ""warnings"": [""important warnings and precautions""],
  ""contraindications"": [""conditions where medicine should not be used""],
  ""interactions"": [
    {{
      ""drug"": ""interacting drug name"",
      ""severity"": ""Low/Moderate/High"",
      ""effect"": ""effect of interaction""
    }}
  ],
  ""storage"": ""storage instructions"",
  ""pregnancy"": {{
    ""category"": ""A/B/C/D/X or Unknown"",
    ""notes"": ""safety notes for pregnancy/breastfeeding""
  }}
}}

Important:
1. Focus on information relevant to Indian market and common brands
2. Include pediatric dosing information
3. Be accurate - if unsure about something, indicate uncertainty
4. For Indian brands, mention common ones like Crocin, Dolo, Calpol for paracetamol
5. Always recommend consulting a doctor for specific medical advice";
    }

    private string GetChatSystemPrompt(PrescriptionContext? context)
    {
        var prescriptionInfo = "";
        
        if (context != null)
        {
            prescriptionInfo = $@"
The pharmacist is viewing a prescription with the following details:
- Patient: {context.PatientName ?? "Unknown"}, Age: {context.PatientAge ?? "Unknown"}
- Doctor: {context.DoctorName ?? "Unknown"}
- Diagnosis: {context.Diagnosis ?? "Not specified"}
- Medications: {string.Join(", ", context.Medications ?? new List<string>())}
";
        }

        return $@"You are a knowledgeable pharmaceutical assistant helping a pharmacist or patient understand a prescription. 
{prescriptionInfo}
Your role:
1. Answer questions about the prescribed medications accurately
2. Explain drug interactions, side effects, and dosage information
3. Provide practical advice on medication timing and administration
4. Highlight any potential concerns or important warnings
5. Use simple, clear language that a layperson can understand

Important guidelines:
- Be accurate and evidence-based
- Express uncertainty when appropriate
- Always recommend consulting a doctor for serious concerns
- Focus on practical, actionable information
- For India-specific queries, consider local brand names and practices
- Never diagnose conditions or recommend changing prescribed medications";
    }

    private List<object> BuildChatMessages(string systemPrompt, List<ChatMessage>? history, string newMessage)
    {
        var messages = new List<object>
        {
            new { role = "user", content = $"[System Instructions]\n{systemPrompt}\n\n[User Question]\n{newMessage}" }
        };

        if (history != null && history.Any())
        {
            // Build conversation history
            messages.Clear();
            
            // Add first message with system context
            var firstUserMessage = history.FirstOrDefault(m => m.Role == "user");
            if (firstUserMessage != null)
            {
                messages.Add(new 
                { 
                    role = "user", 
                    content = $"[System Instructions]\n{systemPrompt}\n\n[User Question]\n{firstUserMessage.Content}" 
                });
            }

            // Add rest of history (skip first user message as we included it above)
            foreach (var msg in history.Skip(1))
            {
                messages.Add(new { role = msg.Role, content = msg.Content });
            }

            // Add new message
            messages.Add(new { role = "user", content = newMessage });
        }

        return messages;
    }

    private async Task<MedicineInfo?> GetCachedMedicineInfoAsync(string medicineName)
    {
        var normalizedName = NormalizeMedicineName(medicineName);
        var cached = await _mongoDb.MedicineCache
            .Find(m => m.NormalizedName == normalizedName)
            .FirstOrDefaultAsync();
        
        return cached?.Info;
    }

    private async Task CacheMedicineInfoAsync(string medicineName, MedicineInfo info)
    {
        var normalizedName = NormalizeMedicineName(medicineName);
        
        var cacheEntry = new MedicineCache
        {
            MedicineName = medicineName,
            NormalizedName = normalizedName,
            Info = info,
            CachedAt = DateTime.UtcNow
        };

        await _mongoDb.MedicineCache.InsertOneAsync(cacheEntry);
    }

    private string NormalizeMedicineName(string name)
    {
        return name.ToLowerInvariant()
                   .Trim()
                   .Replace("-", "")
                   .Replace(" ", "");
    }
}

// ============================================
// REQUEST/RESPONSE MODELS
// ============================================

public class MedicineInfoResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public MedicineInfo? Info { get; set; }
}

public class ChatRequest
{
    public PrescriptionContext? PrescriptionContext { get; set; }
    public List<ChatMessage>? Messages { get; set; }
    public string NewMessage { get; set; } = string.Empty;
}

public class PrescriptionContext
{
    public string? PatientName { get; set; }
    public string? PatientAge { get; set; }
    public string? DoctorName { get; set; }
    public string? Diagnosis { get; set; }
    public List<string>? Medications { get; set; }
}

public class ChatResponse
{
    public bool Success { get; set; }
    public string? Content { get; set; }
    public string? Error { get; set; }
    public string? Model { get; set; }
    public TokenUsage? TokenUsage { get; set; }
}

public class ClaudeApiResponse
{
    public bool Success { get; set; }
    public string? Content { get; set; }
    public string? Error { get; set; }
    public TokenUsage? TokenUsage { get; set; }
}

public class ClaudeMessageResponse
{
    public List<ClaudeContentBlock>? Content { get; set; }
    public ClaudeUsage? Usage { get; set; }
}

public class ClaudeContentBlock
{
    public string Type { get; set; } = string.Empty;
    public string? Text { get; set; }
}

public class ClaudeUsage
{
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
}
