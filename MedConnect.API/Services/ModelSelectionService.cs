using System.Reflection;

namespace MedConnect.API.Services;

/// <summary>
/// Intelligent model selection for OCR processing
/// Uses Flash for clear documents, Pro for complex/handwritten documents
/// </summary>
public class ModelSelectionService : IModelSelectionService
{
    private readonly ILogger<ModelSelectionService> _logger;
    private readonly IConfiguration _configuration;
    
    public ModelSelectionService(
        ILogger<ModelSelectionService> logger,
        IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }
    
    /// <summary>
    /// Selects optimal Gemini model based on image complexity analysis
    /// </summary>
    public async Task<string> SelectOptimalModelAsync(byte[] imageBytes, string documentType)
    {
        try
        {
            // Analyze image complexity
            var complexity = await AnalyzeImageComplexityAsync(imageBytes);
            
            // Flash model for clear, typed documents (complexity < 0.6)
            // Pro model for handwritten or low-quality scans (complexity >= 0.6)
            var selectedModel = complexity < 0.6 
                ? _configuration["VertexAI:FlashModel"] ?? GeminiApiClient.DefaultFlashModel
                : _configuration["VertexAI:ProModel"] ?? GeminiApiClient.DefaultProModel;
            
            _logger.LogInformation(
                "Selected {Model} for {DocumentType} (complexity: {Complexity:F2})", 
                selectedModel, 
                documentType, 
                complexity);
            
            return selectedModel;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Model selection failed, defaulting to Flash");
            return _configuration["VertexAI:FlashModel"] ?? GeminiApiClient.DefaultFlashModel;
        }
    }
    
    /// <summary>
    /// Analyzes image characteristics to determine complexity score
    /// Returns 0.0 (simple/clear) to 1.0 (complex/handwritten)
    /// </summary>
    private async Task<double> AnalyzeImageComplexityAsync(byte[] imageBytes)
    {
        return await Task.Run(() =>
        {
            try
            {
                // Basic heuristics for complexity detection
                double complexityScore = 0.0;
                
                // 1. File size heuristic (larger files often indicate more detail/noise)
                var sizeKB = imageBytes.Length / 1024.0;
                if (sizeKB > 500) complexityScore += 0.2;
                else if (sizeKB < 100) complexityScore += 0.1;
                
                // 2. Entropy analysis (higher entropy = more complex/noisy)
                var entropy = CalculateEntropy(imageBytes);
                if (entropy > 7.5) complexityScore += 0.3;
                else if (entropy < 6.0) complexityScore -= 0.1;
                
                // 3. Check for JPEG compression artifacts (lower quality = higher complexity)
                if (HasHighCompressionArtifacts(imageBytes))
                {
                    complexityScore += 0.2;
                }
                
                // Normalize to 0-1 range
                return Math.Max(0.0, Math.Min(1.0, complexityScore + 0.3)); // Base complexity 0.3
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Complexity analysis failed");
                return 0.5; // Default to medium complexity
            }
        });
    }
    
    /// <summary>
    /// Calculates Shannon entropy of image data
    /// </summary>
    private double CalculateEntropy(byte[] data)
    {
        var frequencies = new int[256];
        foreach (var b in data)
        {
            frequencies[b]++;
        }
        
        double entropy = 0.0;
        var dataLength = data.Length;
        
        foreach (var freq in frequencies)
        {
            if (freq == 0) continue;
            
            var probability = (double)freq / dataLength;
            entropy -= probability * Math.Log2(probability);
        }
        
        return entropy;
    }
    
    /// <summary>
    /// Detects high JPEG compression artifacts
    /// </summary>
    private bool HasHighCompressionArtifacts(byte[] imageBytes)
    {
        // Check for JPEG marker
        if (imageBytes.Length < 2) return false;
        
        var isJpeg = imageBytes[0] == 0xFF && imageBytes[1] == 0xD8;
        if (!isJpeg) return false;
        
        // Simple heuristic: highly compressed JPEGs have smaller file sizes
        var sizeKB = imageBytes.Length / 1024.0;
        return sizeKB < 50; // Less than 50KB likely heavily compressed
    }
    
    /// <summary>
    /// Calculates confidence score based on completeness of extracted data
    /// </summary>
    public double CalculateConfidenceScore(object extractedData)
    {
        if (extractedData == null) return 0.0;
        
        try
        {
            var properties = extractedData.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
            
            int totalFields = properties.Length;
            int populatedFields = 0;
            
            foreach (var prop in properties)
            {
                var value = prop.GetValue(extractedData);
                
                if (value != null)
                {
                    if (value is string strValue && !string.IsNullOrWhiteSpace(strValue))
                    {
                        populatedFields++;
                    }
                    else if (value is not string)
                    {
                        populatedFields++;
                    }
                }
            }
            
            return totalFields > 0 ? (double)populatedFields / totalFields : 0.0;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Confidence score calculation failed");
            return 0.5;
        }
    }
}
