namespace MedConnect.API.Services;

public interface IMedicinePromptService
{
    string GetPrompt(string medicineName, bool simplified, int? patientAge = null);
}

public class MedicinePromptService : IMedicinePromptService
{
    public string GetPrompt(string medicineName, bool simplified, int? patientAge = null)
    {
        if (simplified)
        {
            return GetSimplifiedPrompt(medicineName, patientAge);
        }
        
        return GetFullPrompt(medicineName, patientAge);
    }
    
    private string GetSimplifiedPrompt(string medicineName, int? patientAge)
    {
        var ageContext = patientAge.HasValue 
            ? $" The patient is {patientAge} years old - adjust dosing advice accordingly." 
            : "";
        
        return $@"Provide essential medicine information for {medicineName}.{ageContext}

Return JSON in this exact format:

{{
  ""genericName"": ""string"",
  ""brandNames"": [""string""],
  ""description"": ""string (brief overview)"",
  ""therapeuticClass"": ""string"",
  ""pharmacologicalClass"": ""string"",
  ""indications"": [""string""],
  ""dosage"": {{
    ""standardDose"": ""string (typical adult dose)"",
    ""frequency"": ""string"",
    ""duration"": ""string""
  }},
  ""sideEffects"": {{
    ""common"": [""string (top 5)""],
    ""severe"": [""string (top 3)""]
  }},
  ""contraindications"": [""string (top 5)""],
  ""warnings"": [""string (top 3 critical warnings)""],
  ""drugInteractions"": [
    {{
      ""drug"": ""string"",
      ""severity"": ""Major/Moderate"",
      ""effect"": ""string""
    }}
  ],
  ""pregnancySafety"": ""string (category and brief recommendation)"",
  ""lactationSafety"": ""string (safe/use caution/avoid)"",
  ""storage"": ""string (temperature and key conditions)""
}}

IMPORTANT: 
- Output ONLY valid JSON, no markdown, no code blocks
- Focus on the most clinically important information
- Keep descriptions concise but accurate
- Escape all special characters properly";
    }
    
    private string GetFullPrompt(string medicineName, int? patientAge)
    {
        var ageContext = patientAge.HasValue 
            ? $" The patient is {patientAge} years old - provide age-specific dosing recommendations." 
            : "";

        return $@"Provide comprehensive pharmaceutical information for the medicine: {medicineName}{ageContext}

Return JSON in this exact format:

{{
  ""genericName"": ""string"",
  ""brandNames"": [""string""],
  ""description"": ""string"",
  ""therapeuticClass"": ""string"",
  ""pharmacologicalClass"": ""string"",
  ""mechanism"": ""string"",
  ""indications"": [""string""],
  ""offlabelUses"": [""string""],
  ""dosage"": [
    {{
      ""ageGroup"": ""string"" (Adult/Pediatric/Geriatric/Infant),
      ""indication"": ""string"",
      ""route"": ""string"",
      ""standardDose"": ""string"",
      ""frequency"": ""string"",
      ""duration"": ""string"",
      ""maxDailyDose"": ""string"",
      ""renalAdjustment"": ""string"",
      ""hepaticAdjustment"": ""string""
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
    }
}
