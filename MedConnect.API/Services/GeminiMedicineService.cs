using System.Text.Json;

namespace MedConnect.API.Services;

public interface IGeminiMedicineService
{
    Task<string> GetMedicineInformationAsync(string prompt, string model, int maxTokens = 8192);
}

public class GeminiMedicineService : IGeminiMedicineService
{
    private readonly ILogger<GeminiMedicineService> _logger;
    private readonly IGeminiApiClient _geminiClient;

    public GeminiMedicineService(
        ILogger<GeminiMedicineService> logger,
        IGeminiApiClient geminiClient)
    {
        _logger = logger;
        _geminiClient = geminiClient;
    }
    
    public async Task<string> GetMedicineInformationAsync(string prompt, string model, int maxTokens = 8192)
    {
        try
        {
            _logger.LogInformation("Calling Gemini API for medicine info with model: {Model}", model);

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.1,
                    topK = 40,
                    topP = 0.95,
                    maxOutputTokens = maxTokens,
                    candidateCount = 1
                }
            };

            var responseContent = await _geminiClient.GenerateContentAsync(model, requestBody);

            var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
            
            // Extract the text from the response
            if (result.TryGetProperty("candidates", out var candidates) && 
                candidates.GetArrayLength() > 0)
            {
                var candidate = candidates[0];
                if (candidate.TryGetProperty("content", out var contentObj) &&
                    contentObj.TryGetProperty("parts", out var parts) &&
                    parts.GetArrayLength() > 0)
                {
                    var part = parts[0];
                    if (part.TryGetProperty("text", out var textElement))
                    {
                        var medicineInfo = textElement.GetString() ?? "";
                        
                        // Log token usage if available
                        if (result.TryGetProperty("usageMetadata", out var usage))
                        {
                            var promptTokens = usage.TryGetProperty("promptTokenCount", out var pt) ? pt.GetInt32() : 0;
                            var candidatesTokens = usage.TryGetProperty("candidatesTokenCount", out var ct) ? ct.GetInt32() : 0;
                            var totalTokens = usage.TryGetProperty("totalTokenCount", out var tt) ? tt.GetInt32() : 0;
                            
                            _logger.LogInformation("Gemini usage - Prompt: {PromptTokens}, Response: {ResponseTokens}, Total: {TotalTokens}",
                                promptTokens, candidatesTokens, totalTokens);
                        }
                        
                        return medicineInfo;
                    }
                }
            }

            throw new Exception("Failed to extract text from Gemini response");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Gemini API for medicine info");
            throw;
        }
    }
}
