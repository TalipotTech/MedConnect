# Enhanced Medicine Feature - Architecture

## System Flow

```
┌─────────────────────────────────────────────────────────────────┐
│                    USER INTERACTION                             │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│  FLUTTER APP                                                     │
│                                                                  │
│  1. ScannedPrescriptionViewScreen                               │
│     - Shows prescription with medicine list                     │
│     - User taps on medicine card                                │
│                                                                  │
│  2. Navigation                                                   │
│     Navigator.push(EnhancedMedicineDetailScreen)                │
│     - Passes: medicineName, patientAge                          │
│                                                                  │
│  3. EnhancedMedicineDetailScreen                                │
│     - Calls: prescriptionRepository.getEnhancedMedicineInfo()   │
│     - Shows loading indicator                                   │
│                                                                  │
│  4. PrescriptionRepository                                       │
│     - Makes GET request to API                                  │
│     - Deserializes JSON response                                │
│                                                                  │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼ HTTP GET
┌─────────────────────────────────────────────────────────────────┐
│  .NET API                                                        │
│                                                                  │
│  5. PrescriptionScanController                                   │
│     GET /api/v1/prescription-scans/medicine/{name}/enhanced     │
│     - Receives: medicineName, patientAge (optional)             │
│     - Calls: medicineInfoService.GetEnhancedMedicineInfo()      │
│                                                                  │
│  6. MedicineInfoService                                          │
│     - Builds comprehensive AI prompt                            │
│     - Includes India-specific requirements                      │
│     - Calls: claudeService.ChatWithContextAsync()               │
│                                                                  │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼ API Call
┌─────────────────────────────────────────────────────────────────┐
│  CLAUDE AI (Anthropic)                                           │
│                                                                  │
│  7. AI Processing (3-10 seconds)                                │
│     - Analyzes medicine name                                    │
│     - Generates comprehensive pharmaceutical data               │
│     - Returns JSON with all details                             │
│                                                                  │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼ JSON Response
┌─────────────────────────────────────────────────────────────────┐
│  .NET API (continued)                                            │
│                                                                  │
│  8. MedicineInfoService                                          │
│     - Cleans JSON response (removes markdown)                   │
│     - Deserializes to EnhancedMedicineInfoResponse              │
│     - Returns to controller                                     │
│                                                                  │
│  9. PrescriptionScanController                                   │
│     - Wraps in response object with disclaimer                  │
│     - Returns HTTP 200 with JSON                                │
│                                                                  │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼ JSON Response
┌─────────────────────────────────────────────────────────────────┐
│  FLUTTER APP (continued)                                         │
│                                                                  │
│  10. PrescriptionRepository                                      │
│      - Receives JSON response                                   │
│      - Deserializes to EnhancedMedicineInfo                     │
│                                                                  │
│  11. EnhancedMedicineDetailScreen                               │
│      - Displays data in 8 tabs                                  │
│      - Applies color coding and formatting                      │
│      - Shows icons and visual hierarchy                         │
│                                                                  │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│               USER VIEWS COMPREHENSIVE DATA                      │
│                                                                  │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │ ┌──────────────────────────────────────────────────┐    │   │
│  │ │ Overview | Dosage | Brands | Side Effects | ... │    │   │
│  │ └──────────────────────────────────────────────────┘    │   │
│  │                                                          │   │
│  │  📋 Overview Tab                                        │   │
│  │  • Approved Uses                                        │   │
│  │  • Contraindications (⚠️ highlighted)                  │   │
│  │  • Formulations                                         │   │
│  │                                                          │   │
│  │  💊 Dosage Tab                                          │   │
│  │  • Neonate, Infant, Child, Adolescent, Adult, Elderly  │   │
│  │  • Pregnancy, Breastfeeding                             │   │
│  │  • Renal/Hepatic adjustments                            │   │
│  │                                                          │   │
│  │  🏷️ Brands Tab                                          │   │
│  │  • Premium: Calpol, Crocin (GSK)                       │   │
│  │  • Popular: Dolo 650 (Micro Labs) - #1 🥇            │   │
│  │  • Economy: Generic brands                              │   │
│  │  • Jan Aushadhi: Government schemes                     │   │
│  │                                                          │   │
│  │  ⚕️ Side Effects Tab                                    │   │
│  │  • Life-threatening (🔴 red)                           │   │
│  │  • Very Common, Common, Uncommon, Rare                  │   │
│  │                                                          │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                  │
└─────────────────────────────────────────────────────────────────┘
```

## Data Models

```
EnhancedMedicineInfo
├── Basic Info
│   ├── name
│   ├── genericName
│   ├── drugClass
│   ├── mechanismOfAction
│   └── otherNames[]
│
├── Pharmacology
│   └── pharmacokinetics
│       ├── absorption
│       ├── distribution
│       ├── metabolism
│       ├── excretion
│       ├── halfLife
│       └── bioavailability
│
├── Usage
│   ├── approvedUses[]
│   └── offLabelUses[]
│
├── Dosing
│   ├── dosageByAge
│   │   ├── neonate (DosageInfo)
│   │   ├── infant
│   │   ├── child
│   │   ├── adolescent
│   │   ├── adult
│   │   ├── elderly
│   │   ├── pregnant
│   │   └── breastfeeding
│   ├── renalDosing
│   │   ├── mildImpairment
│   │   ├── moderateImpairment
│   │   ├── severeImpairment
│   │   └── dialysis
│   └── hepaticDosing
│       ├── mildImpairment
│       ├── moderateImpairment
│       └── severeImpairment
│
├── Products
│   ├── formulations[]
│   │   ├── type
│   │   ├── strengths[]
│   │   ├── description
│   │   └── route
│   └── brands[]
│       ├── name
│       ├── company (CompanyInfo)
│       ├── packSizes[]
│       ├── priceRange
│       ├── mrpMin, mrpMax
│       ├── pharmacyMargin
│       ├── marketRank
│       └── specialFeatures[]
│
├── Safety
│   ├── sideEffects (by frequency)
│   │   ├── veryCommon[]
│   │   ├── common[]
│   │   ├── uncommon[]
│   │   ├── rare[]
│   │   └── lifeThreatening[]
│   ├── contraindications[]
│   ├── blackBoxWarnings[]
│   ├── pregnancySafety
│   │   ├── category
│   │   ├── firstTrimester
│   │   ├── secondTrimester
│   │   ├── thirdTrimester
│   │   └── recommendation
│   ├── lactationSafety
│   ├── pediatricSafety
│   └── geriatricSafety
│
├── Interactions
│   ├── drugInteractions[]
│   │   ├── drug
│   │   ├── severity (Major/Moderate/Minor)
│   │   ├── effect
│   │   └── management
│   └── foodInteractions[]
│
└── Storage & Emergency
    ├── storage
    │   ├── temperature
    │   ├── lightSensitivity
    │   ├── humidity
    │   ├── shelfLife
    │   └── specialInstructions
    └── overdose
        ├── toxicDose
        ├── symptoms[]
        ├── antidote
        └── management
```

## UI Component Hierarchy

```
EnhancedMedicineDetailScreen
├── AppBar
│   ├── Title: Medicine Name
│   └── Actions: [Refresh Button]
│
├── FutureBuilder<EnhancedMedicineInfo>
│   ├── Loading: CircularProgressIndicator
│   ├── Error: Error View with Retry
│   └── Success: SingleChildScrollView
│       ├── HeaderCard
│       │   ├── Medicine Name (headline)
│       │   ├── Generic Name (subtext)
│       │   ├── Drug Class Chips
│       │   └── Mechanism of Action
│       │
│       └── DefaultTabController (8 tabs)
│           ├── TabBar (scrollable)
│           │   ├── Overview
│           │   ├── Dosage
│           │   ├── Brands
│           │   ├── Side Effects
│           │   ├── Interactions
│           │   ├── Safety
│           │   ├── Storage
│           │   └── Pharmacology
│           │
│           └── TabBarView
│               ├── OverviewTab
│               │   ├── Approved Uses (bullets)
│               │   ├── Off-Label Uses (bullets)
│               │   ├── Contraindications (⚠️ red)
│               │   ├── Black Box Warnings (🔴 red)
│               │   └── Formulations (cards)
│               │
│               ├── DosageTab
│               │   ├── Neonate Card (👶)
│               │   ├── Infant Card (👶)
│               │   ├── Child Card (🧒)
│               │   ├── Adolescent Card (👤)
│               │   ├── Adult Card (👤)
│               │   ├── Elderly Card (👴)
│               │   ├── Pregnant Card (🤰 pink)
│               │   ├── Breastfeeding Card (🤱 purple)
│               │   ├── Renal Dosing Card
│               │   └── Hepatic Dosing Card
│               │
│               ├── BrandsTab
│               │   ├── Premium Brands Section (⭐)
│               │   ├── Popular Brands Section (📈)
│               │   ├── Economy Brands Section (💰)
│               │   └── Jan Aushadhi Section (🏥)
│               │
│               ├── SideEffectsTab
│               │   ├── Life-Threatening (🔴)
│               │   ├── Very Common (>10%)
│               │   ├── Common (1-10%)
│               │   ├── Uncommon (0.1-1%)
│               │   └── Rare (<0.1%)
│               │
│               ├── InteractionsTab
│               │   ├── Drug Interactions (severity colored)
│               │   └── Food Interactions
│               │
│               ├── SafetyTab
│               │   ├── Pregnancy Safety (🤰)
│               │   ├── Lactation Safety (🤱)
│               │   ├── Pediatric Safety (🧒)
│               │   └── Geriatric Safety (👴)
│               │
│               ├── StorageTab
│               │   ├── Storage Conditions
│               │   └── Overdose Information (⚠️)
│               │
│               └── PharmacologyTab
│                   ├── Absorption
│                   ├── Distribution
│                   ├── Metabolism
│                   ├── Excretion
│                   ├── Half-Life
│                   └── Bioavailability
```

## Color Coding

- 🔴 **Red** - Life-threatening, contraindications, major interactions
- 🟠 **Orange** - Moderate interactions, prescription required
- 🟡 **Yellow** - Minor interactions, warnings
- 🔵 **Blue** - Informational, instructions
- 🟢 **Green** - Economy options, safe
- 🟣 **Purple** - Breastfeeding specific
- 🌸 **Pink** - Pregnancy specific
- 🟤 **Amber** - Premium brands, market leaders

## Performance Considerations

- **Initial Load**: 3-10 seconds (AI processing)
- **Tab Switching**: Instant (data already loaded)
- **Caching**: Recommended for frequently accessed medicines
- **Background Loading**: Consider preloading when prescription opens
- **Offline Support**: Store popular medicines locally

## Error Handling

```
Try to fetch data
    ↓
API Call
    ↓
    ├─ Success → Parse JSON → Display UI
    │
    ├─ Timeout → Show retry button
    │
    ├─ Parse Error → Show default info
    │
    └─ Network Error → Show error message with retry
```

All errors show user-friendly messages with retry options.
