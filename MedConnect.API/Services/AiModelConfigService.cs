using MedConnect.API.Models;

namespace MedConnect.API.Services;

public interface IAiModelConfigService
{
    ModelConfig GetModelConfig(AiModelType modelType);
    List<ModelConfigDto> GetAvailableModels();
}

/// <summary>
/// Catalog of AI models available for runtime selection.
/// Claude entries are read from configuration (<c>Claude:Models:{Haiku|Sonnet|Opus}:{Name|MaxTokens|Description}</c>)
/// with the hardcoded values below as fallback, so a deployment can pin/upgrade a model via
/// <c>Claude__Models__Sonnet__Name</c> etc. without a code change.
/// Gemini entries follow <c>VertexAI:FlashModel</c> / <c>VertexAI:ProModel</c> the same way.
/// </summary>
public class AiModelConfigService : IAiModelConfigService
{
    // Current Claude model IDs (verified 2026-08-17 against the Anthropic model catalog;
    // Opus updated to claude-opus-5-5 on 2026-12-19, the current Opus in the model overview).
    // The previous catalog (claude-3-haiku-20240307 / claude-3-sonnet-20240229 / claude-3-opus-20240229)
    // pointed at retired models and every Claude call 404'd.
    private const string DefaultHaikuModel = "claude-haiku-4-5";
    private const string DefaultSonnetModel = "claude-sonnet-4-6";
    private const string DefaultOpusModel = "claude-opus-5-5";
    private const int DefaultClaudeMaxTokens = 8192; // conservative for cost; all three tiers support far more

    private readonly Dictionary<AiModelType, ModelConfig> _modelConfigs;

    public AiModelConfigService(IConfiguration configuration)
    {
        _modelConfigs = new Dictionary<AiModelType, ModelConfig>
        {
            {
                AiModelType.ClaudeHaiku, ClaudeFromConfig(configuration, "Haiku",
                    DefaultHaikuModel,
                    "Fast and economical ($1/$5 per 1M tokens)",
                    useSimplifiedPrompt: true)
            },
            {
                AiModelType.ClaudeSonnet, ClaudeFromConfig(configuration, "Sonnet",
                    DefaultSonnetModel,
                    "Balanced performance ($3/$15 per 1M tokens)",
                    useSimplifiedPrompt: false)
            },
            {
                AiModelType.ClaudeOpus, ClaudeFromConfig(configuration, "Opus",
                    DefaultOpusModel,
                    "Highest quality ($4/$20 per 1M tokens)",
                    useSimplifiedPrompt: false)
            },
            {
                AiModelType.GeminiFlash, new ModelConfig
                {
                    Name = configuration["VertexAI:FlashModel"] ?? GeminiApiClient.DefaultFlashModel,
                    MaxTokens = 8192,
                    Provider = "gemini",
                    Description = "Google's fast model (free tier available)",
                    UseSimplifiedPrompt = false
                }
            },
            {
                AiModelType.GeminiPro, new ModelConfig
                {
                    Name = configuration["VertexAI:ProModel"] ?? GeminiApiClient.DefaultProModel,
                    MaxTokens = 8192,
                    Provider = "gemini",
                    Description = "Google's premium model (higher quality)",
                    UseSimplifiedPrompt = false
                }
            }
        };
    }

    private static ModelConfig ClaudeFromConfig(
        IConfiguration configuration,
        string tier,
        string defaultName,
        string defaultDescription,
        bool useSimplifiedPrompt)
    {
        var section = configuration.GetSection($"Claude:Models:{tier}");
        var name = section["Name"];
        var description = section["Description"];
        var maxTokens = section.GetValue<int?>("MaxTokens");

        return new ModelConfig
        {
            Name = string.IsNullOrWhiteSpace(name) ? defaultName : name,
            MaxTokens = maxTokens is > 0 ? maxTokens.Value : DefaultClaudeMaxTokens,
            Provider = "claude",
            Description = string.IsNullOrWhiteSpace(description) ? defaultDescription : description,
            UseSimplifiedPrompt = useSimplifiedPrompt
        };
    }

    public ModelConfig GetModelConfig(AiModelType modelType)
    {
        return _modelConfigs.TryGetValue(modelType, out var config)
            ? config
            : _modelConfigs[AiModelType.ClaudeHaiku]; // Default to Haiku
    }

    public List<ModelConfigDto> GetAvailableModels()
    {
        return _modelConfigs.Select(kvp => new ModelConfigDto
        {
            Type = kvp.Key.ToString(),
            Name = kvp.Value.Name,
            Provider = kvp.Value.Provider,
            MaxTokens = kvp.Value.MaxTokens,
            Description = kvp.Value.Description,
            UseSimplifiedPrompt = kvp.Value.UseSimplifiedPrompt
        }).ToList();
    }
}

public class ModelConfigDto
{
    public string Type { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public int MaxTokens { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool UseSimplifiedPrompt { get; set; }
}
