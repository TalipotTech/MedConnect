using System.Text.Json.Serialization;
using System.Text.Json;

namespace MedConnect.API.DTOs;

/// <summary>
/// Enhanced Medicine Information Response with comprehensive pharmaceutical data
/// </summary>
public class EnhancedMedicineInfoResponse
{
    public string Name { get; set; } = "";
    
    /// <summary>
    /// Cache metadata - version number
    /// </summary>
    public int? CachedVersion { get; set; }
    
    /// <summary>
    /// Cache metadata - when this version was created
    /// </summary>
    public DateTime? CachedAt { get; set; }
    
    /// <summary>
    /// Data source (e.g., "Claude-Sonnet-4 (cached)" or "Claude-Sonnet-4 (fresh)")
    /// </summary>
    public string? DataSource { get; set; }
    
    [JsonPropertyName("genericName")]
    public string? GenericName { get; set; }
    
    [JsonPropertyName("otherNames")]
    public List<string>? OtherNames { get; set; }
    
    [JsonPropertyName("drugClass")]
    public string? DrugClass { get; set; }
    
    [JsonPropertyName("drugSubclass")]
    public string? DrugSubclass { get; set; }
    
    [JsonPropertyName("mechanismOfAction")]
    public string? MechanismOfAction { get; set; }
    
    [JsonPropertyName("pharmacokinetics")]
    public PharmacokineticInfoDto? Pharmacokinetics { get; set; }
    
    [JsonPropertyName("approvedUses")]
    public List<string>? ApprovedUses { get; set; }
    
    [JsonPropertyName("offLabelUses")]
    public List<string>? OffLabelUses { get; set; }
    
    [JsonPropertyName("dosageByAge")]
    public EnhancedDosageByAgeDto? DosageByAge { get; set; }
    
    [JsonPropertyName("renalDosing")]
    public RenalDosingInfoDto? RenalDosing { get; set; }
    
    [JsonPropertyName("hepaticDosing")]
    public HepaticDosingInfoDto? HepaticDosing { get; set; }
    
    [JsonPropertyName("formulations")]
    public List<FormulationInfoDto>? Formulations { get; set; }
    
    [JsonPropertyName("availableStrengths")]
    public List<string>? AvailableStrengths { get; set; }
    
    [JsonPropertyName("brands")]
    public List<BrandInfoDto>? Brands { get; set; }
    
    [JsonPropertyName("sideEffects")]
    public SideEffectsByFrequencyDto? SideEffects { get; set; }
    
    [JsonPropertyName("contraindications")]
    public List<string>? Contraindications { get; set; }
    
    [JsonPropertyName("blackBoxWarnings")]
    public List<string>? BlackBoxWarnings { get; set; }
    
    [JsonPropertyName("drugInteractions")]
    public List<DrugInteractionInfoDto>? DrugInteractions { get; set; }
    
    [JsonPropertyName("foodInteractions")]
    public List<string>? FoodInteractions { get; set; }
    
    [JsonPropertyName("pregnancySafety")]
    [JsonConverter(typeof(FlexiblePregnancyInfoConverter))]
    public PregnancyInfoDto? PregnancySafety { get; set; }
    
    [JsonPropertyName("lactationSafety")]
    [JsonConverter(typeof(FlexibleLactationInfoConverter))]
    public LactationInfoDto? LactationSafety { get; set; }
    
    [JsonPropertyName("pediatricSafety")]
    [JsonConverter(typeof(FlexiblePediatricInfoConverter))]
    public PediatricInfoDto? PediatricSafety { get; set; }
    
    [JsonPropertyName("geriatricSafety")]
    [JsonConverter(typeof(FlexibleGeriatricInfoConverter))]
    public GeriatricInfoDto? GeriatricSafety { get; set; }
    
    [JsonPropertyName("storage")]
    [JsonConverter(typeof(FlexibleStorageInfoConverter))]
    public StorageInfoDto? Storage { get; set; }
    
    [JsonPropertyName("overdose")]
    [JsonConverter(typeof(FlexibleOverdoseInfoConverter))]
    public OverdoseInfoDto? Overdose { get; set; }
}

public class EnhancedDosageByAgeDto
{
    [JsonPropertyName("neonate")]
    public DosageInfoDto? Neonate { get; set; }
    
    [JsonPropertyName("infant")]
    public DosageInfoDto? Infant { get; set; }
    
    [JsonPropertyName("child")]
    public DosageInfoDto? Child { get; set; }
    
    [JsonPropertyName("adolescent")]
    public DosageInfoDto? Adolescent { get; set; }
    
    [JsonPropertyName("adult")]
    public DosageInfoDto? Adult { get; set; }
    
    [JsonPropertyName("elderly")]
    public DosageInfoDto? Elderly { get; set; }
    
    [JsonPropertyName("pregnant")]
    public DosageInfoDto? Pregnant { get; set; }
    
    [JsonPropertyName("breastfeeding")]
    public DosageInfoDto? Breastfeeding { get; set; }
}

public class DosageInfoDto
{
    [JsonPropertyName("standardDose")]
    public string? StandardDose { get; set; }
    
    [JsonPropertyName("maximumDose")]
    public string? MaximumDose { get; set; }
    
    [JsonPropertyName("frequency")]
    public string? Frequency { get; set; }
    
    [JsonPropertyName("duration")]
    public string? Duration { get; set; }
    
    [JsonPropertyName("specialInstructions")]
    public string? SpecialInstructions { get; set; }
}

public class PharmacokineticInfoDto
{
    [JsonPropertyName("absorption")]
    public string? Absorption { get; set; }
    
    [JsonPropertyName("distribution")]
    public string? Distribution { get; set; }
    
    [JsonPropertyName("metabolism")]
    public string? Metabolism { get; set; }
    
    [JsonPropertyName("excretion")]
    public string? Excretion { get; set; }
    
    [JsonPropertyName("halfLife")]
    public string? HalfLife { get; set; }
    
    [JsonPropertyName("bioavailability")]
    public string? Bioavailability { get; set; }
}

public class FormulationInfoDto
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";
    
    [JsonPropertyName("strengths")]
    public List<string>? Strengths { get; set; }
    
    [JsonPropertyName("description")]
    public string? Description { get; set; }
    
    [JsonPropertyName("route")]
    public string? Route { get; set; }
}

public class BrandInfoDto
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";
    
    [JsonPropertyName("genericName")]
    public string? GenericName { get; set; }
    
    [JsonPropertyName("company")]
    public CompanyInfoDto? Company { get; set; }
    
    [JsonPropertyName("strengths")]
    public List<string>? Strengths { get; set; }
    
    [JsonPropertyName("packSizes")]
    public List<PackInfoDto>? PackSizes { get; set; }
    
    [JsonPropertyName("priceRange")]
    public string? PriceRange { get; set; }
    
    [JsonPropertyName("mrpMin")]
    public decimal? MrpMin { get; set; }
    
    [JsonPropertyName("mrpMax")]
    public decimal? MrpMax { get; set; }
    
    [JsonPropertyName("pharmacyMargin")]
    public string? PharmacyMargin { get; set; }
    
    [JsonPropertyName("requiresPrescription")]
    public bool RequiresPrescription { get; set; }
    
    [JsonPropertyName("marketRank")]
    public int? MarketRank { get; set; }
    
    [JsonPropertyName("marketShare")]
    public string? MarketShare { get; set; }
    
    [JsonPropertyName("specialFeatures")]
    public List<string>? SpecialFeatures { get; set; }
    
    [JsonPropertyName("category")]
    public string? Category { get; set; }
    
    [JsonPropertyName("isJanAushadhi")]
    public bool IsJanAushadhi { get; set; }
    
    [JsonPropertyName("availability")]
    public string? Availability { get; set; }
}

public class CompanyInfoDto
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";
    
    [JsonPropertyName("shortName")]
    public string? ShortName { get; set; }
    
    [JsonPropertyName("headquarters")]
    public string? Headquarters { get; set; }
    
    [JsonPropertyName("type")]
    public string? Type { get; set; }
    
    [JsonPropertyName("website")]
    public string? Website { get; set; }
    
    [JsonPropertyName("contactInfo")]
    public string? ContactInfo { get; set; }
}

public class PackInfoDto
{
    [JsonPropertyName("description")]
    public string Description { get; set; } = "";
    
    [JsonPropertyName("mrp")]
    public decimal? Mrp { get; set; }
    
    [JsonPropertyName("pricePerUnit")]
    public decimal? PricePerUnit { get; set; }
}

public class SideEffectsByFrequencyDto
{
    [JsonPropertyName("veryCommon")]
    public List<string>? VeryCommon { get; set; }
    
    [JsonPropertyName("common")]
    public List<string>? Common { get; set; }
    
    [JsonPropertyName("uncommon")]
    public List<string>? Uncommon { get; set; }
    
    [JsonPropertyName("rare")]
    public List<string>? Rare { get; set; }
    
    [JsonPropertyName("lifeThreatening")]
    public List<string>? LifeThreatening { get; set; }
}

public class DrugInteractionInfoDto
{
    [JsonPropertyName("drug")]
    public string Drug { get; set; } = "";
    
    [JsonPropertyName("severity")]
    public string Severity { get; set; } = "";
    
    [JsonPropertyName("effect")]
    public string? Effect { get; set; }
    
    [JsonPropertyName("management")]
    public string? Management { get; set; }
}

public class PregnancyInfoDto
{
    [JsonPropertyName("category")]
    public string? Category { get; set; }
    
    [JsonPropertyName("firstTrimester")]
    public string? FirstTrimester { get; set; }
    
    [JsonPropertyName("secondTrimester")]
    public string? SecondTrimester { get; set; }
    
    [JsonPropertyName("thirdTrimester")]
    public string? ThirdTrimester { get; set; }
    
    [JsonPropertyName("recommendation")]
    public string? Recommendation { get; set; }
}

public class LactationInfoDto
{
    [JsonPropertyName("safety")]
    public string? Safety { get; set; }
    
    [JsonPropertyName("excretionInMilk")]
    public string? ExcretionInMilk { get; set; }
    
    [JsonPropertyName("recommendation")]
    public string? Recommendation { get; set; }
}

public class PediatricInfoDto
{
    [JsonPropertyName("minimumAge")]
    public string? MinimumAge { get; set; }
    
    [JsonPropertyName("safetyProfile")]
    public string? SafetyProfile { get; set; }
    
    [JsonPropertyName("specialConsiderations")]
    public string? SpecialConsiderations { get; set; }
}

public class GeriatricInfoDto
{
    [JsonPropertyName("safetyProfile")]
    public string? SafetyProfile { get; set; }
    
    [JsonPropertyName("doseAdjustment")]
    public string? DoseAdjustment { get; set; }
    
    [JsonPropertyName("precautions")]
    public string? Precautions { get; set; }
}

public class RenalDosingInfoDto
{
    [JsonPropertyName("mildImpairment")]
    public string? MildImpairment { get; set; }
    
    [JsonPropertyName("moderateImpairment")]
    public string? ModerateImpairment { get; set; }
    
    [JsonPropertyName("severeImpairment")]
    public string? SevereImpairment { get; set; }
    
    [JsonPropertyName("dialysis")]
    public string? Dialysis { get; set; }
}

public class HepaticDosingInfoDto
{
    [JsonPropertyName("mildImpairment")]
    public string? MildImpairment { get; set; }
    
    [JsonPropertyName("moderateImpairment")]
    public string? ModerateImpairment { get; set; }
    
    [JsonPropertyName("severeImpairment")]
    public string? SevereImpairment { get; set; }
}

public class StorageInfoDto
{
    [JsonPropertyName("temperature")]
    public string? Temperature { get; set; }
    
    [JsonPropertyName("lightSensitivity")]
    public string? LightSensitivity { get; set; }
    
    [JsonPropertyName("humidity")]
    public string? Humidity { get; set; }
    
    [JsonPropertyName("shelfLife")]
    public string? ShelfLife { get; set; }
    
    [JsonPropertyName("specialInstructions")]
    public string? SpecialInstructions { get; set; }
}

public class OverdoseInfoDto
{
    [JsonPropertyName("toxicDose")]
    public string? ToxicDose { get; set; }
    
    [JsonPropertyName("symptoms")]
    public List<string>? Symptoms { get; set; }
    
    [JsonPropertyName("antidote")]
    public string? Antidote { get; set; }
    
    [JsonPropertyName("management")]
    public string? Management { get; set; }
}

// Custom converters to handle flexible JSON formats from Claude
public class FlexiblePregnancyInfoConverter : JsonConverter<PregnancyInfoDto?>
{
    public override PregnancyInfoDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;
            
        if (reader.TokenType == JsonTokenType.String)
        {
            // If it's a string, use it as recommendation
            return new PregnancyInfoDto { Recommendation = reader.GetString() };
        }
        
        if (reader.TokenType == JsonTokenType.StartObject)
        {
            var pregnancyInfo = new PregnancyInfoDto();
            
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                    break;
                    
                if (reader.TokenType == JsonTokenType.PropertyName)
                {
                    var propertyName = reader.GetString()?.ToLowerInvariant();
                    reader.Read();
                    
                    switch (propertyName)
                    {
                        case "category":
                            pregnancyInfo.Category = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        case "firsttrimester":
                            pregnancyInfo.FirstTrimester = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        case "secondtrimester":
                            pregnancyInfo.SecondTrimester = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        case "thirdtrimester":
                            pregnancyInfo.ThirdTrimester = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        case "recommendation":
                            pregnancyInfo.Recommendation = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        default:
                            reader.Skip();
                            break;
                    }
                }
            }
            
            return pregnancyInfo;
        }
        
        return null;
    }

    public override void Write(Utf8JsonWriter writer, PregnancyInfoDto? value, JsonSerializerOptions options)
    {
        if (value == null)
        {
            writer.WriteNullValue();
            return;
        }
        
        writer.WriteStartObject();
        if (value.Category != null) writer.WriteString("category", value.Category);
        if (value.FirstTrimester != null) writer.WriteString("firstTrimester", value.FirstTrimester);
        if (value.SecondTrimester != null) writer.WriteString("secondTrimester", value.SecondTrimester);
        if (value.ThirdTrimester != null) writer.WriteString("thirdTrimester", value.ThirdTrimester);
        if (value.Recommendation != null) writer.WriteString("recommendation", value.Recommendation);
        writer.WriteEndObject();
    }
}

public class FlexibleLactationInfoConverter : JsonConverter<LactationInfoDto?>
{
    public override LactationInfoDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;
            
        if (reader.TokenType == JsonTokenType.String)
        {
            return new LactationInfoDto { Recommendation = reader.GetString() };
        }
        
        if (reader.TokenType == JsonTokenType.StartObject)
        {
            var lactationInfo = new LactationInfoDto();
            
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                    break;
                    
                if (reader.TokenType == JsonTokenType.PropertyName)
                {
                    var propertyName = reader.GetString()?.ToLowerInvariant();
                    reader.Read();
                    
                    switch (propertyName)
                    {
                        case "safety":
                            lactationInfo.Safety = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        case "excretioninmilk":
                            lactationInfo.ExcretionInMilk = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        case "recommendation":
                            lactationInfo.Recommendation = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        default:
                            reader.Skip();
                            break;
                    }
                }
            }
            
            return lactationInfo;
        }
        
        return null;
    }

    public override void Write(Utf8JsonWriter writer, LactationInfoDto? value, JsonSerializerOptions options)
    {
        if (value == null)
        {
            writer.WriteNullValue();
            return;
        }
        
        writer.WriteStartObject();
        if (value.Safety != null) writer.WriteString("safety", value.Safety);
        if (value.ExcretionInMilk != null) writer.WriteString("excretionInMilk", value.ExcretionInMilk);
        if (value.Recommendation != null) writer.WriteString("recommendation", value.Recommendation);
        writer.WriteEndObject();
    }
}

public class FlexiblePediatricInfoConverter : JsonConverter<PediatricInfoDto?>
{
    public override PediatricInfoDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;
            
        if (reader.TokenType == JsonTokenType.String)
        {
            return new PediatricInfoDto { SafetyProfile = reader.GetString() };
        }
        
        if (reader.TokenType == JsonTokenType.StartObject)
        {
            var pediatricInfo = new PediatricInfoDto();
            
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                    break;
                    
                if (reader.TokenType == JsonTokenType.PropertyName)
                {
                    var propertyName = reader.GetString()?.ToLowerInvariant();
                    reader.Read();
                    
                    switch (propertyName)
                    {
                        case "minimumage":
                            pediatricInfo.MinimumAge = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        case "safetyprofile":
                            pediatricInfo.SafetyProfile = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        case "specialconsiderations":
                            pediatricInfo.SpecialConsiderations = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        default:
                            reader.Skip();
                            break;
                    }
                }
            }
            
            return pediatricInfo;
        }
        
        return null;
    }

    public override void Write(Utf8JsonWriter writer, PediatricInfoDto? value, JsonSerializerOptions options)
    {
        if (value == null)
        {
            writer.WriteNullValue();
            return;
        }
        
        writer.WriteStartObject();
        if (value.MinimumAge != null) writer.WriteString("minimumAge", value.MinimumAge);
        if (value.SafetyProfile != null) writer.WriteString("safetyProfile", value.SafetyProfile);
        if (value.SpecialConsiderations != null) writer.WriteString("specialConsiderations", value.SpecialConsiderations);
        writer.WriteEndObject();
    }
}

public class FlexibleGeriatricInfoConverter : JsonConverter<GeriatricInfoDto?>
{
    public override GeriatricInfoDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;
            
        if (reader.TokenType == JsonTokenType.String)
        {
            return new GeriatricInfoDto { SafetyProfile = reader.GetString() };
        }
        
        if (reader.TokenType == JsonTokenType.StartObject)
        {
            var geriatricInfo = new GeriatricInfoDto();
            
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                    break;
                    
                if (reader.TokenType == JsonTokenType.PropertyName)
                {
                    var propertyName = reader.GetString()?.ToLowerInvariant();
                    reader.Read();
                    
                    switch (propertyName)
                    {
                        case "safetyprofile":
                            geriatricInfo.SafetyProfile = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        case "doseadjustment":
                            geriatricInfo.DoseAdjustment = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        case "precautions":
                            geriatricInfo.Precautions = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        default:
                            reader.Skip();
                            break;
                    }
                }
            }
            
            return geriatricInfo;
        }
        
        return null;
    }

    public override void Write(Utf8JsonWriter writer, GeriatricInfoDto? value, JsonSerializerOptions options)
    {
        if (value == null)
        {
            writer.WriteNullValue();
            return;
        }
        
        writer.WriteStartObject();
        if (value.SafetyProfile != null) writer.WriteString("safetyProfile", value.SafetyProfile);
        if (value.DoseAdjustment != null) writer.WriteString("doseAdjustment", value.DoseAdjustment);
        if (value.Precautions != null) writer.WriteString("precautions", value.Precautions);
        writer.WriteEndObject();
    }
}

public class FlexibleStorageInfoConverter : JsonConverter<StorageInfoDto?>
{
    public override StorageInfoDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;
            
        if (reader.TokenType == JsonTokenType.String)
        {
            return new StorageInfoDto { SpecialInstructions = reader.GetString() };
        }
        
        if (reader.TokenType == JsonTokenType.StartObject)
        {
            var storageInfo = new StorageInfoDto();
            
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                    break;
                    
                if (reader.TokenType == JsonTokenType.PropertyName)
                {
                    var propertyName = reader.GetString()?.ToLowerInvariant();
                    reader.Read();
                    
                    switch (propertyName)
                    {
                        case "temperature":
                            storageInfo.Temperature = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        case "lightsensitivity":
                            storageInfo.LightSensitivity = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        case "humidity":
                            storageInfo.Humidity = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        case "shelflife":
                            storageInfo.ShelfLife = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        case "specialinstructions":
                            storageInfo.SpecialInstructions = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        default:
                            reader.Skip();
                            break;
                    }
                }
            }
            
            return storageInfo;
        }
        
        return null;
    }

    public override void Write(Utf8JsonWriter writer, StorageInfoDto? value, JsonSerializerOptions options)
    {
        if (value == null)
        {
            writer.WriteNullValue();
            return;
        }
        
        writer.WriteStartObject();
        if (value.Temperature != null) writer.WriteString("temperature", value.Temperature);
        if (value.LightSensitivity != null) writer.WriteString("lightSensitivity", value.LightSensitivity);
        if (value.Humidity != null) writer.WriteString("humidity", value.Humidity);
        if (value.ShelfLife != null) writer.WriteString("shelfLife", value.ShelfLife);
        if (value.SpecialInstructions != null) writer.WriteString("specialInstructions", value.SpecialInstructions);
        writer.WriteEndObject();
    }
}

public class FlexibleOverdoseInfoConverter : JsonConverter<OverdoseInfoDto?>
{
    public override OverdoseInfoDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;
            
        if (reader.TokenType == JsonTokenType.String)
        {
            return new OverdoseInfoDto { Management = reader.GetString() };
        }
        
        if (reader.TokenType == JsonTokenType.StartObject)
        {
            var overdoseInfo = new OverdoseInfoDto();
            
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                    break;
                    
                if (reader.TokenType == JsonTokenType.PropertyName)
                {
                    var propertyName = reader.GetString()?.ToLowerInvariant();
                    reader.Read();
                    
                    switch (propertyName)
                    {
                        case "toxicdose":
                            overdoseInfo.ToxicDose = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        case "symptoms":
                            if (reader.TokenType == JsonTokenType.StartArray)
                            {
                                var symptoms = new List<string>();
                                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                                {
                                    if (reader.TokenType == JsonTokenType.String)
                                        symptoms.Add(reader.GetString()!);
                                }
                                overdoseInfo.Symptoms = symptoms;
                            }
                            break;
                        case "antidote":
                            overdoseInfo.Antidote = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        case "management":
                            overdoseInfo.Management = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                            break;
                        default:
                            reader.Skip();
                            break;
                    }
                }
            }
            
            return overdoseInfo;
        }
        
        return null;
    }

    public override void Write(Utf8JsonWriter writer, OverdoseInfoDto? value, JsonSerializerOptions options)
    {
        if (value == null)
        {
            writer.WriteNullValue();
            return;
        }
        
        writer.WriteStartObject();
        if (value.ToxicDose != null) writer.WriteString("toxicDose", value.ToxicDose);
        if (value.Symptoms != null && value.Symptoms.Count > 0)
        {
            writer.WriteStartArray("symptoms");
            foreach (var symptom in value.Symptoms)
                writer.WriteStringValue(symptom);
            writer.WriteEndArray();
        }
        if (value.Antidote != null) writer.WriteString("antidote", value.Antidote);
        if (value.Management != null) writer.WriteString("management", value.Management);
        writer.WriteEndObject();
    }
}
