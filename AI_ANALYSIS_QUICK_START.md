# AI Medicine & Health Analysis - Quick Start Guide

## Overview
The MedConnect app now includes powerful AI-driven medicine analysis and health insights features powered by Claude Opus 4.5. This guide will help you quickly integrate and use these features.

## Getting Started

### 1. Backend Setup

#### Configure Claude API Key
Add to `appsettings.json`:
```json
{
  "Claude": {
    "ApiKey": "your-claude-api-key-here",
    "Model": "claude-opus-4-20250514"
  }
}
```

#### Services are Auto-Registered
The services are already registered in `Program.cs`:
- `IMedicineAnalysisService`
- `IHealthAnalysisService`

#### Start the API
```powershell
cd MedConnect.API
dotnet run
```

### 2. Test the APIs

**Note**: After starting the API with `dotnet run`, check the console output for the actual HTTPS port (usually 7001 or 5001).

#### Get Medicine Information

**PowerShell:**
```powershell
# Using curl.exe (recommended)
curl.exe -X GET "https://localhost:7001/api/Medicine/info/Paracetamol" `
  -H "accept: application/json" `
  -k

# Or using Invoke-RestMethod
Invoke-RestMethod -Uri "https://localhost:7001/api/Medicine/info/Paracetamol" `
  -Method Get `
  -Headers @{"accept"="application/json"} `
  -SkipCertificateCheck
```

**Bash/Linux/Mac:**
```bash
curl -X GET "https://localhost:7001/api/Medicine/info/Paracetamol" \
  -H "accept: application/json" \
  -k
```

#### Check Drug Interactions

**PowerShell:**
```powershell
$body = @{
  medicines = @("Aspirin", "Warfarin")
} | ConvertTo-Json

Invoke-RestMethod -Uri "https://localhost:7001/api/Medicine/interactions" `
  -Method Post `
  -Body $body `
  -ContentType "application/json" `
  -SkipCertificateCheck
```

**Bash:**
```bash
curl -X POST "https://localhost:7001/api/Medicine/interactions" \
  -H "Content-Type: application/json" \
  -d '{"medicines": ["Aspirin", "Warfarin"]}' \
  -k
```

#### Get Health Insights (Requires Auth)

**PowerShell:**
```powershell
$token = "YOUR_JWT_TOKEN"
Invoke-RestMethod -Uri "https://localhost:7001/api/HealthAnalysis/prescription/YOUR_PRESCRIPTION_ID" `
  -Method Get `
  -Headers @{"Authorization"="Bearer $token"} `
  -SkipCertificateCheck
```

**Bash:**
```bash
curl -X GET "https://localhost:7001/api/HealthAnalysis/prescription/YOUR_PRESCRIPTION_ID" \
  -H "Authorization: Bearer YOUR_JWT_TOKEN" \
  -k
```

## Using in Flutter

### 1. Import Required Files
```dart
import 'package:medconnect_app/data/models/medicine_analysis_models.dart';
import 'package:medconnect_app/data/models/health_analysis_models.dart';
import 'package:medconnect_app/data/repositories/analysis_repository.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
```

### 2. Use the Repository

#### Get Medicine Information
```dart
class MedicineInfoScreen extends ConsumerWidget {
  final String medicineName;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final repository = ref.read(analysisRepositoryProvider);

    return FutureBuilder<MedicineInfo>(
      future: repository.getMedicineInfo(medicineName),
      builder: (context, snapshot) {
        if (snapshot.hasData) {
          final info = snapshot.data!;
          return Column(
            children: [
              Text('Generic: ${info.genericName}'),
              Text('Class: ${info.drugClass}'),
              Text('Price: ${info.priceRange}'),
              // ... display more info
            ],
          );
        }
        return CircularProgressIndicator();
      },
    );
  }
}
```

#### Check Drug Interactions
```dart
Future<void> checkInteractions(List<String> medicines) async {
  final repository = ref.read(analysisRepositoryProvider);
  
  final result = await repository.checkDrugInteractions(medicines);
  
  if (result.hasInteractions) {
    // Show alert
    showDialog(
      context: context,
      builder: (context) => AlertDialog(
        title: Text('Drug Interactions Found'),
        content: Text('Risk Level: ${result.overallRisk}'),
        // ... show interaction details
      ),
    );
  }
}
```

#### Get Health Insights
```dart
Future<void> loadHealthInsights(String prescriptionId) async {
  final repository = ref.read(analysisRepositoryProvider);
  
  try {
    final insights = await repository.getPrescriptionHealthInsights(prescriptionId);
    
    // Display insights
    setState(() {
      _summary = insights.summary;
      _alerts = insights.alerts;
      _recommendations = insights.recommendations;
    });
  } catch (e) {
    // Handle error
    print('Error loading health insights: $e');
  }
}
```

#### Ask Medicine Questions (Chat)
```dart
Future<void> askQuestion(String question, String medicineName) async {
  final repository = ref.read(analysisRepositoryProvider);
  
  final response = await repository.askAboutMedicine(
    question: question,
    medicineName: medicineName,
    conversationHistory: _chatHistory,
  );
  
  setState(() {
    _chatHistory.add({
      'isUser': true,
      'content': question,
      'timestamp': DateTime.now().toIso8601String(),
    });
    _chatHistory.add({
      'isUser': false,
      'content': response.answer,
      'timestamp': DateTime.now().toIso8601String(),
    });
  });
}
```

## Example UI Implementations

### Medicine Information Card
```dart
Card(
  child: Padding(
    padding: EdgeInsets.all(16),
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(
          medicineInfo.name,
          style: Theme.of(context).textTheme.headline6,
        ),
        SizedBox(height: 8),
        Text('Generic: ${medicineInfo.genericName}'),
        SizedBox(height: 16),
        Text('Common Uses:', style: TextStyle(fontWeight: FontWeight.bold)),
        ...medicineInfo.uses!.map((use) => Text('• $use')),
        SizedBox(height: 16),
        Text('Side Effects:', style: TextStyle(fontWeight: FontWeight.bold)),
        ...medicineInfo.commonSideEffects!.map((effect) => Text('• $effect')),
      ],
    ),
  ),
)
```

### Health Alert Badge
```dart
Widget buildAlertBadge(HealthAlert alert) {
  Color color;
  IconData icon;
  
  switch (alert.severity) {
    case 'high':
      color = Colors.red;
      icon = Icons.error;
      break;
    case 'medium':
      color = Colors.orange;
      icon = Icons.warning;
      break;
    default:
      color = Colors.blue;
      icon = Icons.info;
  }
  
  return Container(
    padding: EdgeInsets.all(12),
    decoration: BoxDecoration(
      color: color.withOpacity(0.1),
      border: Border.all(color: color),
      borderRadius: BorderRadius.circular(8),
    ),
    child: Row(
      children: [
        Icon(icon, color: color),
        SizedBox(width: 8),
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                alert.title,
                style: TextStyle(
                  fontWeight: FontWeight.bold,
                  color: color,
                ),
              ),
              Text(alert.description),
              if (alert.actionRequired != null)
                Text(
                  'Action: ${alert.actionRequired}',
                  style: TextStyle(fontWeight: FontWeight.w500),
                ),
            ],
          ),
        ),
      ],
    ),
  );
}
```

### Health Recommendations Section
```dart
Widget buildRecommendations(HealthRecommendations recommendations) {
  return Column(
    crossAxisAlignment: CrossAxisAlignment.start,
    children: [
      if (recommendations.lifestyle?.isNotEmpty ?? false) ...[
        Text('Lifestyle', style: TextStyle(fontWeight: FontWeight.bold)),
        ...recommendations.lifestyle!.map((item) => 
          ListTile(
            leading: Icon(Icons.self_improvement),
            title: Text(item),
          ),
        ),
      ],
      if (recommendations.dietary?.isNotEmpty ?? false) ...[
        Text('Diet', style: TextStyle(fontWeight: FontWeight.bold)),
        ...recommendations.dietary!.map((item) => 
          ListTile(
            leading: Icon(Icons.restaurant),
            title: Text(item),
          ),
        ),
      ],
      if (recommendations.monitoring?.isNotEmpty ?? false) ...[
        Text('Monitor', style: TextStyle(fontWeight: FontWeight.bold)),
        ...recommendations.monitoring!.map((item) => 
          ListTile(
            leading: Icon(Icons.monitor_heart),
            title: Text(item),
          ),
        ),
      ],
    ],
  );
}
```

## Integration Points

### 1. Add to Prescription Detail Screen
Show health insights when viewing a prescription:
```dart
// In prescription detail screen
FutureBuilder<HealthInsights>(
  future: ref.read(analysisRepositoryProvider)
    .getPrescriptionHealthInsights(prescriptionId),
  builder: (context, snapshot) {
    if (snapshot.hasData) {
      return HealthInsightsCard(insights: snapshot.data!);
    }
    return SizedBox.shrink();
  },
)
```

### 2. Add Medicine Info Button
Add button to show medicine information:
```dart
IconButton(
  icon: Icon(Icons.info_outline),
  onPressed: () {
    Navigator.push(
      context,
      MaterialPageRoute(
        builder: (context) => MedicineInfoScreen(
          medicineName: medicine.name,
        ),
      ),
    );
  },
)
```

### 3. Add Interaction Checker
Before confirming a prescription, check interactions:
```dart
// Extract medicine names from prescription
final medicineNames = prescription.medicines
    .map((m) => m.name)
    .toList();

// Check interactions
final result = await repository.checkDrugInteractions(medicineNames);

if (result.hasInteractions && result.overallRisk == 'high') {
  // Show warning dialog
  await showDialog(...);
}
```

## Common Use Cases

### Use Case 1: Patient Views Medicine Info
1. Patient taps "Learn More" on a medicine
2. App calls `getMedicineInfo(medicineName)`
3. Display comprehensive info including price, side effects, alternatives

### Use Case 2: Pharmacy Checks Interactions
1. Pharmacy scans prescription
2. App extracts medicine names
3. Call `checkDrugInteractions(medicines)`
4. Show warnings if high-risk interactions found

### Use Case 3: Patient Gets Health Insights
1. Patient views prescription details
2. App calls `getPrescriptionHealthInsights(prescriptionId)`
3. Display health summary, alerts, and recommendations

### Use Case 4: Patient Asks Questions
1. Patient opens medicine chat
2. Types question about their medicine
3. App calls `askAboutMedicine(question, medicineName, history)`
4. Display AI response with disclaimer

## Error Handling

### Handle API Errors
```dart
try {
  final info = await repository.getMedicineInfo(medicineName);
  // Use info
} catch (e) {
  if (e.toString().contains('401')) {
    // Handle authentication error
    showLoginDialog();
  } else {
    // Show generic error
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(content: Text('Failed to load medicine information')),
    );
  }
}
```

### Show Loading States
```dart
class MedicineInfoScreen extends StatefulWidget {
  @override
  State<MedicineInfoScreen> createState() => _MedicineInfoScreenState();
}

class _MedicineInfoScreenState extends State<MedicineInfoScreen> {
  bool _isLoading = true;
  MedicineInfo? _info;
  String? _error;

  @override
  void initState() {
    super.initState();
    _loadInfo();
  }

  Future<void> _loadInfo() async {
    try {
      final repository = context.read<AnalysisRepository>();
      final info = await repository.getMedicineInfo(widget.medicineName);
      setState(() {
        _info = info;
        _isLoading = false;
      });
    } catch (e) {
      setState(() {
        _error = e.toString();
        _isLoading = false;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    if (_isLoading) {
      return Center(child: CircularProgressIndicator());
    }
    
    if (_error != null) {
      return Center(child: Text('Error: $_error'));
    }
    
    return MedicineInfoView(info: _info!);
  }
}
```

## Best Practices

### 1. Always Show Disclaimers
```dart
Text(
  'This information is for educational purposes only. '
  'Always consult your doctor or pharmacist.',
  style: TextStyle(
    fontSize: 12,
    fontStyle: FontStyle.italic,
    color: Colors.grey[600],
  ),
)
```

### 2. Cache Results
Consider caching medicine info to reduce API calls:
```dart
final _cache = <String, MedicineInfo>{};

Future<MedicineInfo> getMedicineInfoCached(String name) async {
  if (_cache.containsKey(name)) {
    return _cache[name]!;
  }
  
  final info = await repository.getMedicineInfo(name);
  _cache[name] = info;
  return info;
}
```

### 3. Handle Long Responses
For chat responses, show in scrollable view:
```dart
SingleChildScrollView(
  child: Padding(
    padding: EdgeInsets.all(16),
    child: Text(chatResponse.answer),
  ),
)
```

### 4. Provide Context
When analyzing prescriptions, include patient context if available:
```dart
final analysis = await repository.analyzePrescription(
  medicines: medicines,
  patientContext: {
    'age': patient.age,
    'gender': patient.gender,
    'allergies': patient.allergies,
  },
);
```

## Troubleshooting

### Issue: "Claude API key not configured"
**Solution**: Ensure `appsettings.json` has the Claude API key set.

### Issue: 401 Unauthorized
**Solution**: Check JWT token is valid and user is logged in.

### Issue: Slow responses
**Solution**: Claude API can take 3-10 seconds. Show loading indicators.

### Issue: Empty or null responses
**Solution**: Check logs for Claude API errors. May need to adjust prompts.

## Next Steps

1. **Build UI Screens**: Create dedicated screens for medicine info, health insights
2. **Add to Existing Screens**: Integrate into prescription detail view
3. **Test with Real Data**: Test with actual prescription scans
4. **User Testing**: Get feedback from pharmacists and patients
5. **Refinements**: Adjust prompts based on response quality

## Support

For issues or questions:
- Check logs in `MedConnect.API` for backend errors
- Check Flutter console for frontend errors
- Review [AI_MEDICINE_HEALTH_ANALYSIS_IMPLEMENTATION.md](./AI_MEDICINE_HEALTH_ANALYSIS_IMPLEMENTATION.md) for detailed implementation

## API Endpoints Summary

| Endpoint | Method | Auth | Purpose |
|----------|--------|------|---------|
| `/api/Medicine/info/{name}` | GET | No | Get medicine info |
| `/api/Medicine/interactions` | POST | No | Check interactions |
| `/api/Medicine/alternatives/{name}` | GET | No | Get alternatives |
| `/api/Medicine/analyze-prescription` | POST | Yes | Analyze prescription |
| `/api/Medicine/chat` | POST | No | Ask questions |
| `/api/Medicine/dosage-recommendation` | POST | Yes | Get dosage advice |
| `/api/HealthAnalysis/prescription/{id}` | GET | Yes | Get health insights |
| `/api/HealthAnalysis/alerts` | POST | Yes | Check health alerts |
| `/api/HealthAnalysis/recommendations` | POST | Yes | Get recommendations |

Happy coding! 🚀
