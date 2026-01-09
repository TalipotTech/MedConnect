using MedConnect.API.Models;

namespace MedConnect.API.Services;

public interface IAiModelConfigService
{
    ModelConfig GetModelConfig(AiModelType modelType);
    List<ModelConfigDto> GetAvailableModels();
}

public class AiModelConfigService : IAiModelConfigService
{
    private readonly Dictionary<AiModelType, ModelConfig> _modelConfigs;

    public AiModelConfigService()
    {
        _modelConfigs = new Dictionary<AiModelType, ModelConfig>
        {
            {
                AiModelType.ClaudeHaiku, new ModelConfig
                {
                    Name = "claude-3-haiku-20240307",
                    MaxTokens = 4096,
                    Provider = "claude",
                    Description = "Fast and economical ($0.25/$1.25 per 1M tokens)",
                    UseSimplifiedPrompt = true
                }
            },
            {
                AiModelType.ClaudeSonnet, new ModelConfig
                {
                    Name = "claude-3-sonnet-20240229",
                    MaxTokens = 4096,
                    Provider = "claude",
                    Description = "Balanced performance ($3/$15 per 1M tokens)",
                    UseSimplifiedPrompt = false
                }
            },
            {
                AiModelType.ClaudeOpus, new ModelConfig
                {
                    Name = "claude-3-opus-20240229",
                    MaxTokens = 4096,
                    Provider = "claude",
                    Description = "Highest quality ($15/$75 per 1M tokens)",
                    UseSimplifiedPrompt = false
                }
            },
            {
                AiModelType.GeminiFlash, new ModelConfig
                {
                    Name = "gemini-2.5-flash",
                    MaxTokens = 8192,
                    Provider = "gemini",
                    Description = "Google's fast model (free tier available)",
                    UseSimplifiedPrompt = false
                }
            },
            {
                AiModelType.GeminiPro, new ModelConfig
                {
                    Name = "gemini-2.5-pro",
                    MaxTokens = 8192,
                    Provider = "gemini",
                    Description = "Google's premium model (higher quality)",
                    UseSimplifiedPrompt = false
                }
            }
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
