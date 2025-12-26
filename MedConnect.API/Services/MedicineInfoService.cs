using MedConnect.API.DTOs;
using MedConnect.API.Models.MongoDB;

namespace MedConnect.API.Services;

public interface IMedicineInfoService
{
    Task<MedicineInfoResponse> GetMedicineInformationAsync(string medicineName, int? patientAge = null);
    Task<EnhancedMedicineInfoResponse> GetEnhancedMedicineInformationAsync(string medicineName, int? patientAge = null);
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
}}

IMPORTANT: Output ONLY valid, complete JSON. No markdown, no code blocks, no extra text. Ensure all objects and arrays are properly closed.";

            var jsonResponse = await _claudeService.ChatWithContextAsync("", prompt, null);
            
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

        return cleaned;
    }

    public async Task<EnhancedMedicineInfoResponse> GetEnhancedMedicineInformationAsync(string medicineName, int? patientAge = null)
    {
        try
        {
            _logger.LogInformation("Fetching enhanced medicine information for {MedicineName}", medicineName);

            var prompt = $@"Provide comprehensive pharmaceutical information about the medicine: {medicineName}

You are a pharmaceutical database expert. Provide detailed, accurate medicine information suitable for healthcare professionals.

REQUIREMENTS:
1. Be extremely thorough and detailed
2. Include India-specific brand names with COMPANY NAMES
3. Provide accurate dosing for all age groups (neonate, infant, child, adolescent, adult, elderly, pregnant, breastfeeding)
4. List all available formulations and strengths
5. Include approximate MRP pricing in INR (current prices)
6. Include pharmacy margin information (typically 20-28% for scheduled drugs)
7. Mention company names (manufacturer) for all brands
8. Be medically accurate and evidence-based
9. Include market ranking where known

{(patientAge.HasValue ? $"The patient is {patientAge} years old. Highlight the relevant dosage information." : "")}

Format the response as JSON with these fields (use camelCase for all property names):
{{
  ""name"": ""string"",
  ""genericName"": ""string"",
  ""otherNames"": [""string""],
  ""drugClass"": ""string"",
  ""drugSubclass"": ""string"",
  ""mechanismOfAction"": ""string"",
  ""pharmacokinetics"": {{
    ""absorption"": ""string"",
    ""distribution"": ""string"",
    ""metabolism"": ""string"",
    ""excretion"": ""string"",
    ""halfLife"": ""string"",
    ""bioavailability"": ""string""
  }},
  ""approvedUses"": [""string""],
  ""offLabelUses"": [""string""],
  ""dosageByAge"": {{
    ""neonate"": {{
      ""standardDose"": ""string"",
      ""maximumDose"": ""string"",
      ""frequency"": ""string"",
      ""duration"": ""string"",
      ""specialInstructions"": ""string""
    }},
    ""infant"": {{ /* same structure */ }},
    ""child"": {{ /* same structure */ }},
    ""adolescent"": {{ /* same structure */ }},
    ""adult"": {{ /* same structure */ }},
    ""elderly"": {{ /* same structure */ }},
    ""pregnant"": {{ /* same structure */ }},
    ""breastfeeding"": {{ /* same structure */ }}
  }},
  ""renalDosing"": {{
    ""mildImpairment"": ""string"",
    ""moderateImpairment"": ""string"",
    ""severeImpairment"": ""string"",
    ""dialysis"": ""string""
  }},
  ""hepaticDosing"": {{
    ""mildImpairment"": ""string"",
    ""moderateImpairment"": ""string"",
    ""severeImpairment"": ""string""
  }},
  ""formulations"": [
    {{
      ""type"": ""string"" (e.g., ""Tablet"", ""Syrup"", ""Injection""),
      ""strengths"": [""string""],
      ""description"": ""string"",
      ""route"": ""string""
    }}
  ],
  ""availableStrengths"": [""string""],
  ""brands"": [
    {{
      ""name"": ""string"",
      ""genericName"": ""string"",
      ""company"": {{
        ""name"": ""string"" (e.g., ""Micro Labs Ltd"", ""Cipla Ltd""),
        ""shortName"": ""string"",
        ""headquarters"": ""string"",
        ""type"": ""string"" (MNC/Indian/Generic)
      }},
      ""strengths"": [""string""],
      ""packSizes"": [
        {{
          ""description"": ""string"" (e.g., ""Strip of 10 tablets""),
          ""mrp"": number,
          ""pricePerUnit"": number
        }}
      ],
      ""priceRange"": ""string"",
      ""mrpMin"": number,
      ""mrpMax"": number,
      ""pharmacyMargin"": ""string"" (e.g., ""20-25%""),
      ""requiresPrescription"": boolean,
      ""marketRank"": number,
      ""marketShare"": ""string"",
      ""specialFeatures"": [""string""],
      ""category"": ""string"" (Premium/Popular/Economy),
      ""isJanAushadhi"": boolean,
      ""availability"": ""string""
    }}
  ],
  ""sideEffects"": {{
    ""veryCommon"": [""string""],
    ""common"": [""string""],
    ""uncommon"": [""string""],
    ""rare"": [""string""],
    ""lifeThreatening"": [""string""]
  }},
  ""contraindications"": [""string""],
  ""blackBoxWarnings"": [""string""],
  ""drugInteractions"": [
    {{
      ""drug"": ""string"",
      ""severity"": ""string"" (Major/Moderate/Minor),
      ""effect"": ""string"",
      ""management"": ""string""
    }}
  ],
  ""foodInteractions"": [""string""],
  ""pregnancySafety"": {{
    ""category"": ""string"" (FDA category or equivalent),
    ""firstTrimester"": ""string"",
    ""secondTrimester"": ""string"",
    ""thirdTrimester"": ""string"",
    ""recommendation"": ""string""
  }},
  ""lactationSafety"": {{
    ""safety"": ""string"",
    ""excretionInMilk"": ""string"",
    ""recommendation"": ""string""
  }},
  ""pediatricSafety"": {{
    ""minimumAge"": ""string"",
    ""safetyProfile"": ""string"",
    ""specialConsiderations"": ""string""
  }},
  ""geriatricSafety"": {{
    ""safetyProfile"": ""string"",
    ""doseAdjustment"": ""string"",
    ""precautions"": ""string""
  }},
  ""storage"": {{
    ""temperature"": ""string"",
    ""lightSensitivity"": ""string"",
    ""humidity"": ""string"",
    ""shelfLife"": ""string"",
    ""specialInstructions"": ""string""
  }},
  ""overdose"": {{
    ""toxicDose"": ""string"",
    ""symptoms"": [""string""],
    ""antidote"": ""string"",
    ""management"": ""string""
  }}
}}

IMPORTANT: 
- Output ONLY valid JSON. No markdown formatting, no code blocks, no extra text.
- All string values MUST have properly escaped quotes, newlines, and special characters
- Use \n for newlines within strings, not actual line breaks
- Use \"" for quotes within strings
- Keep all text in a single line for each string value
- Ensure all JSON is properly formatted and parseable";

            var jsonResponse = await _claudeService.ChatWithContextAsync("", prompt, null);
            
            // Clean the response - remove markdown code fences if present
            var cleanedJson = CleanJsonResponse(jsonResponse);
            
            // Log the JSON for debugging if there's an issue
            _logger.LogDebug("Enhanced medicine JSON response length: {Length}", cleanedJson?.Length ?? 0);
            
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
}
