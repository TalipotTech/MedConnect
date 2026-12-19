using MedConnect.API.DTOs;
using MedConnect.API.Models.MongoDB;
using MedConnect.API.Models;
using MedConnect.API.Repositories;
using MongoDB.Bson;
using System.Text.Json;

namespace MedConnect.API.Services;

public interface IMedicineInfoService
{
    Task<MedicineInfoResponse> GetMedicineInformationAsync(string medicineName, int? patientAge = null, bool forceRefresh = false);
    Task<EnhancedMedicineInfoResponse> GetEnhancedMedicineInformationAsync(string medicineName, int? patientAge = null, bool forceRefresh = false, AiModelType? modelType = null);
    Task<Dictionary<string, object>> GetMedicineInfoWithModelAsync(string medicineName, int? patientAge = null, bool forceRefresh = false, AiModelType? modelType = null);
    Task<List<MedicineDocument>> EnrichMedicinesAsync(List<MedicineDocument> medicines, int? patientAge = null);
    Task<List<EnhancedMedicineCache>> GetMedicineVersionHistoryAsync(string medicineName);
    Task<Dictionary<string, object>> CompareMedicineVersionsAsync(string versionId1, string versionId2);
}

public class MedicineInfoService : IMedicineInfoService
{
    private readonly IClaudeAiService _claudeService;
    private readonly IGeminiMedicineService _geminiService;
    private readonly IAiModelConfigService _modelConfigService;
    private readonly IMedicinePromptService _promptService;
    private readonly IEnhancedMedicineCacheRepository _enhancedCacheRepository;
    private readonly IBasicMedicineCacheRepository _basicCacheRepository;
    private readonly ILogger<MedicineInfoService> _logger;
    // Model for the basic medicine-info call: same key and fallback ClaudeAiService uses by default
    // (Claude:Model, env Claude__Model), read here so the cache/DataSource label names the real model.
    private readonly string _basicModelName;
    // Model tier for the enhanced (8-tab) medicine details shown to doctors and pharmacists:
    // Prescriptions:EnhancedMedicineModel = ClaudeOpus (default) | ClaudeSonnet | ClaudeHaiku | GeminiPro | GeminiFlash.
    // The model id itself comes from the catalog (Claude:Models:Opus:Name etc.).
    private readonly AiModelType _enhancedModelType;

    public MedicineInfoService(
        IClaudeAiService claudeService,
        IGeminiMedicineService geminiService,
        IAiModelConfigService modelConfigService,
        IMedicinePromptService promptService,
        IEnhancedMedicineCacheRepository enhancedCacheRepository,
        IBasicMedicineCacheRepository basicCacheRepository,
        ILogger<MedicineInfoService> logger,
        IConfiguration configuration)
    {
        _basicModelName = configuration["Claude:Model"] ?? "claude-haiku-4-5";
        _enhancedModelType = Enum.TryParse<AiModelType>(configuration["Prescriptions:EnhancedMedicineModel"], true, out var enhanced)
            ? enhanced
            : AiModelType.ClaudeOpus;
        _claudeService = claudeService;
        _geminiService = geminiService;
        _modelConfigService = modelConfigService;
        _promptService = promptService;
        _enhancedCacheRepository = enhancedCacheRepository;
        _basicCacheRepository = basicCacheRepository;
        _logger = logger;
    }

    public async Task<MedicineInfoResponse> GetMedicineInformationAsync(string medicineName, int? patientAge = null, bool forceRefresh = false)
    {
        try
        {
            _logger.LogInformation("Fetching medicine information for {MedicineName} (forceRefresh: {ForceRefresh})", 
                medicineName, forceRefresh);

            // Check cache first (unless force refresh is requested)
            if (!forceRefresh)
            {
                var cachedData = await _basicCacheRepository.GetCurrentVersionAsync(medicineName);
                
                if (cachedData != null && !await _basicCacheRepository.IsDataExpiredAsync(medicineName))
                {
                    _logger.LogInformation("Using cached basic data for {MedicineName} v{Version} (age: {Age} days)", 
                        medicineName, 
                        cachedData.Version,
                        (DateTime.UtcNow - cachedData.CreatedAt).Days);

                    var jsonString = cachedData.Data.ToJson();
                    var response = JsonSerializer.Deserialize<MedicineInfoResponse>(jsonString);
                    
                    if (response != null)
                    {
                        response.Name = medicineName;
                        return response;
                    }
                }
            }

            // Fetch fresh data from AI
            var prompt = $@"Provide detailed pharmaceutical information about the medicine: {medicineName}

Include:
1. Generic name (if brand name provided)
2. Brief description of what it's used for
3. Dosage recommendations by age group:
   - Infant (0-2 years)
   - Child (2-12 years)
   - Teen (12-18 years)
   - Adult (18-65 years)
   - Elderly (65+ years)
   - Pregnant women
   - Breastfeeding mothers
4. Common side effects (list top 5-7)
5. Important warnings and precautions (list top 5)
6. Drug interactions (list common ones)
7. Storage instructions

{(patientAge.HasValue ? $"The patient is {patientAge} years old. Highlight the relevant dosage." : "")}

Format the response as JSON with these fields:
{{
  ""genericName"": ""string"",
  ""description"": ""string"",
  ""dosageByAge"": {{
    ""infant"": ""string"",
    ""child"": ""string"",
    ""teen"": ""string"",
    ""adult"": ""string"",
    ""elderly"": ""string"",
    ""pregnant"": ""string"",
    ""breastfeeding"": ""string""
  }},
  ""sideEffects"": [""string""],
  ""warnings"": [""string""],
  ""interactions"": [""string""],
  ""storageInstructions"": ""string""
}}

IMPORTANT: Output ONLY valid, complete JSON. No markdown, no code blocks, no extra text. Ensure all objects and arrays are properly closed.";

            // 4096, not the 1024 chat default: current Claude models answer this 7-age-group prompt
            // in ~1.2-2k tokens, and a cut-off reply is unparseable JSON (fallback "not available").
            var jsonResponse = await _claudeService.ChatWithContextAsync("", prompt, null, maxTokens: 4096, model: _basicModelName);
            
            // Clean the response - remove markdown code fences if present
            var cleanedJson = CleanJsonResponse(jsonResponse);
            
            // Log for debugging
            _logger.LogDebug("Medicine JSON response length: {Length}", cleanedJson?.Length ?? 0);
            
            // Parse JSON response with lenient options
            var options = new System.Text.Json.JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true,
                ReadCommentHandling = System.Text.Json.JsonCommentHandling.Skip
            };
            
            var medicineInfo = System.Text.Json.JsonSerializer.Deserialize<MedicineInfoResponse>(cleanedJson, options);
            
            if (medicineInfo == null)
            {
                _logger.LogWarning("Failed to parse medicine information for {MedicineName}", medicineName);
                return CreateDefaultMedicineInfo(medicineName);
            }

            medicineInfo.Name = medicineName;
            
            // Save to cache for future use
            try
            {
                var bsonDoc = BsonDocument.Parse(cleanedJson);
                await _basicCacheRepository.SaveOrUpdateAsync(
                    medicineName,
                    bsonDoc,
                    _basicModelName
                );
                
                _logger.LogInformation("Cached basic medicine data for {MedicineName}", medicineName);
            }
            catch (Exception cacheEx)
            {
                _logger.LogWarning(cacheEx, "Failed to cache basic medicine data for {MedicineName}, but returning fresh data", medicineName);
            }
            
            return medicineInfo;
        }
        catch (System.Text.Json.JsonException jsonEx)
        {
            _logger.LogError(jsonEx, "JSON parsing error for medicine information for {MedicineName}. Error: {ErrorMessage}", 
                medicineName, 
                jsonEx.Message);
            return CreateDefaultMedicineInfo(medicineName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching medicine information for {MedicineName}", medicineName);
            return CreateDefaultMedicineInfo(medicineName);
        }
    }

    public async Task<List<MedicineDocument>> EnrichMedicinesAsync(List<MedicineDocument> medicines, int? patientAge = null)
    {
        try
        {
            _logger.LogInformation("Enriching {Count} medicines with AI data", medicines.Count);

            var enrichedMedicines = new List<MedicineDocument>();

            foreach (var medicine in medicines)
            {
                try
                {
                    var medicineInfo = await GetMedicineInformationAsync(medicine.Name, patientAge);

                    // Enrich medicine document
                    medicine.GenericName = medicineInfo.GenericName;
                    medicine.DosageByAge = new DosageByAgeDocument
                    {
                        Infant = medicineInfo.DosageByAge?.Infant,
                        Child = medicineInfo.DosageByAge?.Child,
                        Teen = medicineInfo.DosageByAge?.Teen,
                        Adult = medicineInfo.DosageByAge?.Adult,
                        Elderly = medicineInfo.DosageByAge?.Elderly,
                        Pregnant = medicineInfo.DosageByAge?.Pregnant,
                        Breastfeeding = medicineInfo.DosageByAge?.Breastfeeding
                    };
                    medicine.SideEffects = medicineInfo.SideEffects;
                    medicine.Warnings = medicineInfo.Warnings;
                    medicine.Interactions = medicineInfo.Interactions;
                    medicine.AiEnriched = true;
                    medicine.EnrichedAt = DateTime.UtcNow;

                    enrichedMedicines.Add(medicine);

                    // Add small delay to avoid rate limiting
                    await Task.Delay(500);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to enrich medicine {MedicineName}", medicine.Name);
                    enrichedMedicines.Add(medicine); // Add without enrichment
                }
            }

            _logger.LogInformation("Successfully enriched {Count}/{Total} medicines", 
                enrichedMedicines.Count(m => m.AiEnriched), medicines.Count);

            return enrichedMedicines;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error enriching medicines");
            return medicines; // Return original list on error
        }
    }

    private MedicineInfoResponse CreateDefaultMedicineInfo(string medicineName)
    {
        return new MedicineInfoResponse
        {
            Name = medicineName,
            Description = "Information not available. Please consult a healthcare professional.",
            SideEffects = new List<string> { "Information not available" },
            Warnings = new List<string> { "Consult your doctor before taking this medicine" }
        };
    }

    private string CleanJsonResponse(string response)
    {
        if (string.IsNullOrWhiteSpace(response))
            return response;

        // Remove markdown code fences
        var cleaned = response.Trim();
        
        // Remove ```json and ``` markers
        if (cleaned.StartsWith("```json"))
        {
            cleaned = cleaned.Substring(7); // Remove ```json
        }
        else if (cleaned.StartsWith("```"))
        {
            cleaned = cleaned.Substring(3); // Remove ```
        }

        if (cleaned.EndsWith("```"))
        {
            cleaned = cleaned.Substring(0, cleaned.Length - 3); // Remove trailing ```
        }

        cleaned = cleaned.Trim();
        
        // Try to find JSON object boundaries if there's extra text
        var jsonStart = cleaned.IndexOf('{');
        var jsonEnd = cleaned.LastIndexOf('}');
        
        if (jsonStart >= 0 && jsonEnd > jsonStart)
        {
            cleaned = cleaned.Substring(jsonStart, jsonEnd - jsonStart + 1);
        }
        
        // Validate JSON completeness by checking balanced braces
        if (!IsJsonComplete(cleaned))
        {
            _logger.LogWarning("JSON appears incomplete - unbalanced braces or brackets");
        }

        return cleaned;
    }
    
    private bool IsJsonComplete(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return false;
            
        int braceCount = 0;
        int bracketCount = 0;
        bool inString = false;
        bool escaped = false;
        
        foreach (char c in json)
        {
            if (escaped)
            {
                escaped = false;
                continue;
            }
            
            if (c == '\\')
            {
                escaped = true;
                continue;
            }
            
            if (c == '"')
            {
                inString = !inString;
                continue;
            }
            
            if (inString)
                continue;
                
            if (c == '{') braceCount++;
            else if (c == '}') braceCount--;
            else if (c == '[') bracketCount++;
            else if (c == ']') bracketCount--;
        }
        
        return braceCount == 0 && bracketCount == 0 && !inString;
    }

    public async Task<EnhancedMedicineInfoResponse> GetEnhancedMedicineInformationAsync(
        string medicineName, 
        int? patientAge = null, 
        bool forceRefresh = false,
        AiModelType? modelType = null)
    {
        try
        {
            // Default to the configured advanced model (Prescriptions:EnhancedMedicineModel)
            var selectedModel = modelType ?? _enhancedModelType;
            var modelConfig = _modelConfigService.GetModelConfig(selectedModel);
            
            _logger.LogInformation("Fetching enhanced medicine information for {MedicineName} using {Model} (forceRefresh: {ForceRefresh})", 
                medicineName, selectedModel, forceRefresh);

            // Check cache first (unless force refresh is requested)
            if (!forceRefresh)
            {
                var cachedData = await _enhancedCacheRepository.GetCurrentVersionAsync(medicineName);

                // Details made by another model (e.g. the earlier Haiku default) are fetched again with
                // the current one and saved as a new version.
                // Details made from the earlier mismatched prompt have no dosageByAge (the Dosage tab) and
                // are fetched again too.
                if (cachedData != null && !cachedData.Data.Contains("dosageByAge"))
                {
                    _logger.LogInformation("Cached data for {MedicineName} v{Version} lacks dosageByAge; fetching again",
                        medicineName, cachedData.Version);
                    cachedData = null;
                }
                else if (cachedData != null && !string.Equals(cachedData.ModelVersion, modelConfig.Name, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogInformation("Cached data for {MedicineName} was made by {CachedModel}; fetching with {Model}",
                        medicineName, string.IsNullOrWhiteSpace(cachedData.ModelVersion) ? cachedData.Source : cachedData.ModelVersion, modelConfig.Name);
                    cachedData = null;
                }
                
                if (cachedData != null && !await _enhancedCacheRepository.IsDataExpiredAsync(medicineName))
                {
                    _logger.LogInformation("Using cached enhanced data for {MedicineName} v{Version} (age: {Age} days)", 
                        medicineName, 
                        cachedData.Version,
                        (DateTime.UtcNow - cachedData.CreatedAt).Days);

                    // Convert BsonDocument back to EnhancedMedicineInfoResponse
                    // Same lenient options as a fresh reply, so cached and fresh details read the same fields.
                    var jsonString = cachedData.Data.ToJson();
                    var response = JsonSerializer.Deserialize<EnhancedMedicineInfoResponse>(jsonString, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        AllowTrailingCommas = true,
                        ReadCommentHandling = JsonCommentHandling.Skip
                    });
                    
                    if (response != null)
                    {
                        response.Name = medicineName;
                        response.CachedVersion = cachedData.Version;
                        response.CachedAt = cachedData.CreatedAt;
                        // ModelVersion holds the model id; entries cached before it was stored fall back to Source.
                        response.DataSource = $"{(string.IsNullOrWhiteSpace(cachedData.ModelVersion) ? cachedData.Source : cachedData.ModelVersion)} (cached)";
                        return response;
                    }
                }
                else if (cachedData != null)
                {
                    _logger.LogInformation("Cached data for {MedicineName} has expired, fetching fresh data", medicineName);
                }
            }

            // Get appropriate prompt based on model capabilities
            var prompt = _promptService.GetPrompt(medicineName, modelConfig.UseSimplifiedPrompt, patientAge);
            
            // Route to appropriate AI service based on provider
            string jsonResponse;
            if (modelConfig.Provider == "claude")
            {
                _logger.LogInformation("Using Claude model: {ModelName}", modelConfig.Name);
                jsonResponse = await _claudeService.ChatWithContextAsync("", prompt, null, maxTokens: modelConfig.MaxTokens, model: modelConfig.Name);
            }
            else if (modelConfig.Provider == "gemini")
            {
                _logger.LogInformation("Using Gemini model: {ModelName}", modelConfig.Name);
                jsonResponse = await _geminiService.GetMedicineInformationAsync(prompt, modelConfig.Name, modelConfig.MaxTokens);
            }
            else
            {
                throw new Exception($"Unknown AI provider: {modelConfig.Provider}");
            }
            
            // Clean the response - remove markdown code fences if present
            var cleanedJson = CleanJsonResponse(jsonResponse);
            
            // Log the JSON for debugging if there's an issue
            _logger.LogDebug("Enhanced medicine JSON response length: {Length} using model {Model}", 
                cleanedJson?.Length ?? 0, selectedModel);
            
            // Parse JSON response with lenient options
            var options = new System.Text.Json.JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true,
                ReadCommentHandling = System.Text.Json.JsonCommentHandling.Skip
            };
            
            var medicineInfo = System.Text.Json.JsonSerializer.Deserialize<EnhancedMedicineInfoResponse>(cleanedJson, options);
            
            if (medicineInfo == null)
            {
                _logger.LogWarning("Failed to parse enhanced medicine information for {MedicineName}", medicineName);
                return CreateDefaultEnhancedMedicineInfo(medicineName);
            }

            medicineInfo.Name = medicineName;
            
            // Save to cache for future use
            try
            {
                var bsonDoc = BsonDocument.Parse(cleanedJson);
                var cachedVersion = await _enhancedCacheRepository.SaveOrUpdateAsync(
                    medicineName,
                    bsonDoc,
                    modelConfig.Provider == "claude" ? "Claude" : "Gemini",
                    modelConfig.Name
                );
                
                medicineInfo.CachedVersion = cachedVersion.Version;
                medicineInfo.CachedAt = cachedVersion.CreatedAt;
                medicineInfo.DataSource = $"{modelConfig.Name} (fresh)";
                
                _logger.LogInformation("Cached enhanced medicine data for {MedicineName} as v{Version}", 
                    medicineName, cachedVersion.Version);
            }
            catch (Exception cacheEx)
            {
                _logger.LogWarning(cacheEx, "Failed to cache enhanced medicine data for {MedicineName}, but returning fresh data", medicineName);
            }
            
            return medicineInfo;
        }
        catch (System.Text.Json.JsonException jsonEx)
        {
            _logger.LogError(jsonEx, "JSON parsing error for enhanced medicine information for {MedicineName}. JSON preview: {JsonPreview}", 
                medicineName, 
                jsonEx.Message);
            return CreateDefaultEnhancedMedicineInfo(medicineName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching enhanced medicine information for {MedicineName}", medicineName);
            return CreateDefaultEnhancedMedicineInfo(medicineName);
        }
    }

    public async Task<Dictionary<string, object>> GetMedicineInfoWithModelAsync(
        string medicineName, 
        int? patientAge = null, 
        bool forceRefresh = false,
        AiModelType? modelType = null)
    {
        try
        {
            // Default to ClaudeHaiku if no model specified
            var selectedModel = modelType ?? AiModelType.ClaudeHaiku;
            var modelConfig = _modelConfigService.GetModelConfig(selectedModel);
            
            _logger.LogInformation("Fetching medicine information for {MedicineName} using {Model} (forceRefresh: {ForceRefresh})", 
                medicineName, selectedModel, forceRefresh);

            // Check cache first (unless force refresh is requested)
            if (!forceRefresh)
            {
                var cachedData = await _enhancedCacheRepository.GetCurrentVersionAsync(medicineName);
                
                if (cachedData != null && !await _enhancedCacheRepository.IsDataExpiredAsync(medicineName))
                {
                    _logger.LogInformation("Using cached data for {MedicineName}", medicineName);
                    
                    var jsonString = cachedData.Data.ToJson();
                    var cachedDict = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonString);
                    
                    if (cachedDict != null)
                    {
                        cachedDict["_cached"] = true;
                        cachedDict["_cachedAt"] = cachedData.CreatedAt;
                        cachedDict["_version"] = cachedData.Version;
                        return cachedDict;
                    }
                }
            }
            else
            {
                _logger.LogInformation("Bypassing cache (forceRefresh=true) for {MedicineName}", medicineName);
            }

            // Get appropriate prompt based on model capabilities
            var prompt = _promptService.GetPrompt(medicineName, modelConfig.UseSimplifiedPrompt, patientAge);
            
            // Route to appropriate AI service based on provider
            string jsonResponse;
            if (modelConfig.Provider == "claude")
            {
                _logger.LogInformation("Using Claude model: {ModelName}", modelConfig.Name);
                jsonResponse = await _claudeService.ChatWithContextAsync("", prompt, null, maxTokens: modelConfig.MaxTokens, model: modelConfig.Name);
            }
            else if (modelConfig.Provider == "gemini")
            {
                _logger.LogInformation("Using Gemini model: {ModelName}", modelConfig.Name);
                jsonResponse = await _geminiService.GetMedicineInformationAsync(prompt, modelConfig.Name, modelConfig.MaxTokens);
            }
            else
            {
                throw new Exception($"Unknown AI provider: {modelConfig.Provider}");
            }
            
            // Clean the response
            var cleanedJson = CleanJsonResponse(jsonResponse);
            
            _logger.LogDebug("Medicine JSON response length: {Length} using model {Model}", 
                cleanedJson?.Length ?? 0, selectedModel);
            
            // Parse as Dictionary to avoid DTO structure issues
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true,
                ReadCommentHandling = JsonCommentHandling.Skip
            };
            
            var medicineDict = JsonSerializer.Deserialize<Dictionary<string, object>>(cleanedJson, options);
            
            if (medicineDict == null)
            {
                _logger.LogWarning("Failed to parse medicine information for {MedicineName}", medicineName);
                return new Dictionary<string, object>
                {
                    ["name"] = medicineName,
                    ["error"] = "Failed to parse AI response",
                    ["_model"] = selectedModel.ToString(),
                    ["_simplified"] = modelConfig.UseSimplifiedPrompt
                };
            }

            // Add metadata
            medicineDict["_model"] = selectedModel.ToString();
            medicineDict["_simplified"] = modelConfig.UseSimplifiedPrompt;
            medicineDict["_cached"] = false;
            
            // Try to cache for future use
            try
            {
                var bsonDoc = BsonDocument.Parse(cleanedJson);
                await _enhancedCacheRepository.SaveOrUpdateAsync(
                    medicineName,
                    bsonDoc,
                    modelConfig.Provider,
                    modelConfig.Name
                );
            }
            catch (Exception cacheEx)
            {
                _logger.LogWarning(cacheEx, "Failed to cache medicine data for {MedicineName}", medicineName);
            }
            
            return medicineDict;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching medicine information for {MedicineName}", medicineName);
            return new Dictionary<string, object>
            {
                ["name"] = medicineName,
                ["error"] = ex.Message,
                ["_model"] = modelType?.ToString() ?? "unknown"
            };
        }
    }

    private EnhancedMedicineInfoResponse CreateDefaultEnhancedMedicineInfo(string medicineName)
    {
        return new EnhancedMedicineInfoResponse
        {
            Name = medicineName,
            GenericName = medicineName,
            DrugClass = "Information not available",
            ApprovedUses = new List<string> { "Information not available. Please consult a healthcare professional." },
            Contraindications = new List<string> { "Consult your doctor before taking this medicine" },
            SideEffects = new SideEffectsByFrequencyDto
            {
                Common = new List<string> { "Information not available" }
            }
        };
    }

    public async Task<List<EnhancedMedicineCache>> GetMedicineVersionHistoryAsync(string medicineName)
    {
        return await _enhancedCacheRepository.GetVersionHistoryAsync(medicineName);
    }

    public async Task<Dictionary<string, object>> CompareMedicineVersionsAsync(string versionId1, string versionId2)
    {
        return await _enhancedCacheRepository.CompareVersionsAsync(versionId1, versionId2);
    }
}
