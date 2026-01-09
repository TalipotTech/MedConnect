using System.Text;
using System.Text.Json;
using Google.Apis.Auth.OAuth2;

namespace MedConnect.API.Services;

public interface IGeminiMedicineService
{
    Task<string> GetMedicineInformationAsync(string prompt, string model, int maxTokens = 8192);
}

public class GeminiMedicineService : IGeminiMedicineService
{
    private readonly ILogger<GeminiMedicineService> _logger;
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly string _projectId;
    private readonly string _location;
    
    public GeminiMedicineService(
        IConfiguration configuration,
        ILogger<GeminiMedicineService> logger,
        IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
        
        _projectId = configuration["GCP:ProjectId"] ?? throw new Exception("GCP:ProjectId not configured");
        _location = configuration["GCP:Location"] ?? "us-central1";
    }
    
    public async Task<string> GetMedicineInformationAsync(string prompt, string model, int maxTokens = 8192)
    {
        try
        {
            _logger.LogInformation("Calling Gemini API for medicine info with model: {Model}", model);

            var accessToken = await GetAccessTokenAsync();
            var endpoint = $"https://{_location}-aiplatform.googleapis.com/v1/projects/{_projectId}/locations/{_location}/publishers/google/models/{model}:generateContent";
            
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

            using var httpClient = _httpClientFactory.CreateClient();
            httpClient.DefaultRequestHeaders.Authorization = 
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await httpClient.PostAsync(endpoint, content);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Gemini API error: {StatusCode} - {Response}", 
                    response.StatusCode, responseContent);
                throw new Exception($"Gemini API error: {response.StatusCode}");
            }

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
    
    private async Task<string> GetAccessTokenAsync()
    {
        try
        {
            var keyFilePath = _configuration["GCP:ServiceAccountKeyPath"] 
                ?? throw new Exception("GCP:ServiceAccountKeyPath not configured");

            // Convert to absolute path if relative
            if (!Path.IsPathRooted(keyFilePath))
            {
                keyFilePath = Path.Combine(Directory.GetCurrentDirectory(), keyFilePath);
            }

            _logger.LogInformation("Looking for GCP service account key at: {KeyPath}", keyFilePath);

            if (!File.Exists(keyFilePath))
            {
                throw new FileNotFoundException($"Service account key file not found: {keyFilePath}");
            }

            _logger.LogInformation("Loading GCP credentials from: {KeyPath}", keyFilePath);
            
            var credential = GoogleCredential.FromFile(keyFilePath)
                .CreateScoped("https://www.googleapis.com/auth/cloud-platform");

            var token = await credential.UnderlyingCredential.GetAccessTokenForRequestAsync();
            
            if (string.IsNullOrEmpty(token))
            {
                throw new Exception("Failed to get access token - token is null or empty");
            }

            _logger.LogInformation("Successfully obtained GCP access token");
            return token;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting GCP access token");
            throw;
        }
    }
}
