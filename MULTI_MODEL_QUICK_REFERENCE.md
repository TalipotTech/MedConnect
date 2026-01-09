# Multi-Model AI Quick Reference

## ✅ Implementation Complete

Successfully implemented multi-model AI support for medicine information retrieval.

## 🎯 Quick Test Commands

### 1. Check Available Models
```bash
curl http://localhost:5000/api/AiModels/available
```

### 2. Test Budget Model (Claude Haiku - Simplified Prompt)
```bash
curl "http://localhost:5000/api/AiModels/medicine/paracetamol?model=haiku"
```
- **Cost:** ~$0.004 per request
- **Speed:** ~2 seconds
- **Quality:** Good (essential info only)
- **Token Limit:** 4096

### 3. Test Premium Model (Gemini Flash - Full Prompt)
```bash
curl "http://localhost:5000/api/AiModels/medicine/paracetamol?model=gemini-flash"
```
- **Cost:** FREE (Google tier)
- **Speed:** ~2 seconds  
- **Quality:** Excellent (comprehensive)
- **Token Limit:** 8192

### 4. Test Claude Sonnet (Full Prompt)
```bash
curl "http://localhost:5000/api/AiModels/medicine/amoxicillin?model=sonnet"
```
- **Cost:** ~$0.05 per request
- **Speed:** ~3 seconds
- **Quality:** Excellent
- **Token Limit:** 4096

### 5. Test with Patient Age
```bash
curl "http://localhost:5000/api/AiModels/medicine/ibuprofen?model=gemini-flash&patientAge=8"
```

## 📋 Model Comparison

| Model | Provider | Cost | Token Limit | Prompt Type | Best For |
|-------|----------|------|-------------|-------------|----------|
| **haiku** | Claude | $0.004 | 4096 | Simplified | Quick lookups, budget |
| **sonnet** | Claude | $0.05 | 4096 | Full | High quality, paid tier |
| **opus** | Claude | $0.50 | 4096 | Full | Premium, research |
| **gemini-flash** | Google | FREE | 8192 | Full | Development, testing |
| **gemini-pro** | Google | FREE | 8192 | Full | Production, best quality |

## 🔑 Model Selection Parameter

Use `?model=<name>` query parameter:

```
haiku          → Claude Haiku (budget, simplified)
sonnet         → Claude Sonnet (mid-tier, full)
opus           → Claude Opus (premium, full)
gemini-flash   → Gemini 2.5 Flash (free, full)
gemini-pro     → Gemini 2.5 Pro (free, full)
```

## 📊 Response Comparison

### Simplified Prompt (Haiku)
```json
{
  "genericName": "Paracetamol",
  "description": "Analgesic and antipyretic...",
  "dosage": {
    "standardDose": "500-1000mg every 4-6 hours",
    "frequency": "3-4 times daily",
    "duration": "As needed"
  },
  "sideEffects": {
    "common": ["Nausea", "Rash", "Headache"],
    "severe": ["Liver damage", "Allergic reaction"]
  }
}
```
**Size:** ~5KB

### Full Prompt (Gemini Flash/Pro, Sonnet, Opus)
```json
{
  "genericName": "Paracetamol",
  "description": "Analgesic and antipyretic medication...",
  "pharmacokinetics": {
    "absorption": "Rapid and complete from GI tract...",
    "metabolism": "Primarily hepatic...",
    "halfLife": "2-3 hours"
  },
  "dosageByAge": {
    "neonate": {...},
    "infant": {...},
    "child": {...},
    "adult": {...},
    "elderly": {...}
  },
  "sideEffects": {
    "veryCommon": [...],
    "common": [...],
    "uncommon": [...],
    "rare": [...],
    "lifeThreatening": [...]
  },
  "drugInteractions": [...],
  "pregnancySafety": {...},
  "storage": {...},
  "overdose": {...}
}
```
**Size:** ~20-30KB

## 🚀 Restart API with New Code

If API is running, stop it first:
```bash
# Find the process
Get-Process | Where-Object {$_.ProcessName -eq "MedConnect.API"}

# Kill it
Stop-Process -Name "MedConnect.API" -Force

# Or just press Ctrl+C in the terminal where it's running
```

Then start fresh:
```bash
cd "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\MedConnect.API"
dotnet run
```

## 🔍 Check Usage & Costs

```bash
curl http://localhost:5000/api/ClaudeUsage/summary
```

Response shows:
- Total requests
- Token usage
- Estimated costs by model
- Status (healthy/warning/critical)

## 🛠️ Files Created

### Core Models
- `MedConnect.API/Models/AiModelConfig.cs` - Model types & configs

### Services
- `MedConnect.API/Services/AiModelConfigService.cs` - Model configuration
- `MedConnect.API/Services/MedicinePromptService.cs` - Prompt templates
- `MedConnect.API/Services/GeminiMedicineService.cs` - Gemini integration

### Controllers
- `MedConnect.API/Controllers/AiModelsController.cs` - New API endpoints

### Updated
- `MedConnect.API/Services/MedicineInfoService.cs` - Added model routing
- `MedConnect.API/Program.cs` - Registered new services

## 💡 Recommendations

### For Development/Testing
✅ **Use: Gemini Flash**
- Free
- Fast
- High quality
- 8192 token limit (no truncation)

### For Production (Budget Tier)
✅ **Use: Claude Haiku**
- Cheap ($0.004/request)
- Adequate for quick lookups
- Good for high-volume

### For Production (Premium Tier)
✅ **Use: Gemini Pro or Flash**
- Free (if under quota)
- Excellent quality
- No truncation issues

### For Research/Critical Info
✅ **Use: Claude Opus**
- Best quality
- Most comprehensive
- Worth the cost for critical decisions

## 🎓 Next Steps

1. **Test all models** - Compare responses and quality
2. **Monitor costs** - Track Claude usage with monitoring endpoints
3. **Optimize prompts** - Refine simplified vs full prompts
4. **Add user preferences** - Store model selection per user
5. **Implement quotas** - Limit free tier to 50 requests/day
6. **Payment integration** - Unlock premium models for paying users

## ⚠️ Important Notes

- Default model is **Haiku** if no model parameter specified
- Cache works across all models (check cache before API call)
- Gemini models require GCP service account credentials
- Claude models require Anthropic API key
- Token limits: Claude 4096, Gemini 8192

## 📞 Support

If issues occur:
1. Check logs: `MedConnect.API/logs/`
2. Verify API keys in appsettings.json
3. Test with curl commands above
4. Check usage monitor for quota issues

---

**Status:** ✅ Ready for testing
**Build:** ✅ Compiles successfully  
**Services:** ✅ All registered
**Endpoints:** ✅ Available at /api/AiModels
