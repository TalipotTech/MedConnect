using System.Text.RegularExpressions;

namespace MedConnect.API.Services;

/// <summary>
/// Post-processes and validates OCR-extracted data to clean up common artifacts
/// </summary>
public static class OcrDataValidator
{
    /// <summary>
    /// Cleans consultation data by removing common OCR artifacts
    /// </summary>
    public static ConsultationExtractedData CleanConsultationData(ConsultationExtractedData data)
    {
        if (data == null) return data;

        // Clean patient info
        if (data.PatientInfo != null)
        {
            data.PatientInfo.Age = CleanAge(data.PatientInfo.Age);
            data.PatientInfo.Gender = CleanGender(data.PatientInfo.Gender);
            data.PatientInfo.DateOfVisit = CleanDate(data.PatientInfo.DateOfVisit);
        }

        // Clean vitals
        if (data.Vitals != null)
        {
            data.Vitals.BloodPressure = CleanVital(data.Vitals.BloodPressure, "bp");
            data.Vitals.Temperature = CleanVital(data.Vitals.Temperature, "temp");
            data.Vitals.Pulse = CleanVital(data.Vitals.Pulse, "pulse");
            data.Vitals.Weight = CleanVital(data.Vitals.Weight, "weight");
            data.Vitals.SpO2 = CleanVital(data.Vitals.SpO2, "spo2");
        }

        return data;
    }

    /// <summary>
    /// Cleans lab result data
    /// </summary>
    public static LabResultExtractedData CleanLabResultData(LabResultExtractedData data)
    {
        if (data?.Parameters == null) return data;

        foreach (var param in data.Parameters)
        {
            // Clean value - remove any embedded units
            param.Value = CleanNumericValue(param.Value);
            
            // Standardize flag values
            if (!string.IsNullOrEmpty(param.Flag))
            {
                param.Flag = param.Flag.ToLower() switch
                {
                    "normal" or "n" or "nl" => "Normal",
                    "high" or "h" or "hi" or "elevated" => "High",
                    "low" or "l" or "lo" => "Low",
                    "critical" or "c" => "Critical",
                    _ => param.Flag
                };
            }
        }

        return data;
    }

    /// <summary>
    /// Cleans prescription data
    /// </summary>
    public static PrescriptionExtractedData CleanPrescriptionData(PrescriptionExtractedData data)
    {
        if (data?.Medicines == null) return data;

        foreach (var medicine in data.Medicines)
        {
            // Clean strength - ensure proper format
            medicine.Strength = CleanStrength(medicine.Strength);
            
            // Standardize frequency notation
            medicine.Frequency = CleanFrequency(medicine.Frequency);
            
            // Clean duration
            medicine.Duration = CleanDuration(medicine.Duration);
        }

        return data;
    }

    // Private helper methods

    private static string? CleanAge(string? age)
    {
        if (string.IsNullOrWhiteSpace(age)) return null;

        // Remove common suffixes: "28yn", "28 years", "28y", "28 yrs"
        var cleaned = Regex.Replace(age, @"(yn|years?|yrs?|y/o|\s+)", "", RegexOptions.IgnoreCase).Trim();
        
        // Validate it's a number
        if (int.TryParse(cleaned, out int ageValue) && ageValue >= 0 && ageValue <= 150)
        {
            return cleaned;
        }

        return age; // Return original if cleaning failed
    }

    private static string? CleanGender(string? gender)
    {
        if (string.IsNullOrWhiteSpace(gender)) return null;

        var normalized = gender.ToUpper().Trim();
        
        return normalized switch
        {
            "M" or "MALE" or "MAN" => "M",
            "F" or "FEMALE" or "WOMAN" => "F",
            "O" or "OTHER" => "O",
            _ => null
        };
    }

    private static string? CleanDate(string? date)
    {
        if (string.IsNullOrWhiteSpace(date)) return null;

        // Try to parse and reformat to ensure YYYY-MM-DD
        if (DateTime.TryParse(date, out DateTime parsedDate))
        {
            return parsedDate.ToString("yyyy-MM-dd");
        }

        return date;
    }

    private static string? CleanVital(string? vital, string type)
    {
        if (string.IsNullOrWhiteSpace(vital)) return null;

        // Remove common unit suffixes
        var cleaned = type switch
        {
            "bp" => Regex.Replace(vital, @"\s*(mmHg|mm|hg)\s*", "", RegexOptions.IgnoreCase),
            "temp" => Regex.Replace(vital, @"\s*(°F|°C|F|C|degrees?)\s*", "", RegexOptions.IgnoreCase),
            "pulse" => Regex.Replace(vital, @"\s*(bpm|beats?|/min|/mt|per\s*min)\s*", "", RegexOptions.IgnoreCase),
            "weight" => Regex.Replace(vital, @"\s*(kg|kgs|kilos?|lbs?|pounds?)\s*", "", RegexOptions.IgnoreCase),
            "spo2" => Regex.Replace(vital, @"\s*%\s*", "", RegexOptions.IgnoreCase),
            _ => vital
        };

        return cleaned.Trim();
    }

    private static string? CleanNumericValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        // Extract just the number part, removing any embedded units
        var match = Regex.Match(value, @"^[\d\.]+");
        return match.Success ? match.Value : value;
    }

    private static string? CleanStrength(string? strength)
    {
        if (string.IsNullOrWhiteSpace(strength)) return null;

        // Fix common OCR errors in strength
        var cleaned = strength.Trim();
        
        // "1.3m" might be "1.3ml" or unclear
        if (cleaned.EndsWith("m") && !cleaned.EndsWith("mg") && !cleaned.EndsWith("ml"))
        {
            // Could be ml, but uncertain - return as is
        }

        // "405% D" - keep as is if it looks intentional
        
        return cleaned;
    }

    private static string? CleanFrequency(string? frequency)
    {
        if (string.IsNullOrWhiteSpace(frequency)) return null;

        var cleaned = frequency.ToLower().Trim();

        // Fix common OCR errors
        var standardized = cleaned switch
        {
            "lubd" or "1bd" => "1-BD", // Common OCR error
            "bd" or "b.d." => "BD",
            "tid" or "t.i.d." => "TID",
            "qid" or "q.i.d." => "QID",
            "od" or "o.d." => "OD",
            "sos" or "s.o.s." => "SOS",
            "on" => "ON", // Once at night
            "om" => "OM", // Once in morning
            _ => frequency
        };

        return standardized;
    }

    private static string? CleanDuration(string? duration)
    {
        if (string.IsNullOrWhiteSpace(duration)) return null;

        // Standardize duration format
        var cleaned = duration.Trim();
        
        // Convert variations to standard format
        cleaned = Regex.Replace(cleaned, @"(\d+)\s*d(?:ays?)?", "$1 days", RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"(\d+)\s*w(?:eeks?)?", "$1 weeks", RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"(\d+)\s*m(?:onths?)?", "$1 months", RegexOptions.IgnoreCase);

        return cleaned;
    }
}
