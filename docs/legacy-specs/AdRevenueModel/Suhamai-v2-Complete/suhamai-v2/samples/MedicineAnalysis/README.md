# Medicine Analysis Sample - Suham.AI

A standalone console application demonstrating Claude AI integration for medicine analysis.

## 🚀 Quick Start

### Prerequisites
- .NET 8.0 SDK ([Download](https://dotnet.microsoft.com/download/dotnet/8.0))
- Internet connection

### Run the Sample

```bash
# Navigate to the sample directory
cd samples/MedicineAnalysis

# Run the application
dotnet run
```

## 📋 Features

| Feature | Description |
|---------|-------------|
| **Medicine Info** | Get comprehensive drug information |
| **Drug Interactions** | Check interactions between multiple medicines |
| **Prescription Analysis** | Analyze complete prescriptions |
| **AI Chat** | Ask questions about medicines |
| **Alternatives** | Find substitute medications |

## 🎯 Sample Output

```
╔══════════════════════════════════════════════════════════════╗
║           SUHAM.AI - Medicine Analysis with Claude           ║
╚══════════════════════════════════════════════════════════════╝

📋 Choose an option:
  1. Get Medicine Information
  2. Check Drug Interactions
  3. Analyze Prescription
  4. Ask about a Medicine (Chat)
  5. Get Medicine Alternatives
  6. Exit

👉 Enter your choice (1-6): 1

💊 Enter medicine name: Metformin

🔍 Fetching information for Metformin...

═══════════════════════════════════════════════════════════════
📋 MEDICINE INFORMATION: METFORMIN
═══════════════════════════════════════════════════════════════
Generic Name: Metformin Hydrochloride
Brand Names (India): Glycomet, Glucophage, Obimet, Gluformin

Drug Class: Biguanide (Oral Antidiabetic)

Uses:
- Type 2 Diabetes management
- Prediabetes prevention
- PCOS (off-label)

Typical Dosage:
- Starting: 500mg once daily with meals
- Maintenance: 500-1000mg twice daily
- Maximum: 2550mg/day

Common Side Effects:
- Nausea, vomiting
- Diarrhea
- Stomach upset
- Metallic taste

Serious Warnings:
⚠️ Lactic acidosis (rare but serious)
⚠️ Vitamin B12 deficiency with long-term use

Price Range: ₹30-150 for 30 tablets

═══════════════════════════════════════════════════════════════
⚠️ This information is for educational purposes only.
   Always consult your doctor or pharmacist.
```

## 🔑 API Configuration

The sample uses the Claude API. To use your own API key:

1. Get an API key from [Anthropic Console](https://console.anthropic.com/)
2. Update `Program.cs`:
   ```csharp
   private const string CLAUDE_API_KEY = "your-api-key-here";
   ```

**⚠️ Security Note:** Never commit API keys to source control. Use environment variables in production.

## 🏗️ Integration into Your App

### 1. Add the Service

```csharp
// In Program.cs or Startup.cs
builder.Services.Configure<ClaudeSettings>(
    builder.Configuration.GetSection("Claude"));

builder.Services.AddHttpClient<MedicineAnalysisService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
});
```

### 2. Add Configuration

```json
// In appsettings.json
{
  "Claude": {
    "ApiKey": "your-api-key",
    "UseOpus": false  // true for Opus (more powerful, more expensive)
  }
}
```

### 3. Use in Controller

```csharp
[ApiController]
[Route("api/medicine")]
public class MedicineController : ControllerBase
{
    private readonly MedicineAnalysisService _medicineService;

    public MedicineController(MedicineAnalysisService medicineService)
    {
        _medicineService = medicineService;
    }

    [HttpGet("info/{name}")]
    public async Task<ActionResult> GetInfo(string name)
    {
        var info = await _medicineService.GetMedicineInfoAsync(name);
        return Ok(info);
    }

    [HttpPost("interactions")]
    public async Task<ActionResult> CheckInteractions([FromBody] List<string> medicines)
    {
        var result = await _medicineService.CheckDrugInteractionsAsync(medicines);
        return Ok(result);
    }
}
```

## 💰 Claude API Pricing

| Model | Input (per 1M tokens) | Output (per 1M tokens) | Best For |
|-------|:---------------------:|:----------------------:|----------|
| **Sonnet 4** | $3.00 | $15.00 | Daily use, cost-effective |
| **Opus 4** | $15.00 | $75.00 | Complex analysis, highest quality |

Estimated costs:
- Medicine info query: ~$0.002-0.005
- Interaction check: ~$0.003-0.008
- Prescription analysis: ~$0.005-0.015

## 📝 Models Used

- **claude-sonnet-4-20250514** (default) - Fast, cost-effective
- **claude-opus-4-20250514** (optional) - Most powerful, best for complex queries

## 🛡️ Important Disclaimers

⚠️ **Medical Information Disclaimer:**
- This tool provides information for educational purposes only
- It is NOT a substitute for professional medical advice
- Always consult qualified healthcare providers
- Never make medication changes without doctor approval

## 📚 Files Reference

```
samples/MedicineAnalysis/
├── Program.cs                    # Main console application
├── MedicineAnalysis.Sample.csproj # Project file
└── README.md                     # This file

backend/Services/
├── MedicineAnalysisService.cs    # Full service for API integration
└── (other services...)

backend/Controllers/
├── MedicineController.cs         # API endpoints
└── (other controllers...)
```

## 🔗 Related Resources

- [Claude API Documentation](https://docs.anthropic.com/)
- [Suham.AI Main Repository](../)
- [.NET 8 Documentation](https://learn.microsoft.com/dotnet/)
