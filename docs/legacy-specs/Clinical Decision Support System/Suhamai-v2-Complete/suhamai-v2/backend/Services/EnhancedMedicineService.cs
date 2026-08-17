using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Suhamai.Api.Services;

/// <summary>
/// Enhanced Medicine Information Service
/// Includes brand details, combinations, formulary, and sponsored content for revenue
/// </summary>
public class EnhancedMedicineService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<EnhancedMedicineService> _logger;
    private readonly ClaudeSettings _settings;
    private readonly ISponsoredContentService _sponsoredService;

    private const string CLAUDE_API_URL = "https://api.anthropic.com/v1/messages";
    private const string CLAUDE_MODEL = "claude-sonnet-4-20250514";
    private const string API_VERSION = "2023-06-01";

    public EnhancedMedicineService(
        HttpClient httpClient,
        IOptions<ClaudeSettings> settings,
        ISponsoredContentService sponsoredService,
        ILogger<EnhancedMedicineService> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _sponsoredService = sponsoredService;
        _logger = logger;

        _httpClient.DefaultRequestHeaders.Add("x-api-key", _settings.ApiKey);
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", API_VERSION);
    }

    /// <summary>
    /// Get comprehensive medicine information with brands, combinations, and sponsored content
    /// </summary>
    public async Task<EnhancedMedicineInfo> GetCompleteMedicineInfoAsync(
        string medicineName,
        string? userRole = null,  // "doctor", "pharmacy", "patient"
        string? location = null)  // For regional brands
    {
        var prompt = BuildEnhancedMedicinePrompt(medicineName, location);
        var response = await SendClaudeRequestAsync(prompt, ENHANCED_MEDICINE_SYSTEM_PROMPT);
        var medicineInfo = ParseEnhancedMedicineInfo(response, medicineName);

        // Add sponsored content based on user role (Revenue Generation)
        if (userRole == "doctor" || userRole == "pharmacy")
        {
            medicineInfo.SponsoredBrands = await _sponsoredService.GetSponsoredBrandsAsync(
                medicineName, userRole, location);
            
            medicineInfo.PromotionalOffers = await _sponsoredService.GetPromotionalOffersAsync(
                medicineName, userRole);
        }

        return medicineInfo;
    }

    /// <summary>
    /// Get all available brands for a medicine with company details
    /// </summary>
    public async Task<BrandListResponse> GetBrandsAndCompaniesAsync(
        string genericName,
        string? location = null)
    {
        var prompt = $"""
            List ALL available brands for: {genericName}
            {(location != null ? $"Focus on brands available in: {location}" : "Focus on brands available in India")}
            
            For each brand provide:
            1. Brand name
            2. Manufacturing company (full name)
            3. Company headquarters location
            4. Available strengths/formulations
            5. Pack sizes available
            6. Approximate MRP in INR
            7. Pharmacy margin percentage (if known, typically 20-28%)
            8. Whether it requires prescription
            9. Market ranking/popularity (if known)
            10. Any special features (extended release, fast dissolve, etc.)
            
            Organize by:
            - Premium brands (MNC companies like GSK, Pfizer, Abbott, Cipla, Sun Pharma)
            - Popular Indian brands (Mankind, Alkem, Torrent, Zydus, Lupin)
            - Economy/Generic brands (local manufacturers)
            - Jan Aushadhi brands
            
            Format as detailed JSON with structure:
            {{
                "genericName": "...",
                "premiumBrands": [...],
                "popularBrands": [...],
                "economyBrands": [...],
                "janAushadhiBrands": [...],
                "totalBrandsCount": N,
                "marketLeader": "..."
            }}
            """;

        var response = await SendClaudeRequestAsync(prompt, BRAND_LIST_SYSTEM_PROMPT);
        return ParseBrandListResponse(response, genericName);
    }

    /// <summary>
    /// Get medicine combinations containing the active ingredient
    /// </summary>
    public async Task<CombinationListResponse> GetCombinationsAsync(string medicineName)
    {
        var prompt = $"""
            List all common COMBINATION medicines containing: {medicineName}
            
            For each combination provide:
            1. Combination name (e.g., "Paracetamol + Ibuprofen")
            2. Active ingredients with exact strengths (e.g., "Paracetamol 325mg + Ibuprofen 400mg")
            3. Purpose of combining (synergistic effect explanation)
            4. Common brand names in India with company
            5. Manufacturing companies
            6. Common uses/indications
            7. When this combination is preferred over single drug
            8. Price range (MRP in INR per strip)
            9. Prescription required: Yes/No
            10. CDSCO/DCGI approval status
            
            Categories to include:
            - Fixed Dose Combinations (FDC) - approved
            - Popular OTC combinations
            - Prescription-only combinations
            - Hospital/Institutional combinations
            
            Also mention:
            - Which combinations are BANNED/RESTRICTED in India (list with reason)
            - Irrational combinations (FDC not recommended by WHO)
            - WHO essential medicine combinations
            
            Format as detailed JSON.
            """;

        var response = await SendClaudeRequestAsync(prompt, COMBINATION_SYSTEM_PROMPT);
        return ParseCombinationResponse(response, medicineName);
    }

    /// <summary>
    /// Get formulary information (hospital/insurance coverage)
    /// </summary>
    public async Task<FormularyInfo> GetFormularyInfoAsync(string medicineName)
    {
        var prompt = $"""
            Provide formulary and essential medicine list information for: {medicineName}
            
            Include:
            1. WHO Essential Medicines List status (category, section)
            2. National List of Essential Medicines (NLEM) India 2022 status
            3. Price control (DPCO 2013) status - ceiling price if applicable
            4. Common hospital formulary inclusion rate
            5. Insurance coverage:
               - Government schemes (CGHS, Ayushman Bharat PM-JAY)
               - ESI coverage
               - Private insurance typical coverage
            6. Generic substitution rules
            7. Schedule classification (H, H1, X, G, OTC)
            8. CDSCO approval status
            9. Typical tender/institutional pricing vs retail MRP
            10. Jan Aushadhi/PMBJP:
                - Availability (Yes/No)
                - Brand name
                - Price
                - Savings vs market price
            
            Format as JSON.
            """;

        var response = await SendClaudeRequestAsync(prompt, FORMULARY_SYSTEM_PROMPT);
        return ParseFormularyInfo(response, medicineName);
    }

    /// <summary>
    /// Get complete medicine data for display (combines all info)
    /// For Doctor/Pharmacy portal - includes ads
    /// </summary>
    public async Task<CompleteMedicineData> GetCompleteMedicineDataAsync(
        string medicineName,
        MedicineQueryOptions options)
    {
        // Parallel API calls for speed
        var basicInfoTask = GetCompleteMedicineInfoAsync(
            medicineName, options.UserRole, options.Location);
        
        var brandsTask = GetBrandsAndCompaniesAsync(
            medicineName, options.Location);
        
        var combinationsTask = GetCombinationsAsync(medicineName);
        var formularyTask = GetFormularyInfoAsync(medicineName);

        await Task.WhenAll(basicInfoTask, brandsTask, combinationsTask, formularyTask);

        var result = new CompleteMedicineData
        {
            BasicInfo = await basicInfoTask,
            Brands = await brandsTask,
            Combinations = await combinationsTask,
            Formulary = await formularyTask,
            
            // Add sponsored content for B2B users (REVENUE!)
            SponsoredContent = options.IncludeSponsoredContent 
                ? await _sponsoredService.GetAllSponsoredContentAsync(medicineName, options.UserRole)
                : null,
            
            GeneratedAt = DateTime.UtcNow,
            Disclaimer = MEDICAL_DISCLAIMER
        };

        // Track view for analytics (for billing advertisers)
        await _sponsoredService.TrackMedicineViewAsync(medicineName, options.UserRole, options.UserId);

        return result;
    }

    #region Private Methods

    private string BuildEnhancedMedicinePrompt(string medicineName, string? location)
    {
        return $"""
            Provide COMPREHENSIVE information about: {medicineName}
            {(location != null ? $"Focus on availability in: {location}" : "Focus on India market")}
            
            Include ALL of the following in JSON format:
            
            ## BASIC INFORMATION
            - name: Medicine name
            - genericName: INN name
            - otherNames: [USAN, BAN if different]
            - drugClass: Main drug class
            - drugSubclass: Specific subclass
            - mechanismOfAction: How it works (detailed)
            - pharmacokinetics: {{absorption, distribution, metabolism, excretion, halfLife, bioavailability}}
            
            ## INDICATIONS
            - approvedUses: [FDA/CDSCO approved uses]
            - offLabelUses: [Common off-label uses]
            
            ## DOSAGE BY AGE (dosageByAge)
            - neonate: {{standardDose, maximumDose, frequency, specialInstructions}}
            - infant: {{...}}
            - child: {{...}}
            - adolescent: {{...}}
            - adult: {{...}}
            - elderly: {{...}}
            - pregnant: {{...}} (include trimester-specific info)
            - breastfeeding: {{...}}
            
            ## RENAL DOSING (renalDosing)
            - mildImpairment: CrCl 50-80
            - moderateImpairment: CrCl 30-50
            - severeImpairment: CrCl <30
            - dialysis: requirements
            
            ## HEPATIC DOSING (hepaticDosing)
            - mildImpairment, moderateImpairment, severeImpairment
            
            ## FORMULATIONS (formulations)
            Array of: {{type, strengths: [], description, route}}
            - Tablets (IR, SR, CR, ER)
            - Capsules
            - Syrups/Suspensions
            - Injections (IV, IM)
            - Suppositories
            - Topical
            - Special (ODT, effervescent)
            
            ## BRANDS IN INDIA (brands)
            For EACH brand:
            {{
                name: "Brand Name",
                company: {{name, shortName, headquarters, type}},
                strengths: [],
                packSizes: [{{description, mrp, pricePerUnit}}],
                priceRange: "₹X - ₹Y",
                pharmacyMargin: "20-28%",
                requiresPrescription: true/false,
                marketRank: N,
                category: "Premium/Popular/Economy",
                specialFeatures: []
            }}
            
            Include at least:
            - 3-5 Premium brands (MNC)
            - 5-10 Popular Indian brands
            - 3-5 Economy brands
            
            ## SIDE EFFECTS (sideEffects)
            - veryCommon: [>10% occurrence]
            - common: [1-10%]
            - uncommon: [0.1-1%]
            - rare: [<0.1%]
            - lifeThreatening: [serious/black box]
            
            ## SAFETY
            - contraindications: [absolute and relative]
            - blackBoxWarnings: []
            - drugInteractions: [{{drug, severity, effect, management}}]
            - foodInteractions: []
            
            ## SPECIAL POPULATIONS
            - pregnancySafety: {{category, firstTrimester, secondTrimester, thirdTrimester, recommendation}}
            - lactationSafety: {{safety, excretionInMilk, recommendation}}
            - pediatricSafety: {{minimumAge, safetyProfile, specialConsiderations}}
            - geriatricSafety: {{safetyProfile, doseAdjustment, precautions}}
            
            ## STORAGE
            - storage: {{temperature, lightSensitivity, humidity, shelfLife, specialInstructions}}
            
            ## OVERDOSE
            - overdose: {{toxicDose, symptoms: [], antidote, management}}
            
            Respond with valid JSON only.
            """;
    }

    private async Task<string> SendClaudeRequestAsync(string userMessage, string systemPrompt)
    {
        var request = new
        {
            model = CLAUDE_MODEL,
            max_tokens = 8192,
            system = systemPrompt,
            messages = new[]
            {
                new { role = "user", content = userMessage }
            }
        };

        var json = JsonSerializer.Serialize(request);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(CLAUDE_API_URL, content);
        var responseBody = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Claude API error: {StatusCode} - {Body}", response.StatusCode, responseBody);
            throw new Exception($"API Error: {response.StatusCode}");
        }

        var claudeResponse = JsonSerializer.Deserialize<ClaudeApiResponse>(responseBody,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        return claudeResponse?.Content?.FirstOrDefault(c => c.Type == "text")?.Text ?? "";
    }

    private EnhancedMedicineInfo ParseEnhancedMedicineInfo(string response, string medicineName)
    {
        try
        {
            var json = ExtractJson(response);
            return JsonSerializer.Deserialize<EnhancedMedicineInfo>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new EnhancedMedicineInfo { Name = medicineName };
        }
        catch
        {
            return new EnhancedMedicineInfo { Name = medicineName, RawResponse = response };
        }
    }

    private BrandListResponse ParseBrandListResponse(string response, string genericName)
    {
        try
        {
            var json = ExtractJson(response);
            return JsonSerializer.Deserialize<BrandListResponse>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new BrandListResponse { GenericName = genericName };
        }
        catch
        {
            return new BrandListResponse { GenericName = genericName, RawResponse = response };
        }
    }

    private CombinationListResponse ParseCombinationResponse(string response, string medicineName)
    {
        try
        {
            var json = ExtractJson(response);
            return JsonSerializer.Deserialize<CombinationListResponse>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new CombinationListResponse { BaseMedicine = medicineName };
        }
        catch
        {
            return new CombinationListResponse { BaseMedicine = medicineName, RawResponse = response };
        }
    }

    private FormularyInfo ParseFormularyInfo(string response, string medicineName)
    {
        try
        {
            var json = ExtractJson(response);
            return JsonSerializer.Deserialize<FormularyInfo>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new FormularyInfo { MedicineName = medicineName };
        }
        catch
        {
            return new FormularyInfo { MedicineName = medicineName, RawResponse = response };
        }
    }

    private string ExtractJson(string response)
    {
        // Remove markdown code blocks if present
        response = response.Replace("```json", "").Replace("```", "").Trim();
        
        var jsonStart = response.IndexOf('{');
        var jsonEnd = response.LastIndexOf('}');
        if (jsonStart >= 0 && jsonEnd > jsonStart)
            return response.Substring(jsonStart, jsonEnd - jsonStart + 1);
        return response;
    }

    #endregion

    #region System Prompts

    private const string ENHANCED_MEDICINE_SYSTEM_PROMPT = """
        You are a comprehensive pharmaceutical database expert for Suham.AI, a healthcare platform in India.
        Provide detailed, accurate medicine information suitable for healthcare professionals.
        
        REQUIREMENTS:
        1. Be extremely thorough and detailed
        2. Include India-specific brand names with COMPANY NAMES
        3. Provide accurate dosing for all age groups
        4. List all available formulations and strengths
        5. Include MRP pricing in INR (approximate current prices)
        6. Include pharmacy margin information (typically 20-28% for scheduled drugs)
        7. Mention company names (manufacturer) for all brands
        8. Be medically accurate and evidence-based
        9. Include market ranking where known
        
        IMPORTANT: Always include company names - this is critical for business.
        
        OUTPUT: Valid JSON only, no markdown formatting.
        """;

    private const string BRAND_LIST_SYSTEM_PROMPT = """
        You are a pharmaceutical market expert specializing in the Indian medicine market.
        Provide comprehensive brand information including company details and pricing.
        
        MUST INCLUDE for each brand:
        - Brand name
        - Company name (full name like "Cipla Ltd", "Sun Pharmaceutical Industries Ltd")
        - Company type: MNC/Indian/Generic
        - MRP with pack size (e.g., "₹45.50 per strip of 10")
        - Pharmacy margin percentage
        - Market popularity ranking
        
        Categories:
        - Premium: GSK, Pfizer, Abbott, Novartis, Sanofi, etc.
        - Popular Indian: Cipla, Sun Pharma, Dr Reddy's, Lupin, Zydus, Torrent, Alkem, Mankind, etc.
        - Economy: Local generic manufacturers
        - Jan Aushadhi: PMBJP products
        
        OUTPUT: Valid JSON only.
        """;

    private const string COMBINATION_SYSTEM_PROMPT = """
        You are a clinical pharmacology expert specializing in fixed-dose combinations (FDCs).
        List all relevant combinations with detailed information.
        
        MUST INCLUDE:
        - All active ingredients with exact strengths
        - Brand names with COMPANY NAMES
        - Rationale for combination
        - DCGI/CDSCO approval status
        - Price per strip
        
        Also mention:
        - BANNED combinations in India (with ban date/reason)
        - Irrational FDCs not recommended
        - WHO essential medicine combinations
        
        OUTPUT: Valid JSON only.
        """;

    private const string FORMULARY_SYSTEM_PROMPT = """
        You are a healthcare policy and formulary expert specializing in Indian pharmaceutical regulations.
        
        Provide detailed information about:
        - NLEM 2022 inclusion status
        - DPCO 2013 price control (with ceiling price if applicable)
        - Schedule classification (H, H1, X, G)
        - Government scheme coverage (CGHS, Ayushman Bharat, ESI)
        - Jan Aushadhi availability with price comparison
        - Typical institutional vs retail pricing
        
        OUTPUT: Valid JSON only.
        """;

    private const string MEDICAL_DISCLAIMER = 
        "This information is for healthcare professional reference only. " +
        "Verify all information before prescribing or dispensing. " +
        "Prices are approximate and may vary by location and time.";

    #endregion
}

// ============================================
// DATA MODELS
// ============================================

#region Enhanced Medicine Info Models

public class EnhancedMedicineInfo
{
    public string Name { get; set; } = "";
    public string? GenericName { get; set; }
    public List<string>? OtherNames { get; set; }
    public string? DrugClass { get; set; }
    public string? DrugSubclass { get; set; }
    public string? MechanismOfAction { get; set; }
    public PharmacokineticInfo? Pharmacokinetics { get; set; }
    
    public List<string>? ApprovedUses { get; set; }
    public List<string>? OffLabelUses { get; set; }
    
    public DosageByAgeGroup? DosageByAge { get; set; }
    public RenalDosingInfo? RenalDosing { get; set; }
    public HepaticDosingInfo? HepaticDosing { get; set; }
    
    public List<FormulationInfo>? Formulations { get; set; }
    public List<string>? AvailableStrengths { get; set; }
    
    // Brands - Key for revenue
    public List<BrandInfo>? Brands { get; set; }
    
    // SPONSORED CONTENT - Revenue Generation
    public List<SponsoredBrand>? SponsoredBrands { get; set; }
    public List<PromotionalOffer>? PromotionalOffers { get; set; }
    
    public SideEffectsByFrequency? SideEffects { get; set; }
    public List<string>? Contraindications { get; set; }
    public List<string>? BlackBoxWarnings { get; set; }
    public List<DrugInteractionInfo>? DrugInteractions { get; set; }
    public List<string>? FoodInteractions { get; set; }
    
    public PregnancyInfo? PregnancySafety { get; set; }
    public LactationInfo? LactationSafety { get; set; }
    public PediatricInfo? PediatricSafety { get; set; }
    public GeriatricInfo? GeriatricSafety { get; set; }
    
    public StorageInfo? Storage { get; set; }
    public OverdoseInfo? Overdose { get; set; }
    
    public string? RawResponse { get; set; }
}

public class DosageByAgeGroup
{
    public DosageInfo? Neonate { get; set; }
    public DosageInfo? Infant { get; set; }
    public DosageInfo? Child { get; set; }
    public DosageInfo? Adolescent { get; set; }
    public DosageInfo? Adult { get; set; }
    public DosageInfo? Elderly { get; set; }
    public DosageInfo? Pregnant { get; set; }
    public DosageInfo? Breastfeeding { get; set; }
}

public class DosageInfo
{
    public string? StandardDose { get; set; }
    public string? MaximumDose { get; set; }
    public string? Frequency { get; set; }
    public string? Duration { get; set; }
    public string? SpecialInstructions { get; set; }
}

public class PharmacokineticInfo
{
    public string? Absorption { get; set; }
    public string? Distribution { get; set; }
    public string? Metabolism { get; set; }
    public string? Excretion { get; set; }
    public string? HalfLife { get; set; }
    public string? Bioavailability { get; set; }
}

public class FormulationInfo
{
    public string Type { get; set; } = "";
    public List<string>? Strengths { get; set; }
    public string? Description { get; set; }
    public string? Route { get; set; }
}

public class SideEffectsByFrequency
{
    public List<string>? VeryCommon { get; set; }
    public List<string>? Common { get; set; }
    public List<string>? Uncommon { get; set; }
    public List<string>? Rare { get; set; }
    public List<string>? LifeThreatening { get; set; }
}

public class DrugInteractionInfo
{
    public string Drug { get; set; } = "";
    public string Severity { get; set; } = "";
    public string? Effect { get; set; }
    public string? Management { get; set; }
}

public class PregnancyInfo
{
    public string? Category { get; set; }
    public string? FirstTrimester { get; set; }
    public string? SecondTrimester { get; set; }
    public string? ThirdTrimester { get; set; }
    public string? Recommendation { get; set; }
}

public class LactationInfo
{
    public string? Safety { get; set; }
    public string? ExcretionInMilk { get; set; }
    public string? Recommendation { get; set; }
}

public class PediatricInfo
{
    public string? MinimumAge { get; set; }
    public string? SafetyProfile { get; set; }
    public string? SpecialConsiderations { get; set; }
}

public class GeriatricInfo
{
    public string? SafetyProfile { get; set; }
    public string? DoseAdjustment { get; set; }
    public string? Precautions { get; set; }
}

public class RenalDosingInfo
{
    public string? MildImpairment { get; set; }
    public string? ModerateImpairment { get; set; }
    public string? SevereImpairment { get; set; }
    public string? Dialysis { get; set; }
}

public class HepaticDosingInfo
{
    public string? MildImpairment { get; set; }
    public string? ModerateImpairment { get; set; }
    public string? SevereImpairment { get; set; }
}

public class StorageInfo
{
    public string? Temperature { get; set; }
    public string? LightSensitivity { get; set; }
    public string? Humidity { get; set; }
    public string? ShelfLife { get; set; }
    public string? SpecialInstructions { get; set; }
}

public class OverdoseInfo
{
    public string? ToxicDose { get; set; }
    public List<string>? Symptoms { get; set; }
    public string? Antidote { get; set; }
    public string? Management { get; set; }
}

#endregion

#region Brand Models

public class BrandInfo
{
    public string Name { get; set; } = "";
    public string? GenericName { get; set; }
    public CompanyInfo? Company { get; set; }
    public List<string>? Strengths { get; set; }
    public List<PackInfo>? PackSizes { get; set; }
    public string? PriceRange { get; set; }
    public decimal? MrpMin { get; set; }
    public decimal? MrpMax { get; set; }
    public string? PharmacyMargin { get; set; }
    public bool RequiresPrescription { get; set; }
    public int? MarketRank { get; set; }
    public string? MarketShare { get; set; }
    public List<string>? SpecialFeatures { get; set; }
    public string? Category { get; set; }
    public bool IsJanAushadhi { get; set; }
    public string? Availability { get; set; }
}

public class CompanyInfo
{
    public string Name { get; set; } = "";
    public string? ShortName { get; set; }
    public string? Headquarters { get; set; }
    public string? Type { get; set; }
    public string? Website { get; set; }
    public string? ContactInfo { get; set; }
}

public class PackInfo
{
    public string Description { get; set; } = "";
    public decimal? Mrp { get; set; }
    public decimal? PricePerUnit { get; set; }
}

public class BrandListResponse
{
    public string GenericName { get; set; } = "";
    public List<BrandInfo>? PremiumBrands { get; set; }
    public List<BrandInfo>? PopularBrands { get; set; }
    public List<BrandInfo>? EconomyBrands { get; set; }
    public List<BrandInfo>? JanAushadhiBrands { get; set; }
    public int TotalBrandsCount { get; set; }
    public string? MarketLeader { get; set; }
    public string? RawResponse { get; set; }
}

#endregion

#region Combination Models

public class CombinationListResponse
{
    public string BaseMedicine { get; set; } = "";
    public List<CombinationInfo>? FixedDoseCombinations { get; set; }
    public List<CombinationInfo>? OtcCombinations { get; set; }
    public List<CombinationInfo>? PrescriptionCombinations { get; set; }
    public List<BannedCombination>? BannedCombinations { get; set; }
    public List<string>? IrrationalCombinations { get; set; }
    public string? RawResponse { get; set; }
}

public class CombinationInfo
{
    public string Name { get; set; } = "";
    public List<ActiveIngredient>? Ingredients { get; set; }
    public string? Purpose { get; set; }
    public string? SynergyDescription { get; set; }
    public List<BrandInfo>? Brands { get; set; }
    public List<string>? Uses { get; set; }
    public string? WhenPreferred { get; set; }
    public string? PriceRange { get; set; }
    public bool RequiresPrescription { get; set; }
    public string? RegulatoryStatus { get; set; }
}

public class ActiveIngredient
{
    public string Name { get; set; } = "";
    public string? Strength { get; set; }
    public string? Role { get; set; }
}

public class BannedCombination
{
    public string Name { get; set; } = "";
    public string? Ingredients { get; set; }
    public string? BanDate { get; set; }
    public string? Reason { get; set; }
    public string? GazetteNotification { get; set; }
}

#endregion

#region Formulary Models

public class FormularyInfo
{
    public string MedicineName { get; set; } = "";
    public EssentialMedicineStatus? WhoEml { get; set; }
    public EssentialMedicineStatus? NlemIndia { get; set; }
    public PriceControlInfo? DpcoStatus { get; set; }
    public string? ScheduleClassification { get; set; }
    public string? CdscoStatus { get; set; }
    public bool GenericSubstitutionAllowed { get; set; }
    public InsuranceCoverage? TypicalInsuranceCoverage { get; set; }
    public JanAushadhiInfo? JanAushadhi { get; set; }
    public InstitutionalPricing? InstitutionalPricing { get; set; }
    public string? RawResponse { get; set; }
}

public class EssentialMedicineStatus
{
    public bool IsIncluded { get; set; }
    public string? Category { get; set; }
    public string? Section { get; set; }
    public string? Notes { get; set; }
}

public class PriceControlInfo
{
    public bool IsUnderPriceControl { get; set; }
    public decimal? CeilingPrice { get; set; }
    public string? Dpco2013Schedule { get; set; }
    public string? Notes { get; set; }
}

public class InsuranceCoverage
{
    public string? Government { get; set; }
    public string? Private { get; set; }
    public string? AyushmanBharat { get; set; }
    public string? Esi { get; set; }
    public string? Cghs { get; set; }
}

public class JanAushadhiInfo
{
    public bool IsAvailable { get; set; }
    public string? BrandName { get; set; }
    public decimal? Price { get; set; }
    public string? SavingsVsMarket { get; set; }
    public string? NearestStore { get; set; }
}

public class InstitutionalPricing
{
    public string? TypicalTenderPrice { get; set; }
    public string? SavingsVsRetail { get; set; }
    public string? Notes { get; set; }
}

#endregion

#region Complete Response Model

public class CompleteMedicineData
{
    public EnhancedMedicineInfo? BasicInfo { get; set; }
    public BrandListResponse? Brands { get; set; }
    public CombinationListResponse? Combinations { get; set; }
    public FormularyInfo? Formulary { get; set; }
    public SponsoredContentResponse? SponsoredContent { get; set; }
    public DateTime GeneratedAt { get; set; }
    public string? Disclaimer { get; set; }
}

public class MedicineQueryOptions
{
    public string? UserRole { get; set; }
    public string? Location { get; set; }
    public string? UserId { get; set; }
    public bool IncludeSponsoredContent { get; set; } = true;
}

#endregion

#region Sponsored Content Models (REVENUE GENERATION)

/// <summary>
/// Sponsored brand - Companies PAY for this placement
/// Revenue Model: CPM (cost per thousand impressions) or CPC (cost per click)
/// </summary>
public class SponsoredBrand
{
    public string BrandName { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public string? CompanyLogo { get; set; }
    public string? BannerImage { get; set; }
    public string? Tagline { get; set; }
    public string? Description { get; set; }
    public List<string>? KeyBenefits { get; set; }
    public List<PackInfo>? AvailablePacks { get; set; }
    public string? SpecialOffer { get; set; }
    public string? OrderLink { get; set; }
    public string? ContactForBulkOrder { get; set; }
    public string? SalesRepContact { get; set; }
    public SponsorshipTier Tier { get; set; }
    public int DisplayPriority { get; set; }
    public string? CampaignId { get; set; }
    public bool IsSponsored { get; set; } = true;
}

/// <summary>
/// Promotional offers from pharma companies
/// Revenue Model: Commission on orders placed through the platform
/// </summary>
public class PromotionalOffer
{
    public string OfferId { get; set; } = "";
    public string BrandName { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public string OfferType { get; set; } = "";
    public string? OfferTitle { get; set; }
    public string? OfferDescription { get; set; }
    public string? DiscountPercentage { get; set; }
    public string? BonusScheme { get; set; }
    public string? MinimumOrderValue { get; set; }
    public string? MinimumOrderQuantity { get; set; }
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidUntil { get; set; }
    public string? PromoCode { get; set; }
    public string? RedemptionLink { get; set; }
    public string? TermsAndConditions { get; set; }
    public string? TargetAudience { get; set; }
    public string? SalesRepContact { get; set; }
}

public class SponsoredContentResponse
{
    public List<SponsoredBrand>? FeaturedBrands { get; set; }
    public List<PromotionalOffer>? ActiveOffers { get; set; }
    public List<BannerAd>? BannerAds { get; set; }
    public CompanySpotlight? Spotlight { get; set; }
}

public class BannerAd
{
    public string Id { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public string ImageUrl { get; set; } = "";
    public string? ClickUrl { get; set; }
    public string Position { get; set; } = "";
    public string Size { get; set; } = "";
    public string? CampaignId { get; set; }
}

public class CompanySpotlight
{
    public string CompanyName { get; set; } = "";
    public string? LogoUrl { get; set; }
    public string? Description { get; set; }
    public List<string>? FeaturedProducts { get; set; }
    public string? ContactInfo { get; set; }
    public string? WebsiteUrl { get; set; }
    public string? SalesTeamContact { get; set; }
}

public enum SponsorshipTier
{
    Platinum = 1,
    Gold = 2,
    Silver = 3,
    Bronze = 4
}

#endregion

#region Sponsored Content Service Interface

/// <summary>
/// Interface for sponsored content service
/// Implement this to fetch ads from your database
/// </summary>
public interface ISponsoredContentService
{
    Task<List<SponsoredBrand>> GetSponsoredBrandsAsync(string medicineName, string? userRole, string? location);
    Task<List<PromotionalOffer>> GetPromotionalOffersAsync(string medicineName, string? userRole);
    Task<SponsoredContentResponse> GetAllSponsoredContentAsync(string medicineName, string? userRole);
    Task TrackMedicineViewAsync(string medicineName, string? userRole, string? userId);
    Task TrackAdClickAsync(string adId, string userId);
    Task TrackOfferRedemptionAsync(string offerId, string userId);
}

#endregion
