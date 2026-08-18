# 💰 Suham.AI - Pharmaceutical Ad Revenue System

## Overview

Suham.AI's Ad Revenue System allows pharmaceutical companies to promote their brands, combinations, and offers to doctors, pharmacies, and patients through targeted advertising.

## 🎯 Ad Types

### 1. Brand Ads
Promote specific medicine brands when users search for the generic drug.

```
┌─────────────────────────────────────────────────────────────────╮
│ 🏆 Dolo 650                    by Micro Labs Ltd              │
├─────────────────────────────────────────────────────────────────┤
│ 🏅 #1 Selling Paracetamol in India                             │
│                                                                 │
│ Pack: 15 tablets       MRP: ₹32.50      ⭐ 4.8/5               │
│ 🎁 SPECIAL OFFER: ₹28.00 (14% OFF)                             │
│                                                                 │
│ 👨‍⚕️ Doctor Benefits: High patient compliance, trusted brand    │
│                                                                 │
│ 📞 Contact: 1800-123-4567 | sales@microlabs.in                 │
╰─────────────────────────────────────────────────────────────────╯
                                                    [Sponsored Ad]
```

### 2. Combination Ads
Promote fixed-dose combinations (FDCs) related to the searched drug.

### 3. Promotional Offers
Time-limited discounts and offers for pharmacies and distributors.

---

## 🎯 Targeting Options

| Target | Description |
|--------|-------------|
| **User Type** | Doctor, Pharmacy, Patient, or All |
| **Medicine** | Specific generic names (e.g., "Paracetamol") |
| **Location** | City/State-based targeting |
| **Time** | Schedule ads for specific hours |

### User-Specific Messaging

| User Type | Ad Focus |
|-----------|----------|
| **Doctor** | Clinical benefits, patient compliance, efficacy |
| **Pharmacy** | Margins, stock availability, wholesale pricing |
| **Patient** | Price, availability, brand trust |

---

## 💵 Pricing Models

### CPM (Cost Per Mille)
Pay per 1000 impressions. Best for brand awareness.

| Placement | CPM Rate |
|-----------|----------|
| Medicine Info Page | ₹50-200 |
| Search Results | ₹30-100 |
| Combination Section | ₹40-150 |

### CPC (Cost Per Click)
Pay only when users click. Best for conversions.

| Placement | CPC Rate |
|-----------|----------|
| "Buy Now" Click | ₹5-20 |
| "Contact Sales" Click | ₹10-30 |
| "View Details" Click | ₹2-8 |

---

## 📊 Revenue Estimation

### For Suham.AI

| Metric | Conservative | Moderate | Optimistic |
|--------|-------------|----------|------------|
| Monthly Active Users | 50,000 | 200,000 | 500,000 |
| Medicine Queries/User | 5 | 10 | 15 |
| Ads per Query | 3 | 4 | 5 |
| CPM Rate (avg) | ₹50 | ₹100 | ₹150 |
| **Monthly Ad Revenue** | ₹37,500 | ₹800,000 | ₹5,625,000 |

### For Pharmaceutical Companies

| Campaign Type | Budget | Expected Reach | Expected Clicks |
|---------------|--------|----------------|-----------------|
| Small | ₹10,000/month | 50,000 impressions | 500 clicks |
| Medium | ₹50,000/month | 300,000 impressions | 3,000 clicks |
| Large | ₹200,000/month | 1,500,000 impressions | 15,000 clicks |

---

## 🔌 API Endpoints

### For Enhanced Medicine Info (with Ads)

```http
GET /api/v1/medicine-enhanced/info/{medicineName}?userType=doctor
```

Response includes:
- Complete medicine information
- `sponsoredBrands` - Paid brand listings
- `featuredCombinations` - Paid combination ads
- `promotionalOffers` - Active offers

### For Pharmaceutical Companies (Ad Management)

```http
# Create Campaign
POST /api/v1/ads/campaigns
{
  "adType": "brand",
  "brandName": "Dolo 650",
  "targetMedicines": ["paracetamol", "acetaminophen"],
  "targetUserTypes": ["doctor", "pharmacy"],
  "bidAmount": 0.10,
  "billingModel": "CPM",
  "dailyBudget": 1000,
  "totalBudget": 30000,
  "startDate": "2025-01-01",
  "endDate": "2025-01-31"
}

# Get Campaign Analytics
GET /api/v1/ads/campaigns/{campaignId}/analytics

# Get Billing Summary
GET /api/v1/ads/billing?month=1&year=2025

# Add Funds
POST /api/v1/ads/billing/add-funds
{
  "amount": 50000,
  "paymentMethod": "upi"
}
```

---

## 🏭 Onboarding Pharmaceutical Companies

### Step 1: Registration
```
Company Name: ________________
GST Number: _________________
Contact Person: ______________
Email: _____________________
Phone: _____________________
```

### Step 2: Verification
- GST verification
- Drug license verification
- Brand authorization check

### Step 3: Account Setup
- Set up billing
- Add initial funds
- Create first campaign

### Step 4: Campaign Management
- Access dashboard
- Create/manage campaigns
- View analytics
- Download invoices

---

## 📈 Analytics Dashboard (For Pharma Companies)

```
╔═══════════════════════════════════════════════════════════════════╗
║                    CAMPAIGN DASHBOARD                             ║
╠═══════════════════════════════════════════════════════════════════╣
║                                                                   ║
║  📊 Campaign: Dolo 650 - January 2025                            ║
║  ─────────────────────────────────────────────────────────────   ║
║                                                                   ║
║  Impressions: 245,678        Clicks: 3,421        CTR: 1.39%     ║
║  Amount Spent: ₹24,567       Budget Left: ₹5,433                 ║
║                                                                   ║
║  ┌─────────────────────────────────────────────────────────────┐ ║
║  │ User Type Breakdown                                          │ ║
║  │ ───────────────────                                          │ ║
║  │ 👨‍⚕️ Doctors:   45% impressions, 2.1% CTR                      │ ║
║  │ 💊 Pharmacy:  35% impressions, 1.5% CTR                      │ ║
║  │ 🧑‍🤝‍🧑 Patients:  20% impressions, 0.8% CTR                      │ ║
║  └─────────────────────────────────────────────────────────────┘ ║
║                                                                   ║
║  Best Performing Times: 9AM-11AM, 7PM-9PM                        ║
║                                                                   ║
╚═══════════════════════════════════════════════════════════════════╝
```

---

## 🔄 Data Flow

```
┌─────────────────────────────────────────────────────────────────────┐
│                         AD SERVING FLOW                              │
├─────────────────────────────────────────────────────────────────────┤
│                                                                      │
│  User searches "Paracetamol"                                        │
│         │                                                            │
│         ▼                                                            │
│  ┌─────────────────────────────────────────────────────┐            │
│  │ 1. Get Medicine Info (Claude AI)                     │            │
│  │    - Drug details, dosage, side effects              │            │
│  │    - Brand names, combinations                        │            │
│  └─────────────────────────────────────────────────────┘            │
│         │                                                            │
│         ▼                                                            │
│  ┌─────────────────────────────────────────────────────┐            │
│  │ 2. Fetch Sponsored Content                           │            │
│  │    - Query ads for "paracetamol" + user type         │            │
│  │    - Sort by bid amount (highest first)              │            │
│  │    - Apply targeting filters                          │            │
│  └─────────────────────────────────────────────────────┘            │
│         │                                                            │
│         ▼                                                            │
│  ┌─────────────────────────────────────────────────────┐            │
│  │ 3. Track Impressions                                 │            │
│  │    - Log ad views for billing                        │            │
│  │    - Update campaign stats                           │            │
│  └─────────────────────────────────────────────────────┘            │
│         │                                                            │
│         ▼                                                            │
│  ┌─────────────────────────────────────────────────────┐            │
│  │ 4. Return Response                                   │            │
│  │    - Medicine info + Sponsored brands                │            │
│  │    - Marked as [Sponsored] for transparency          │            │
│  └─────────────────────────────────────────────────────┘            │
│         │                                                            │
│         ▼                                                            │
│  User clicks on sponsored brand                                     │
│         │                                                            │
│         ▼                                                            │
│  ┌─────────────────────────────────────────────────────┐            │
│  │ 5. Track Click                                       │            │
│  │    - Log click for billing                           │            │
│  │    - Redirect to brand page/order page               │            │
│  └─────────────────────────────────────────────────────┘            │
│                                                                      │
└─────────────────────────────────────────────────────────────────────┘
```

---

## 💡 Best Practices for Pharmaceutical Advertisers

### 1. Target the Right Audience
- **Doctors**: Focus on clinical benefits, studies, efficacy
- **Pharmacies**: Emphasize margins, availability, fast-moving stock
- **Patients**: Highlight trust, availability, price

### 2. Optimize Bid Strategy
- Start with moderate bids, adjust based on CTR
- Increase bids during peak hours (9-11 AM, 7-9 PM)
- Higher bids for doctor targeting (more valuable leads)

### 3. Create Compelling Badges
- "Doctor's Choice"
- "Best Seller"
- "Highest Rated"
- "New Launch"
- "Limited Offer"

### 4. Use Promotional Offers
- Festive discounts
- Bulk order discounts for pharmacies
- First-order discounts

---

## 🔒 Compliance & Transparency

1. **Clear Labeling**: All sponsored content marked as "[Sponsored]" or "Ad"
2. **No Medical Claims**: Ads cannot make unverified medical claims
3. **Verified Advertisers**: Only licensed pharmaceutical companies
4. **Drug Schedule Compliance**: Prescription drugs not advertised to patients
5. **Price Accuracy**: MRP and discounts must be accurate

---

## 📁 Files Reference

```
backend/
├── Services/
│   └── EnhancedMedicineService.cs    # Medicine info + ad serving
├── Controllers/
│   ├── EnhancedMedicineController.cs # Medicine API with ads
│   └── AdManagementController.cs     # Campaign management API
└── Models/
    └── (integrated in service files)

samples/
└── EnhancedMedicine/
    ├── Program.cs                    # Demo console app
    └── EnhancedMedicine.Sample.csproj
```

---

## 🚀 Quick Start

### Run the Demo

```bash
cd samples/EnhancedMedicine
dotnet run
```

### Test Different User Types

1. Select **Doctor** - See clinical-focused ads
2. Select **Pharmacy** - See margin-focused ads
3. Select **Patient** - See price-focused ads

---

## 📞 Contact

For pharmaceutical company partnerships:
- Email: ads@suhamai.com
- Phone: 1800-XXX-XXXX
