using System.Text.Json.Serialization;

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
    public PregnancyInfoDto? PregnancySafety { get; set; }
    
    [JsonPropertyName("lactationSafety")]
    public LactationInfoDto? LactationSafety { get; set; }
    
    [JsonPropertyName("pediatricSafety")]
    public PediatricInfoDto? PediatricSafety { get; set; }
    
    [JsonPropertyName("geriatricSafety")]
    public GeriatricInfoDto? GeriatricSafety { get; set; }
    
    [JsonPropertyName("storage")]
    public StorageInfoDto? Storage { get; set; }
    
    [JsonPropertyName("overdose")]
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
