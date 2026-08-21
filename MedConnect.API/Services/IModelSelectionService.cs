namespace MedConnect.API.Services;

/// <summary>
/// Service interface for intelligent model selection between Gemini Flash and Pro models
/// </summary>
public interface IModelSelectionService
{
    /// <summary>
    /// Analyzes image characteristics to determine optimal model
    /// </summary>
    /// <param name="imageBytes">Image data</param>
    /// <param name="documentType">Type of document (consultation, lab-result, prescription)</param>
    /// <returns>Recommended model name (configured VertexAI:FlashModel or VertexAI:ProModel)</returns>
    Task<string> SelectOptimalModelAsync(byte[] imageBytes, string documentType);
    
    /// <summary>
    /// Calculates confidence score for OCR result quality
    /// </summary>
    /// <param name="extractedData">Extracted data object</param>
    /// <returns>Confidence score 0-1</returns>
    double CalculateConfidenceScore(object extractedData);
}
