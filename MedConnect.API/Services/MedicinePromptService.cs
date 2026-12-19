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
    
    /// <summary>
    /// Shorter prompt for the economical models, with the same field names as the full prompt
    /// (EnhancedMedicineInfoResponse) so whatever is returned lands in the app's tabs.
    /// </summary>
    private string GetSimplifiedPrompt(string medicineName, int? patientAge)
    {
        var ageContext = patientAge.HasValue 
            ? $" The patient is {patientAge} years old - adjust dosing advice accordingly." 
            : "";
        
        return $@"Provide essential medicine information for {medicineName}.{ageContext}

Return JSON in this exact format (camelCase property names; omit a field you cannot fill):

{{
  ""genericName"": ""string"",
  ""drugClass"": ""string"",
  ""mechanismOfAction"": ""string (one or two sentences)"",
  ""approvedUses"": [""string""],
  ""dosageByAge"": {{
    ""child"": {{ ""standardDose"": ""string"", ""maximumDose"": ""string"", ""frequency"": ""string"", ""duration"": ""string"", ""specialInstructions"": ""string"" }},
    ""adult"": {{ ""standardDose"": ""string"", ""maximumDose"": ""string"", ""frequency"": ""string"", ""duration"": ""string"", ""specialInstructions"": ""string"" }},
    ""elderly"": {{ ""standardDose"": ""string"", ""maximumDose"": ""string"", ""frequency"": ""string"", ""duration"": ""string"", ""specialInstructions"": ""string"" }}
  }},
  ""brands"": [
    {{ ""name"": ""string"", ""company"": {{ ""name"": ""string"" }}, ""strengths"": [""string""], ""priceRange"": ""string (approx. MRP in INR)"", ""requiresPrescription"": boolean }}
  ],
  ""sideEffects"": {{
    ""common"": [""string (top 5)""],
    ""lifeThreatening"": [""string (top 3)""]
  }},
  ""contraindications"": [""string (top 5)""],
  ""blackBoxWarnings"": [""string (critical warnings, if any)""],
  ""drugInteractions"": [
    {{ ""drug"": ""string"", ""severity"": ""Major/Moderate"", ""effect"": ""string"" }}
  ],
  ""pregnancySafety"": {{ ""category"": ""string"", ""recommendation"": ""string"" }},
  ""lactationSafety"": {{ ""safety"": ""string"", ""recommendation"": ""string"" }},
  ""storage"": {{ ""temperature"": ""string"", ""specialInstructions"": ""string"" }}
}}

IMPORTANT: 
- Output ONLY valid JSON, no markdown, no code blocks
- Focus on the most clinically important information
- Keep descriptions concise but accurate
- Escape all special characters properly";
    }
    
    /// <summary>
    /// The enhanced-medicine prompt. Its JSON field names match EnhancedMedicineInfoResponse (and so the
    /// app's 8 tabs) exactly; restored from the original enhanced feature (commit 9b022ad) after the
    /// multi-model refactor had switched to names the response type does not read (brandNames, dosage, ...).
    /// </summary>
    private string GetFullPrompt(string medicineName, int? patientAge)
    {
        return $@"Provide comprehensive pharmaceutical information about the medicine: {medicineName}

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
    }
}
