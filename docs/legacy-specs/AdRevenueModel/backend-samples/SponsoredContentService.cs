using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Suhamai.Api.Data;

namespace Suhamai.Api.Services;

/// <summary>
/// Sponsored Content Service - REVENUE GENERATION ENGINE
/// Manages pharmaceutical company advertisements, promotional offers, and tracking
/// 
/// BUSINESS MODEL:
/// 1. CPM (Cost Per Mille) - Companies pay per 1000 impressions
/// 2. CPC (Cost Per Click) - Companies pay per click on their ad
/// 3. Commission - Platform takes % on orders placed through promotional offers
/// 4. Featured Listing - Companies pay monthly fee for premium placement
/// </summary>
public class SponsoredContentService : ISponsoredContentService
{
    private readonly SuhamaiDbContext _dbContext;
    private readonly ILogger<SponsoredContentService> _logger;

    public SponsoredContentService(
        SuhamaiDbContext dbContext,
        ILogger<SponsoredContentService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    /// <summary>
    /// Get sponsored brands for a medicine - sorted by tier and bid amount
    /// </summary>
    public async Task<List<SponsoredBrand>> GetSponsoredBrandsAsync(
        string medicineName,
        string? userRole,
        string? location)
    {
        // In production, fetch from database
        // For now, return sample data showing the structure
        
        var genericName = NormalizeGenericName(medicineName);
        
        // Query active campaigns for this generic medicine
        // var campaigns = await _dbContext.SponsoredCampaigns
        //     .Where(c => c.GenericName == genericName && c.IsActive && c.EndDate > DateTime.UtcNow)
        //     .Where(c => c.TargetRoles.Contains(userRole) || c.TargetRoles.Contains("all"))
        //     .OrderBy(c => c.Tier)
        //     .ThenByDescending(c => c.BidAmount)
        //     .Take(5)
        //     .ToListAsync();

        // Sample sponsored brands for Paracetamol
        if (genericName.Contains("paracetamol") || genericName.Contains("acetaminophen"))
        {
            return GetParacetamolSponsoredBrands(userRole);
        }

        return new List<SponsoredBrand>();
    }

    /// <summary>
    /// Get promotional offers - discounts, schemes from pharma companies
    /// </summary>
    public async Task<List<PromotionalOffer>> GetPromotionalOffersAsync(
        string medicineName,
        string? userRole)
    {
        var genericName = NormalizeGenericName(medicineName);

        // Sample offers for Paracetamol
        if (genericName.Contains("paracetamol") || genericName.Contains("acetaminophen"))
        {
            return GetParacetamolOffers(userRole);
        }

        return new List<PromotionalOffer>();
    }

    /// <summary>
    /// Get all sponsored content including banners and spotlight
    /// </summary>
    public async Task<SponsoredContentResponse> GetAllSponsoredContentAsync(
        string medicineName,
        string? userRole)
    {
        var brands = await GetSponsoredBrandsAsync(medicineName, userRole, null);
        var offers = await GetPromotionalOffersAsync(medicineName, userRole);

        return new SponsoredContentResponse
        {
            FeaturedBrands = brands,
            ActiveOffers = offers,
            BannerAds = GetBannerAds(medicineName, userRole),
            Spotlight = GetCompanySpotlight(medicineName)
        };
    }

    /// <summary>
    /// Track medicine view - for billing CPM advertisers
    /// </summary>
    public async Task TrackMedicineViewAsync(
        string medicineName,
        string? userRole,
        string? userId)
    {
        // Log impression for analytics and billing
        _logger.LogInformation(
            "Medicine view: {Medicine} by {Role} user {UserId}",
            medicineName, userRole, userId);

        // In production:
        // await _dbContext.AdImpressions.AddAsync(new AdImpression
        // {
        //     MedicineName = medicineName,
        //     UserRole = userRole,
        //     UserId = userId,
        //     Timestamp = DateTime.UtcNow,
        //     ImpressionType = "medicine_view"
        // });
        // await _dbContext.SaveChangesAsync();
    }

    /// <summary>
    /// Track ad click - for billing CPC advertisers
    /// </summary>
    public async Task TrackAdClickAsync(string adId, string userId)
    {
        _logger.LogInformation("Ad click: {AdId} by {UserId}", adId, userId);
        
        // In production: Record click, update campaign stats, bill advertiser
    }

    /// <summary>
    /// Track offer redemption - for commission calculation
    /// </summary>
    public async Task TrackOfferRedemptionAsync(string offerId, string userId)
    {
        _logger.LogInformation("Offer redeemed: {OfferId} by {UserId}", offerId, userId);
        
        // In production: Record redemption, calculate commission
    }

    #region Sample Data - Replace with Database in Production

    private List<SponsoredBrand> GetParacetamolSponsoredBrands(string? userRole)
    {
        var brands = new List<SponsoredBrand>
        {
            // PLATINUM TIER - Highest visibility
            new SponsoredBrand
            {
                BrandName = "Calpol",
                CompanyName = "GlaxoSmithKline Pharmaceuticals Ltd",
                CompanyLogo = "https://cdn.suhamai.com/logos/gsk.png",
                BannerImage = "https://cdn.suhamai.com/banners/calpol-banner.jpg",
                Tagline = "Trusted by Mothers, Recommended by Doctors",
                Description = "India's most trusted paracetamol brand for children. Safe, effective fever & pain relief.",
                KeyBenefits = new List<string>
                {
                    "Sugar-free formulation available",
                    "Pleasant strawberry flavor for kids",
                    "Precise dosing syringe included",
                    "Trusted for over 50 years"
                },
                AvailablePacks = new List<PackInfo>
                {
                    new() { Description = "60ml Suspension", Mrp = 72.50m, PricePerUnit = 1.21m },
                    new() { Description = "100ml Suspension", Mrp = 108.00m, PricePerUnit = 1.08m },
                    new() { Description = "Strip of 15 Tablets (500mg)", Mrp = 14.76m, PricePerUnit = 0.98m }
                },
                SpecialOffer = "Buy 2 Get 1 Free on 100ml pack",
                OrderLink = "https://order.suhamai.com/calpol",
                ContactForBulkOrder = "gsk.pharma@suhamai.com | 1800-XXX-XXXX",
                SalesRepContact = "Rajesh Kumar: +91 98765 43210",
                Tier = SponsorshipTier.Platinum,
                DisplayPriority = 1,
                CampaignId = "GSK-CALPOL-2025-Q1",
                IsSponsored = true
            },

            // GOLD TIER
            new SponsoredBrand
            {
                BrandName = "Dolo 650",
                CompanyName = "Micro Labs Ltd",
                CompanyLogo = "https://cdn.suhamai.com/logos/microlabs.png",
                BannerImage = "https://cdn.suhamai.com/banners/dolo650-banner.jpg",
                Tagline = "India's No.1 Selling Paracetamol",
                Description = "Dolo 650 - The most prescribed paracetamol in India. Fast, effective relief from fever and pain.",
                KeyBenefits = new List<string>
                {
                    "#1 prescribed paracetamol in India",
                    "Optimal 650mg strength",
                    "Fast absorption formula",
                    "Trusted by 5 lakh+ doctors"
                },
                AvailablePacks = new List<PackInfo>
                {
                    new() { Description = "Strip of 15 Tablets", Mrp = 30.68m, PricePerUnit = 2.05m },
                    new() { Description = "Strip of 10 Tablets", Mrp = 21.35m, PricePerUnit = 2.14m },
                    new() { Description = "Box of 10 Strips", Mrp = 203.50m, PricePerUnit = 20.35m }
                },
                SpecialOffer = "12% margin + 5% extra discount on 100 strips",
                OrderLink = "https://order.suhamai.com/dolo650",
                ContactForBulkOrder = "microlabs@suhamai.com | 1800-XXX-XXXX",
                SalesRepContact = "Amit Sharma: +91 98765 12345",
                Tier = SponsorshipTier.Gold,
                DisplayPriority = 2,
                CampaignId = "ML-DOLO-2025-Q1",
                IsSponsored = true
            },

            // SILVER TIER
            new SponsoredBrand
            {
                BrandName = "Crocin Advance",
                CompanyName = "GSK Consumer Healthcare",
                CompanyLogo = "https://cdn.suhamai.com/logos/gsk.png",
                Tagline = "Advanced Pain Relief",
                Description = "Fast-acting paracetamol with Optizorb technology for quicker absorption.",
                KeyBenefits = new List<string>
                {
                    "Optizorb fast-release technology",
                    "Works in 15 minutes",
                    "Gentle on stomach"
                },
                AvailablePacks = new List<PackInfo>
                {
                    new() { Description = "Strip of 15 Tablets (500mg)", Mrp = 25.50m, PricePerUnit = 1.70m },
                    new() { Description = "Strip of 20 Tablets", Mrp = 32.00m, PricePerUnit = 1.60m }
                },
                SpecialOffer = "Flat 10% off on orders above ₹5000",
                OrderLink = "https://order.suhamai.com/crocin",
                SalesRepContact = "Priya Patel: +91 98765 67890",
                Tier = SponsorshipTier.Silver,
                DisplayPriority = 3,
                CampaignId = "GSK-CROCIN-2025-Q1",
                IsSponsored = true
            }
        };

        // Add pharmacy-specific offers
        if (userRole == "pharmacy")
        {
            brands.Add(new SponsoredBrand
            {
                BrandName = "P-500 (Generic)",
                CompanyName = "Jan Aushadhi - PMBJP",
                Tagline = "Quality Medicine at Affordable Price",
                Description = "Government-backed generic paracetamol at 50-90% lower cost than branded alternatives.",
                KeyBenefits = new List<string>
                {
                    "WHO-GMP certified",
                    "Same quality as branded",
                    "50-90% cheaper",
                    "Government backed"
                },
                AvailablePacks = new List<PackInfo>
                {
                    new() { Description = "Strip of 10 Tablets (500mg)", Mrp = 2.58m, PricePerUnit = 0.26m },
                    new() { Description = "Strip of 10 Tablets (650mg)", Mrp = 5.50m, PricePerUnit = 0.55m }
                },
                SpecialOffer = "Become a Jan Aushadhi franchise partner",
                OrderLink = "https://janaushadhi.gov.in",
                Tier = SponsorshipTier.Bronze,
                DisplayPriority = 10,
                IsSponsored = false // Government initiative, not paid ad
            });
        }

        return brands;
    }

    private List<PromotionalOffer> GetParacetamolOffers(string? userRole)
    {
        var offers = new List<PromotionalOffer>();

        if (userRole == "pharmacy")
        {
            offers.AddRange(new List<PromotionalOffer>
            {
                new PromotionalOffer
                {
                    OfferId = "OFFER-DOLO-2025-001",
                    BrandName = "Dolo 650",
                    CompanyName = "Micro Labs Ltd",
                    OfferType = "Trade Scheme",
                    OfferTitle = "Mega Stock Offer - Dolo 650",
                    OfferDescription = "Stock up and save! Extra margins on bulk orders of Dolo 650.",
                    DiscountPercentage = "15% + 5% extra",
                    BonusScheme = "Buy 100 strips, Get 10 FREE",
                    MinimumOrderValue = "₹5,000",
                    MinimumOrderQuantity = "50 strips",
                    ValidFrom = DateTime.UtcNow,
                    ValidUntil = DateTime.UtcNow.AddDays(30),
                    PromoCode = "DOLO15EXTRA",
                    RedemptionLink = "https://order.suhamai.com/dolo650?promo=DOLO15EXTRA",
                    TermsAndConditions = "Valid for registered pharmacies only. One order per pharmacy per month.",
                    TargetAudience = "Pharmacy",
                    SalesRepContact = "Amit Sharma: +91 98765 12345"
                },
                new PromotionalOffer
                {
                    OfferId = "OFFER-CALPOL-2025-001",
                    BrandName = "Calpol",
                    CompanyName = "GlaxoSmithKline Pharmaceuticals Ltd",
                    OfferType = "Seasonal Offer",
                    OfferTitle = "Monsoon Fever Season Stock-Up",
                    OfferDescription = "Prepare for fever season with extra margins on Calpol range.",
                    DiscountPercentage = "12%",
                    BonusScheme = "Buy 5 boxes of any Calpol, Get 1 Free",
                    MinimumOrderValue = "₹3,000",
                    ValidFrom = DateTime.UtcNow,
                    ValidUntil = DateTime.UtcNow.AddDays(45),
                    PromoCode = "CALPOLMONSOON",
                    TargetAudience = "Pharmacy",
                    SalesRepContact = "Rajesh Kumar: +91 98765 43210"
                },
                new PromotionalOffer
                {
                    OfferId = "OFFER-GENERIC-2025-001",
                    BrandName = "Multiple Generic Brands",
                    CompanyName = "Suhamai Generic Partners",
                    OfferType = "Generic Switch Bonus",
                    OfferTitle = "Switch to Generics - Earn More",
                    OfferDescription = "Earn 35-40% margin on quality generic paracetamol brands.",
                    DiscountPercentage = "Upto 40% margin",
                    MinimumOrderValue = "₹1,000",
                    ValidUntil = DateTime.UtcNow.AddDays(90),
                    TargetAudience = "Pharmacy"
                }
            });
        }
        else if (userRole == "doctor")
        {
            offers.AddRange(new List<PromotionalOffer>
            {
                new PromotionalOffer
                {
                    OfferId = "OFFER-DOLO-DOC-2025-001",
                    BrandName = "Dolo 650",
                    CompanyName = "Micro Labs Ltd",
                    OfferType = "Doctor Sample",
                    OfferTitle = "Free Samples for Your Clinic",
                    OfferDescription = "Request free Dolo 650 samples for patient trials.",
                    ValidUntil = DateTime.UtcNow.AddDays(60),
                    RedemptionLink = "https://samples.suhamai.com/request/dolo650",
                    TargetAudience = "Doctor",
                    SalesRepContact = "Amit Sharma: +91 98765 12345"
                },
                new PromotionalOffer
                {
                    OfferId = "OFFER-CME-2025-001",
                    BrandName = "Calpol",
                    CompanyName = "GlaxoSmithKline Pharmaceuticals Ltd",
                    OfferType = "CME Program",
                    OfferTitle = "Fever Management CME - Earn 2 Credit Hours",
                    OfferDescription = "Join our online CME on pediatric fever management. Sponsored by GSK.",
                    ValidUntil = DateTime.UtcNow.AddDays(30),
                    RedemptionLink = "https://cme.suhamai.com/gsk-fever-management",
                    TargetAudience = "Doctor"
                }
            });
        }

        return offers;
    }

    private List<BannerAd> GetBannerAds(string medicineName, string? userRole)
    {
        return new List<BannerAd>
        {
            new BannerAd
            {
                Id = "BANNER-DOLO-TOP-001",
                CompanyName = "Micro Labs Ltd",
                ImageUrl = "https://cdn.suhamai.com/banners/dolo650-top-banner.jpg",
                ClickUrl = "https://order.suhamai.com/dolo650",
                Position = "top",
                Size = "full",
                CampaignId = "ML-DOLO-2025-Q1"
            },
            new BannerAd
            {
                Id = "BANNER-CALPOL-MID-001",
                CompanyName = "GlaxoSmithKline",
                ImageUrl = "https://cdn.suhamai.com/banners/calpol-mid-banner.jpg",
                ClickUrl = "https://order.suhamai.com/calpol",
                Position = "middle",
                Size = "half",
                CampaignId = "GSK-CALPOL-2025-Q1"
            }
        };
    }

    private CompanySpotlight? GetCompanySpotlight(string medicineName)
    {
        return new CompanySpotlight
        {
            CompanyName = "Micro Labs Ltd",
            LogoUrl = "https://cdn.suhamai.com/logos/microlabs.png",
            Description = "Micro Labs is one of India's leading pharmaceutical companies with a presence in over 50 countries. Known for quality, affordability, and innovation.",
            FeaturedProducts = new List<string>
            {
                "Dolo 650 - India's #1 Paracetamol",
                "Dolo 250 Suspension",
                "Ascoril Range",
                "ORS Electral"
            },
            ContactInfo = "1800-XXX-XXXX | pharma@microlabs.in",
            WebsiteUrl = "https://www.microlabsltd.com",
            SalesTeamContact = "Contact your regional sales manager"
        };
    }

    private string NormalizeGenericName(string name)
    {
        return name.ToLower().Trim()
            .Replace("-", "")
            .Replace(" ", "");
    }

    #endregion
}

/// <summary>
/// Database entities for sponsored content (for production use)
/// Add these to your DbContext
/// </summary>
public class SponsoredCampaignEntity
{
    public int Id { get; set; }
    public string CampaignId { get; set; } = "";
    public string CompanyId { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public string BrandName { get; set; } = "";
    public string GenericName { get; set; } = "";
    public SponsorshipTier Tier { get; set; }
    public decimal BidAmount { get; set; } // CPM or CPC rate
    public string BillingModel { get; set; } = "CPM"; // CPM, CPC, Fixed
    public decimal DailyBudget { get; set; }
    public decimal TotalBudget { get; set; }
    public decimal SpentAmount { get; set; }
    public string TargetRoles { get; set; } = "all"; // doctor,pharmacy,patient
    public string? TargetLocations { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsActive { get; set; }
    public string? BannerImageUrl { get; set; }
    public string? ClickUrl { get; set; }
    public string? PromoCode { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class AdImpressionEntity
{
    public long Id { get; set; }
    public string CampaignId { get; set; } = "";
    public string MedicineName { get; set; } = "";
    public string? UserId { get; set; }
    public string? UserRole { get; set; }
    public string? Location { get; set; }
    public string ImpressionType { get; set; } = ""; // view, click, conversion
    public DateTime Timestamp { get; set; }
    public string? DeviceInfo { get; set; }
}

public class PromotionalOfferEntity
{
    public int Id { get; set; }
    public string OfferId { get; set; } = "";
    public string CompanyId { get; set; } = "";
    public string BrandName { get; set; } = "";
    public string GenericName { get; set; } = "";
    public string OfferType { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string? DiscountPercentage { get; set; }
    public string? BonusScheme { get; set; }
    public string? MinOrderValue { get; set; }
    public string? PromoCode { get; set; }
    public string TargetAudience { get; set; } = "";
    public DateTime ValidFrom { get; set; }
    public DateTime ValidUntil { get; set; }
    public bool IsActive { get; set; }
    public int RedemptionCount { get; set; }
    public decimal CommissionRate { get; set; } // Platform's commission %
}
