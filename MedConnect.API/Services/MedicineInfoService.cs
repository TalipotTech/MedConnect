using MedConnect.API.DTOs;
using MedConnect.API.Models.MongoDB;

namespace MedConnect.API.Services;

public interface IMedicineInfoService
{
    Task<MedicineInfoResponse> GetMedicineInformationAsync(string medicineName, int? patientAge = null);
    Task<List<MedicineDocument>> EnrichMedicinesAsync(List<MedicineDocument> medicines, int? patientAge = null);
}

public class MedicineInfoService : IMedicineInfoService
{
    private readonly IClaudeAiService _claudeService;
    private readonly ILogger<MedicineInfoService> _logger;

    public MedicineInfoService(
        IClaudeAiService claudeService,
        ILogger<MedicineInfoService> logger)
    {
        _claudeService = claudeService;
        _logger = logger;
    }

    public async Task<MedicineInfoResponse> GetMedicineInformationAsync(string medicineName, int? patientAge = null)
    {
        try
        {
            _logger.LogInformation("Fetching medicine information for {MedicineName}", medicineName);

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
}}";

            var jsonResponse = await _claudeService.ChatWithContextAsync("", prompt, null);
            
            // Clean the response - remove markdown code fences if present
            var cleanedJson = CleanJsonResponse(jsonResponse);
            
            // Parse JSON response
            var medicineInfo = System.Text.Json.JsonSerializer.Deserialize<MedicineInfoResponse>(cleanedJson);
            
            if (medicineInfo == null)
            {
                _logger.LogWarning("Failed to parse medicine information for {MedicineName}", medicineName);
                return CreateDefaultMedicineInfo(medicineName);
            }

            medicineInfo.Name = medicineName;
            return medicineInfo;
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

        return cleaned.Trim();
    }
}
