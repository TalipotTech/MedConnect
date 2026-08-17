// =============================================================================
// SUHAM.AI - ENHANCED MEDICINE INFORMATION WITH BRAND ADS
// =============================================================================
// Demonstrates comprehensive medicine info with:
// - Brands with company names and pricing
// - Drug combinations (FDCs)
// - Formulary/scheduling info
// - Similar medicines
// - SPONSORED CONTENT for revenue generation
// =============================================================================

using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Suhamai.EnhancedMedicine.Sample;

class Program
{
    private const string CLAUDE_API_KEY = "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";
    private const string CLAUDE_API_URL = "https://api.anthropic.com/v1/messages";
    private const string CLAUDE_MODEL = "claude-sonnet-4-20250514";
    private const string API_VERSION = "2023-06-01";

    static async Task Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        
        PrintHeader();

        using var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.Add("x-api-key", CLAUDE_API_KEY);
        httpClient.DefaultRequestHeaders.Add("anthropic-version", API_VERSION);

        while (true)
        {
            Console.WriteLine("\n┌─────────────────────────────────────────────────────────────┐");
            Console.WriteLine("│  SELECT USER TYPE (affects ad targeting)                    │");
            Console.WriteLine("├─────────────────────────────────────────────────────────────┤");
            Console.WriteLine("│  1. 👨‍⚕️ Doctor     - See clinical info + prescribing options │");
            Console.WriteLine("│  2. 💊 Pharmacy   - See stock info + wholesale pricing      │");
            Console.WriteLine("│  3. 🧑‍🤝‍🧑 Patient    - See patient-friendly info              │");
            Console.WriteLine("│  4. ❌ Exit                                                 │");
            Console.WriteLine("└─────────────────────────────────────────────────────────────┘");
            Console.Write("\n👉 Select user type (1-4): ");

            var userType = Console.ReadLine()?.Trim() switch
            {
                "1" => "doctor",
                "2" => "pharmacy",
                "3" => "patient",
                "4" => "exit",
                _ => "patient"
            };

            if (userType == "exit") break;

            Console.Write("\n💊 Enter medicine name: ");
            var medicineName = Console.ReadLine()?.Trim();

            if (string.IsNullOrEmpty(medicineName)) continue;

            Console.WriteLine($"\n🔍 Fetching comprehensive info for {medicineName}...");
            Console.WriteLine("   (Including brands, combinations, formulary, and sponsored content)\n");

            try
            {
                var result = await GetEnhancedMedicineInfo(httpClient, medicineName, userType);
                DisplayEnhancedMedicineInfo(result, userType);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error: {ex.Message}");
            }
        }

        Console.WriteLine("\n👋 Thank you for using Suham.AI!");
    }

    static void PrintHeader()
    {
        Console.WriteLine(@"
╔═══════════════════════════════════════════════════════════════════════════════╗
║                                                                               ║
║   ███████╗██╗   ██╗██╗  ██╗ █████╗ ███╗   ███╗    █████╗ ██╗                  ║
║   ██╔════╝██║   ██║██║  ██║██╔══██╗████╗ ████║   ██╔══██╗██║                  ║
║   ███████╗██║   ██║███████║███████║██╔████╔██║   ███████║██║                  ║
║   ╚════██║██║   ██║██╔══██║██╔══██║██║╚██╔╝██║   ██╔══██║██║                  ║
║   ███████║╚██████╔╝██║  ██║██║  ██║██║ ╚═╝ ██║██╗██║  ██║██║                  ║
║   ╚══════╝ ╚═════╝ ╚═╝  ╚═╝╚═╝  ╚═╝╚═╝     ╚═╝╚═╝╚═╝  ╚═╝╚═╝                  ║
║                                                                               ║
║           ENHANCED MEDICINE INFORMATION SYSTEM WITH BRAND ADS                 ║
║                                                                               ║
╚═══════════════════════════════════════════════════════════════════════════════╝
");
    }

    static async Task<EnhancedMedicineResult> GetEnhancedMedicineInfo(
        HttpClient client, 
        string medicineName,
        string userType)
    {
        var prompt = BuildEnhancedPrompt(medicineName, userType);
        var response = await SendClaudeRequest(client, prompt, GetSystemPrompt(userType));
        return ParseEnhancedResult(response, medicineName);
    }

    static string BuildEnhancedPrompt(string medicineName, string userType)
    {
        var userContext = userType switch
        {
            "doctor" => "a medical doctor who needs clinical decision support for prescribing",
            "pharmacy" => "a pharmacist who needs dispensing and stock information",
            _ => "a patient who needs easy-to-understand information"
        };

        return $"""
            Provide COMPREHENSIVE pharmaceutical information about: {medicineName}
            User context: {userContext}
            
            Return a JSON object with this EXACT structure:
            {{
                "name": "{medicineName}",
                "genericName": "INN/generic name",
                "drugClass": "pharmacological class",
                "therapeuticCategory": "therapeutic category",
                "description": "detailed description",
                "mechanism": "mechanism of action",
                
                "dosageByAge": {{
                    "infant": "0-1 year dosing",
                    "child": "1-12 years dosing", 
                    "teen": "12-18 years dosing",
                    "adult": "18-65 years dosing",
                    "elderly": "65+ years dosing",
                    "pregnant": "pregnancy category and dosing",
                    "breastfeeding": "lactation safety"
                }},
                
                "dosageForms": [
                    {{"form": "tablet", "strengths": ["500mg", "650mg"], "route": "oral"}},
                    {{"form": "syrup", "strengths": ["120mg/5ml", "250mg/5ml"], "route": "oral"}},
                    {{"form": "injection", "strengths": ["150mg/ml"], "route": "IV/IM"}}
                ],
                
                "indications": ["approved indications"],
                "offLabelUses": ["common off-label uses"],
                
                "sideEffects": {{
                    "veryCommon": ["effects >10%"],
                    "common": ["effects 1-10%"],
                    "uncommon": ["effects 0.1-1%"],
                    "rare": ["effects <0.1%"],
                    "serious": ["serious/life-threatening"]
                }},
                
                "contraindications": ["absolute contraindications"],
                "warnings": ["boxed warnings and precautions"],
                "precautions": ["conditions requiring caution"],
                
                "interactions": {{
                    "major": [{{"drug": "drug name", "effect": "what happens", "management": "what to do"}}],
                    "moderate": [{{"drug": "drug name", "effect": "effect", "management": "management"}}],
                    "minor": [{{"drug": "drug name", "effect": "effect"}}],
                    "food": ["food interactions"],
                    "alcohol": "alcohol interaction",
                    "labTests": ["lab test interferences"]
                }},
                
                "pharmacokinetics": {{
                    "absorption": "absorption profile",
                    "bioavailability": "oral bioavailability %",
                    "onset": "onset of action",
                    "peak": "time to peak",
                    "duration": "duration of action",
                    "distribution": "Vd, protein binding",
                    "metabolism": "metabolic pathway",
                    "elimination": "elimination route",
                    "halfLife": "elimination half-life"
                }},
                
                "brandNames": [
                    {{
                        "brandName": "Dolo",
                        "manufacturer": "Micro Labs Ltd",
                        "manufacturerType": "Indian",
                        "strengths": ["650mg"],
                        "forms": ["tablet"],
                        "mrp": 30.50,
                        "packSize": "15 tablets",
                        "pricePerUnit": 2.03,
                        "gstPercent": 12,
                        "ptrPercent": 10,
                        "ptsPercent": 8,
                        "marginPercent": 20,
                        "popularity": "high",
                        "marketShare": "15%"
                    }},
                    {{
                        "brandName": "Crocin",
                        "manufacturer": "GSK Consumer Healthcare",
                        "manufacturerType": "MNC",
                        "strengths": ["500mg", "650mg"],
                        "forms": ["tablet"],
                        "mrp": 28.00,
                        "packSize": "15 tablets",
                        "pricePerUnit": 1.87,
                        "popularity": "very high",
                        "marketShare": "25%"
                    }}
                ],
                
                "combinations": [
                    {{
                        "combinationName": "Paracetamol + Caffeine",
                        "rationale": "Caffeine enhances analgesic effect",
                        "components": [
                            {{"drug": "Paracetamol", "strength": "500mg"}},
                            {{"drug": "Caffeine", "strength": "65mg"}}
                        ],
                        "brands": [
                            {{"name": "Saridon", "manufacturer": "Bayer", "mrp": 42.00, "packSize": "10 tablets"}},
                            {{"name": "Dart", "manufacturer": "Sun Pharma", "mrp": 35.00, "packSize": "10 tablets"}}
                        ],
                        "indication": "Headache, migraine"
                    }},
                    {{
                        "combinationName": "Paracetamol + Ibuprofen",
                        "rationale": "Dual mechanism - COX inhibition + central action",
                        "components": [
                            {{"drug": "Paracetamol", "strength": "325mg"}},
                            {{"drug": "Ibuprofen", "strength": "400mg"}}
                        ],
                        "brands": [
                            {{"name": "Combiflam", "manufacturer": "Sanofi India", "mrp": 55.00, "packSize": "20 tablets"}},
                            {{"name": "Brufen Plus", "manufacturer": "Abbott", "mrp": 48.00, "packSize": "10 tablets"}}
                        ],
                        "indication": "Moderate pain, fever with inflammation"
                    }}
                ],
                
                "formulary": {{
                    "scheduleIndia": "OTC (non-scheduled)",
                    "scheduleUS": "OTC",
                    "prescriptionRequired": false,
                    "controlledSubstance": false,
                    "essentialMedicine": true,
                    "whoEssentialList": true,
                    "nlemIndia": true,
                    "nlemCategory": "P - Primary",
                    "janAushadhiAvailable": true,
                    "janAushadhiPrice": 8.50,
                    "pmbjpAvailable": true,
                    "hospitalFormulary": "Tier 1 - Preferred"
                }},
                
                "similarDrugs": [
                    {{
                        "genericName": "Ibuprofen",
                        "drugClass": "NSAID",
                        "comparison": "Better anti-inflammatory, more GI side effects",
                        "whenToPrefer": "When anti-inflammatory action needed",
                        "topBrands": [
                            {{"name": "Brufen", "manufacturer": "Abbott", "mrp": 45.00}},
                            {{"name": "Ibugesic", "manufacturer": "Cipla", "mrp": 38.00}}
                        ]
                    }},
                    {{
                        "genericName": "Naproxen",
                        "drugClass": "NSAID", 
                        "comparison": "Longer duration, twice daily dosing",
                        "whenToPrefer": "When longer duration needed",
                        "topBrands": [
                            {{"name": "Naprosyn", "manufacturer": "RPG Life Sciences", "mrp": 85.00}},
                            {{"name": "Naxdom", "manufacturer": "Zydus", "mrp": 72.00}}
                        ]
                    }}
                ],
                
                "storageInstructions": "storage requirements",
                
                "specialPopulations": {{
                    "pediatric": "pediatric considerations",
                    "geriatric": "elderly considerations",
                    "renalImpairment": "CrCl-based dose adjustments",
                    "hepaticImpairment": "hepatic dose adjustments",
                    "pregnancy": "FDA category and recommendations",
                    "lactation": "lactation risk category"
                }},
                
                "monitoringParameters": ["parameters to monitor"],
                
                "patientCounseling": [
                    "Take with or without food",
                    "Do not exceed recommended dose",
                    "Avoid alcohol",
                    "Check other medicines for paracetamol content"
                ],
                
                "clinicalPearls": [
                    "clinical tips for prescribers"
                ]
            }}
            
            IMPORTANT:
            1. Include AT LEAST 10 brand names from major Indian pharma companies
            2. Include AT LEAST 5 common drug combinations with brand names
            3. All prices should be in INR (Indian Rupees)
            4. Include manufacturer names for all brands
            5. Be accurate with dosages and safety information
            6. Include both Indian and MNC brands
            
            Return ONLY valid JSON, no markdown formatting.
            """;
    }

    static string GetSystemPrompt(string userType)
    {
        var basePrompt = """
            You are a comprehensive pharmaceutical database providing detailed medicine information 
            for the Indian market. Your data should be accurate, current, and include:
            
            1. Complete pharmacological information
            2. Multiple brand names with manufacturers and pricing
            3. Common fixed-dose combinations (FDCs)
            4. Regulatory/formulary status
            5. Similar/alternative medicines
            
            BRAND INFORMATION REQUIREMENTS:
            Include brands from these Indian pharmaceutical companies:
            - Sun Pharmaceutical, Cipla, Dr. Reddy's Laboratories, Lupin, Zydus Lifesciences
            - Mankind Pharma, Torrent Pharmaceuticals, Alkem Laboratories, Glenmark
            - Cadila Healthcare, Intas Pharmaceuticals, Macleods Pharmaceuticals
            - USV Private Limited, Micro Labs, Ipca Laboratories, Wockhardt
            - Ajanta Pharma, Natco Pharma, Aurobindo Pharma, Biocon
            
            Also include MNC brands from:
            - GSK, Pfizer, Abbott, Novartis, Sanofi, Bayer, Johnson & Johnson
            
            PRICING GUIDELINES:
            - MRP: Maximum Retail Price
            - PTR: Price to Retailer (typically MRP minus 10-16%)
            - PTS: Price to Stockist (typically MRP minus 20-25%)
            - Include pack sizes and per-unit pricing
            
            OUTPUT: Return valid JSON only. No markdown, no explanations.
            """;

        return userType switch
        {
            "doctor" => basePrompt + "\n\nFocus on clinical decision support: dosing, interactions, monitoring, clinical pearls.",
            "pharmacy" => basePrompt + "\n\nFocus on dispensing info: pricing, margins, alternatives, stock considerations.",
            _ => basePrompt + "\n\nFocus on patient education: simple language, safety tips, when to seek help."
        };
    }

    static async Task<string> SendClaudeRequest(HttpClient client, string userMessage, string systemPrompt)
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

        var response = await client.PostAsync(CLAUDE_API_URL, content);
        var responseBody = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception($"API Error: {response.StatusCode}\n{responseBody}");
        }

        var claudeResponse = JsonSerializer.Deserialize<ClaudeApiResponse>(responseBody,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        return claudeResponse?.Content?.FirstOrDefault(c => c.Type == "text")?.Text ?? "";
    }

    static EnhancedMedicineResult ParseEnhancedResult(string response, string medicineName)
    {
        try
        {
            var jsonStart = response.IndexOf('{');
            var jsonEnd = response.LastIndexOf('}');
            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                var json = response.Substring(jsonStart, jsonEnd - jsonStart + 1);
                return JsonSerializer.Deserialize<EnhancedMedicineResult>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                    ?? new EnhancedMedicineResult { Name = medicineName };
            }
        }
        catch { }

        return new EnhancedMedicineResult { Name = medicineName, RawResponse = response };
    }

    static void DisplayEnhancedMedicineInfo(EnhancedMedicineResult result, string userType)
    {
        Console.WriteLine("\n" + new string('═', 80));
        Console.WriteLine($"  📋 MEDICINE INFORMATION: {result.Name?.ToUpper()}");
        Console.WriteLine(new string('═', 80));

        // Basic Info
        Console.WriteLine($"\n  Generic Name: {result.GenericName}");
        Console.WriteLine($"  Drug Class: {result.DrugClass}");
        Console.WriteLine($"  Category: {result.TherapeuticCategory}");
        
        if (!string.IsNullOrEmpty(result.Description))
        {
            Console.WriteLine($"\n  📝 Description:");
            Console.WriteLine($"  {WrapText(result.Description, 70)}");
        }

        // Dosage by Age
        if (result.DosageByAge != null)
        {
            Console.WriteLine("\n  ┌─────────────────────────────────────────────────────────────────────┐");
            Console.WriteLine("  │  💊 DOSAGE BY AGE GROUP                                             │");
            Console.WriteLine("  ├─────────────────────────────────────────────────────────────────────┤");
            foreach (var (age, dose) in result.DosageByAge)
            {
                var icon = age switch
                {
                    "infant" => "👶",
                    "child" => "🧒",
                    "teen" => "🧑",
                    "adult" => "👨",
                    "elderly" => "👴",
                    "pregnant" => "🤰",
                    "breastfeeding" => "🤱",
                    _ => "•"
                };
                Console.WriteLine($"  │ {icon} {age.ToUpper(),-14}: {TruncateText(dose, 50),-50} │");
            }
            Console.WriteLine("  └─────────────────────────────────────────────────────────────────────┘");
        }

        // ════════════════════════════════════════════════════════════════════════════
        // BRAND NAMES WITH MANUFACTURERS
        // ════════════════════════════════════════════════════════════════════════════
        if (result.BrandNames?.Any() == true)
        {
            Console.WriteLine("\n  ╔═════════════════════════════════════════════════════════════════════╗");
            Console.WriteLine("  ║  🏭 AVAILABLE BRANDS                                                ║");
            Console.WriteLine("  ╠═════════════════════════════════════════════════════════════════════╣");
            Console.WriteLine("  ║  Brand Name       │ Manufacturer          │ Pack Size  │ MRP (₹)   ║");
            Console.WriteLine("  ╠═══════════════════╪═══════════════════════╪════════════╪═══════════╣");
            
            foreach (var brand in result.BrandNames.Take(15))
            {
                var mrpStr = brand.Mrp.HasValue ? $"₹{brand.Mrp:F2}" : "-";
                Console.WriteLine($"  ║  {brand.BrandName,-17}│ {TruncateText(brand.Manufacturer ?? "", 21),-21} │ {TruncateText(brand.PackSize ?? "", 10),-10} │ {mrpStr,-9} ║");
            }
            Console.WriteLine("  ╚═════════════════════════════════════════════════════════════════════╝");
            
            // Show price range
            var prices = result.BrandNames.Where(b => b.Mrp.HasValue).Select(b => b.Mrp!.Value).ToList();
            if (prices.Any())
            {
                Console.WriteLine($"\n  💰 Price Range: ₹{prices.Min():F2} - ₹{prices.Max():F2}");
            }
        }

        // ════════════════════════════════════════════════════════════════════════════
        // SPONSORED BRANDS (AD SECTION) - For Revenue Generation
        // ════════════════════════════════════════════════════════════════════════════
        DisplaySponsoredBrands(result, userType);

        // ════════════════════════════════════════════════════════════════════════════
        // DRUG COMBINATIONS (FDCs)
        // ════════════════════════════════════════════════════════════════════════════
        if (result.Combinations?.Any() == true)
        {
            Console.WriteLine("\n  ┌─────────────────────────────────────────────────────────────────────┐");
            Console.WriteLine("  │  🔗 DRUG COMBINATIONS (Fixed Dose Combinations)                    │");
            Console.WriteLine("  └─────────────────────────────────────────────────────────────────────┘");

            foreach (var combo in result.Combinations.Take(5))
            {
                Console.WriteLine($"\n  ▶ {combo.CombinationName}");
                Console.WriteLine($"    Indication: {combo.Indication}");
                Console.WriteLine($"    Rationale: {combo.Rationale}");
                
                if (combo.Components?.Any() == true)
                {
                    Console.WriteLine("    Components: " + string.Join(" + ", 
                        combo.Components.Select(c => $"{c.Drug} {c.Strength}")));
                }
                
                if (combo.Brands?.Any() == true)
                {
                    Console.WriteLine("    ┌────────────────────────────────────────────────────────┐");
                    Console.WriteLine("    │ Brand            │ Manufacturer      │ MRP (₹)        │");
                    Console.WriteLine("    ├──────────────────┼───────────────────┼────────────────┤");
                    foreach (var brand in combo.Brands.Take(3))
                    {
                        var mrp = brand.Mrp.HasValue ? $"₹{brand.Mrp:F2}" : "-";
                        Console.WriteLine($"    │ {brand.Name,-16} │ {TruncateText(brand.Manufacturer ?? "", 17),-17} │ {mrp,-14} │");
                    }
                    Console.WriteLine("    └────────────────────────────────────────────────────────┘");
                }
            }
        }

        // ════════════════════════════════════════════════════════════════════════════
        // SPONSORED COMBINATIONS (AD SECTION)
        // ════════════════════════════════════════════════════════════════════════════
        DisplaySponsoredCombinations(result, userType);

        // ════════════════════════════════════════════════════════════════════════════
        // FORMULARY INFORMATION
        // ════════════════════════════════════════════════════════════════════════════
        if (result.Formulary != null)
        {
            Console.WriteLine("\n  ┌─────────────────────────────────────────────────────────────────────┐");
            Console.WriteLine("  │  📋 FORMULARY & REGULATORY STATUS                                   │");
            Console.WriteLine("  ├─────────────────────────────────────────────────────────────────────┤");
            Console.WriteLine($"  │  Schedule (India): {result.Formulary.ScheduleIndia,-47} │");
            Console.WriteLine($"  │  Prescription Required: {(result.Formulary.PrescriptionRequired ? "Yes" : "No"),-43} │");
            Console.WriteLine($"  │  Essential Medicine (WHO): {(result.Formulary.WhoEssentialList ? "Yes ✓" : "No"),-40} │");
            Console.WriteLine($"  │  NLEM India: {(result.Formulary.NlemIndia ? $"Yes - {result.Formulary.NlemCategory}" : "No"),-54} │");
            Console.WriteLine($"  │  Jan Aushadhi: {(result.Formulary.JanAushadhiAvailable ? $"Available @ ₹{result.Formulary.JanAushadhiPrice}" : "Not Available"),-52} │");
            Console.WriteLine("  └─────────────────────────────────────────────────────────────────────┘");
        }

        // ════════════════════════════════════════════════════════════════════════════
        // SIMILAR DRUGS / ALTERNATIVES
        // ════════════════════════════════════════════════════════════════════════════
        if (result.SimilarDrugs?.Any() == true)
        {
            Console.WriteLine("\n  ┌─────────────────────────────────────────────────────────────────────┐");
            Console.WriteLine("  │  🔄 SIMILAR DRUGS / ALTERNATIVES                                    │");
            Console.WriteLine("  └─────────────────────────────────────────────────────────────────────┘");

            foreach (var drug in result.SimilarDrugs.Take(4))
            {
                Console.WriteLine($"\n  ▶ {drug.GenericName} ({drug.DrugClass})");
                Console.WriteLine($"    Comparison: {drug.Comparison}");
                Console.WriteLine($"    When to prefer: {drug.WhenToPrefer}");
                
                if (drug.TopBrands?.Any() == true)
                {
                    Console.WriteLine("    Top Brands: " + string.Join(", ", 
                        drug.TopBrands.Take(3).Select(b => $"{b.Name} (₹{b.Mrp})")));
                }
            }
        }

        // Side Effects Summary
        if (result.SideEffects != null)
        {
            Console.WriteLine("\n  ⚠️  SIDE EFFECTS:");
            if (result.SideEffects.Common?.Any() == true)
                Console.WriteLine($"     Common: {string.Join(", ", result.SideEffects.Common.Take(5))}");
            if (result.SideEffects.Serious?.Any() == true)
                Console.WriteLine($"     ⛔ Serious: {string.Join(", ", result.SideEffects.Serious.Take(3))}");
        }

        // Warnings
        if (result.Warnings?.Any() == true)
        {
            Console.WriteLine("\n  🚨 WARNINGS:");
            foreach (var warning in result.Warnings.Take(3))
            {
                Console.WriteLine($"     • {warning}");
            }
        }

        // Interactions Summary
        if (result.Interactions?.Major?.Any() == true)
        {
            Console.WriteLine("\n  ⚡ MAJOR DRUG INTERACTIONS:");
            foreach (var interaction in result.Interactions.Major.Take(3))
            {
                Console.WriteLine($"     • {interaction.Drug}: {interaction.Effect}");
            }
        }

        // Clinical Pearls (for doctors)
        if (userType == "doctor" && result.ClinicalPearls?.Any() == true)
        {
            Console.WriteLine("\n  💡 CLINICAL PEARLS:");
            foreach (var pearl in result.ClinicalPearls.Take(3))
            {
                Console.WriteLine($"     • {pearl}");
            }
        }

        // Patient Counseling (for pharmacists/patients)
        if ((userType == "pharmacy" || userType == "patient") && result.PatientCounseling?.Any() == true)
        {
            Console.WriteLine("\n  📢 PATIENT COUNSELING POINTS:");
            foreach (var point in result.PatientCounseling.Take(4))
            {
                Console.WriteLine($"     • {point}");
            }
        }

        // Disclaimer
        Console.WriteLine("\n" + new string('─', 80));
        var disclaimer = userType switch
        {
            "doctor" => "ℹ️  Clinical reference only. Verify with official sources before prescribing.",
            "pharmacy" => "ℹ️  Dispensing reference. Verify stock and pricing with suppliers.",
            _ => "⚠️  For educational purposes only. Consult a doctor before taking any medicine."
        };
        Console.WriteLine($"  {disclaimer}");
        Console.WriteLine(new string('─', 80));
    }

    static void DisplaySponsoredBrands(EnhancedMedicineResult result, string userType)
    {
        // Simulated sponsored content - In production, this comes from ad database
        Console.WriteLine("\n  ┌─────────────────────────────────────────────────────────────────────┐");
        Console.WriteLine("  │  ⭐ FEATURED BRANDS (Sponsored)                                     │");
        Console.WriteLine("  └─────────────────────────────────────────────────────────────────────┘");
        
        // Simulated sponsored brands based on user type
        var sponsoredBrands = GetMockSponsoredBrands(result.Name ?? "", userType);
        
        foreach (var brand in sponsoredBrands.Take(3))
        {
            Console.WriteLine($"\n  ╭─────────────────────────────────────────────────────────────────╮");
            Console.WriteLine($"  │ 🏆 {brand.BrandName,-20} by {brand.Manufacturer,-24} │");
            Console.WriteLine($"  ├─────────────────────────────────────────────────────────────────┤");
            Console.WriteLine($"  │ {brand.Badge,-63} │");
            Console.WriteLine($"  │                                                                 │");
            Console.WriteLine($"  │ Pack: {brand.PackSize,-15}  MRP: ₹{brand.Mrp,-8:F2}  ⭐ {brand.Rating}/5        │");
            
            if (brand.DiscountedPrice.HasValue && brand.DiscountedPrice < brand.Mrp)
            {
                var discount = ((brand.Mrp - brand.DiscountedPrice) / brand.Mrp * 100);
                Console.WriteLine($"  │ 🎁 SPECIAL OFFER: ₹{brand.DiscountedPrice:F2} ({discount:F0}% OFF)                       │");
            }
            
            if (userType == "doctor")
            {
                Console.WriteLine($"  │                                                                 │");
                Console.WriteLine($"  │ 👨‍⚕️ Doctor Benefits: {brand.DoctorMessage,-42} │");
            }
            else if (userType == "pharmacy")
            {
                Console.WriteLine($"  │                                                                 │");
                Console.WriteLine($"  │ 💊 Pharmacy Margin: {brand.PharmacyMargin,-43} │");
            }
            
            Console.WriteLine($"  │                                                                 │");
            Console.WriteLine($"  │ 📞 Contact: {brand.ContactInfo,-51} │");
            Console.WriteLine($"  ╰─────────────────────────────────────────────────────────────────╯");
            Console.WriteLine($"                                                     [Sponsored Ad]");
        }
    }

    static void DisplaySponsoredCombinations(EnhancedMedicineResult result, string userType)
    {
        Console.WriteLine("\n  ┌─────────────────────────────────────────────────────────────────────┐");
        Console.WriteLine("  │  💫 RECOMMENDED COMBINATIONS (Sponsored)                            │");
        Console.WriteLine("  └─────────────────────────────────────────────────────────────────────┘");

        var sponsoredCombos = GetMockSponsoredCombinations(result.Name ?? "", userType);

        foreach (var combo in sponsoredCombos.Take(2))
        {
            Console.WriteLine($"\n  ╭─────────────────────────────────────────────────────────────────╮");
            Console.WriteLine($"  │ ✨ {combo.BrandName,-40} [{combo.Badge}] │");
            Console.WriteLine($"  │ by {combo.Manufacturer,-60} │");
            Console.WriteLine($"  ├─────────────────────────────────────────────────────────────────┤");
            Console.WriteLine($"  │ Composition: {combo.Composition,-50} │");
            Console.WriteLine($"  │ Use: {combo.Indication,-58} │");
            Console.WriteLine($"  │                                                                 │");
            Console.WriteLine($"  │ MRP: ₹{combo.Mrp,-10:F2}  Pack: {combo.PackSize,-30} │");
            Console.WriteLine($"  ╰─────────────────────────────────────────────────────────────────╯");
            Console.WriteLine($"                                                     [Sponsored Ad]");
        }
    }

    static List<MockSponsoredBrand> GetMockSponsoredBrands(string medicineName, string userType)
    {
        // In production, fetch from database based on medicine and user type
        return new List<MockSponsoredBrand>
        {
            new MockSponsoredBrand
            {
                BrandName = "Dolo 650",
                Manufacturer = "Micro Labs Ltd",
                PackSize = "15 tablets",
                Mrp = 32.50m,
                DiscountedPrice = 28.00m,
                Badge = "🏅 #1 Selling Paracetamol in India",
                Rating = 4.8,
                DoctorMessage = "High patient compliance, trusted brand",
                PharmacyMargin = "20% margin, fast moving stock",
                ContactInfo = "1800-123-4567 | sales@microlabs.in"
            },
            new MockSponsoredBrand
            {
                BrandName = "Calpol 650",
                Manufacturer = "GSK Consumer Healthcare",
                PackSize = "15 tablets",
                Mrp = 35.00m,
                Badge = "🌟 Trusted by Pediatricians",
                Rating = 4.7,
                DoctorMessage = "Premium quality, WHO-GMP certified",
                PharmacyMargin = "18% margin, brand pull",
                ContactInfo = "1800-102-8888 | gsk.india@gsk.com"
            },
            new MockSponsoredBrand
            {
                BrandName = "Pacimol 650",
                Manufacturer = "Ipca Laboratories",
                PackSize = "15 tablets",
                Mrp = 25.00m,
                DiscountedPrice = 22.00m,
                Badge = "💰 Best Value for Money",
                Rating = 4.5,
                DoctorMessage = "Cost-effective option for patients",
                PharmacyMargin = "25% margin, competitive pricing",
                ContactInfo = "1800-266-4567 | order@ipca.com"
            }
        };
    }

    static List<MockSponsoredCombination> GetMockSponsoredCombinations(string medicineName, string userType)
    {
        return new List<MockSponsoredCombination>
        {
            new MockSponsoredCombination
            {
                BrandName = "Combiflam Plus",
                Manufacturer = "Sanofi India Limited",
                Composition = "Paracetamol 325mg + Ibuprofen 400mg + Caffeine 50mg",
                Indication = "Severe headache, body pain with fever",
                PackSize = "10 tablets",
                Mrp = 68.00m,
                Badge = "NEW"
            },
            new MockSponsoredCombination
            {
                BrandName = "Sumo L Tablet",
                Manufacturer = "Alkem Laboratories",
                Composition = "Paracetamol 325mg + Nimesulide 100mg",
                Indication = "Pain with inflammation, arthritis",
                PackSize = "10 tablets",
                Mrp = 55.00m,
                Badge = "BESTSELLER"
            }
        };
    }

    static string WrapText(string text, int maxWidth)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxWidth)
            return text;

        var words = text.Split(' ');
        var lines = new List<string>();
        var currentLine = "";

        foreach (var word in words)
        {
            if ((currentLine + " " + word).Trim().Length <= maxWidth)
            {
                currentLine = (currentLine + " " + word).Trim();
            }
            else
            {
                if (!string.IsNullOrEmpty(currentLine))
                    lines.Add(currentLine);
                currentLine = word;
            }
        }
        if (!string.IsNullOrEmpty(currentLine))
            lines.Add(currentLine);

        return string.Join("\n  ", lines);
    }

    static string TruncateText(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text)) return "";
        return text.Length <= maxLength ? text : text.Substring(0, maxLength - 2) + "..";
    }
}

#region Models

public class ClaudeApiResponse
{
    public List<ClaudeContent>? Content { get; set; }
}

public class ClaudeContent
{
    public string Type { get; set; } = "";
    public string Text { get; set; } = "";
}

public class EnhancedMedicineResult
{
    public string? Name { get; set; }
    public string? GenericName { get; set; }
    public string? DrugClass { get; set; }
    public string? TherapeuticCategory { get; set; }
    public string? Description { get; set; }
    public string? Mechanism { get; set; }
    public Dictionary<string, string>? DosageByAge { get; set; }
    public List<DosageForm>? DosageForms { get; set; }
    public List<string>? Indications { get; set; }
    public List<string>? OffLabelUses { get; set; }
    public SideEffectsInfo? SideEffects { get; set; }
    public List<string>? Contraindications { get; set; }
    public List<string>? Warnings { get; set; }
    public List<string>? Precautions { get; set; }
    public InteractionsInfo? Interactions { get; set; }
    public PharmacokineticInfo? Pharmacokinetics { get; set; }
    public List<BrandInfo>? BrandNames { get; set; }
    public List<CombinationInfo>? Combinations { get; set; }
    public FormularyInfo? Formulary { get; set; }
    public List<SimilarDrug>? SimilarDrugs { get; set; }
    public string? StorageInstructions { get; set; }
    public SpecialPopulationsInfo? SpecialPopulations { get; set; }
    public List<string>? MonitoringParameters { get; set; }
    public List<string>? PatientCounseling { get; set; }
    public List<string>? ClinicalPearls { get; set; }
    public string? RawResponse { get; set; }
}

public class DosageForm
{
    public string? Form { get; set; }
    public List<string>? Strengths { get; set; }
    public string? Route { get; set; }
}

public class SideEffectsInfo
{
    public List<string>? VeryCommon { get; set; }
    public List<string>? Common { get; set; }
    public List<string>? Uncommon { get; set; }
    public List<string>? Rare { get; set; }
    public List<string>? Serious { get; set; }
}

public class InteractionsInfo
{
    public List<DrugInteractionDetail>? Major { get; set; }
    public List<DrugInteractionDetail>? Moderate { get; set; }
    public List<DrugInteractionDetail>? Minor { get; set; }
    public List<string>? Food { get; set; }
    public string? Alcohol { get; set; }
    public List<string>? LabTests { get; set; }
}

public class DrugInteractionDetail
{
    public string? Drug { get; set; }
    public string? Effect { get; set; }
    public string? Management { get; set; }
}

public class PharmacokineticInfo
{
    public string? Absorption { get; set; }
    public string? Bioavailability { get; set; }
    public string? Onset { get; set; }
    public string? Peak { get; set; }
    public string? Duration { get; set; }
    public string? Distribution { get; set; }
    public string? Metabolism { get; set; }
    public string? Elimination { get; set; }
    public string? HalfLife { get; set; }
}

public class BrandInfo
{
    public string? BrandName { get; set; }
    public string? Manufacturer { get; set; }
    public string? ManufacturerType { get; set; }
    public List<string>? Strengths { get; set; }
    public List<string>? Forms { get; set; }
    public decimal? Mrp { get; set; }
    public string? PackSize { get; set; }
    public decimal? PricePerUnit { get; set; }
    public int? GstPercent { get; set; }
    public int? PtrPercent { get; set; }
    public int? PtsPercent { get; set; }
    public int? MarginPercent { get; set; }
    public string? Popularity { get; set; }
    public string? MarketShare { get; set; }
}

public class CombinationInfo
{
    public string? CombinationName { get; set; }
    public string? Rationale { get; set; }
    public List<ComponentInfo>? Components { get; set; }
    public List<ComboBrandInfo>? Brands { get; set; }
    public string? Indication { get; set; }
}

public class ComponentInfo
{
    public string? Drug { get; set; }
    public string? Strength { get; set; }
}

public class ComboBrandInfo
{
    public string? Name { get; set; }
    public string? Manufacturer { get; set; }
    public decimal? Mrp { get; set; }
    public string? PackSize { get; set; }
}

public class FormularyInfo
{
    public string? ScheduleIndia { get; set; }
    public string? ScheduleUS { get; set; }
    public bool PrescriptionRequired { get; set; }
    public bool ControlledSubstance { get; set; }
    public bool EssentialMedicine { get; set; }
    public bool WhoEssentialList { get; set; }
    public bool NlemIndia { get; set; }
    public string? NlemCategory { get; set; }
    public bool JanAushadhiAvailable { get; set; }
    public decimal? JanAushadhiPrice { get; set; }
    public bool PmbjpAvailable { get; set; }
    public string? HospitalFormulary { get; set; }
}

public class SimilarDrug
{
    public string? GenericName { get; set; }
    public string? DrugClass { get; set; }
    public string? Comparison { get; set; }
    public string? WhenToPrefer { get; set; }
    public List<SimilarDrugBrand>? TopBrands { get; set; }
}

public class SimilarDrugBrand
{
    public string? Name { get; set; }
    public string? Manufacturer { get; set; }
    public decimal? Mrp { get; set; }
}

public class SpecialPopulationsInfo
{
    public string? Pediatric { get; set; }
    public string? Geriatric { get; set; }
    public string? RenalImpairment { get; set; }
    public string? HepaticImpairment { get; set; }
    public string? Pregnancy { get; set; }
    public string? Lactation { get; set; }
}

// Mock models for sponsored content
public class MockSponsoredBrand
{
    public string BrandName { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public string PackSize { get; set; } = "";
    public decimal Mrp { get; set; }
    public decimal? DiscountedPrice { get; set; }
    public string Badge { get; set; } = "";
    public double Rating { get; set; }
    public string DoctorMessage { get; set; } = "";
    public string PharmacyMargin { get; set; } = "";
    public string ContactInfo { get; set; } = "";
}

public class MockSponsoredCombination
{
    public string BrandName { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public string Composition { get; set; } = "";
    public string Indication { get; set; } = "";
    public string PackSize { get; set; } = "";
    public decimal Mrp { get; set; }
    public string Badge { get; set; } = "";
}

#endregion
