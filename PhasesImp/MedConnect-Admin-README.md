# MedConnect Admin Dashboard

## AI-Powered Healthcare Admin Portal with GCP Monitoring

A **Blazor Server** admin dashboard for monitoring AI usage, costs, and system health for the MedConnect healthcare platform.

---

## 🏗️ Architecture

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                       ADMIN DASHBOARD ARCHITECTURE                           │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  ┌─────────────────────────────────────────────────────────────────────┐    │
│  │                     BLAZOR SERVER DASHBOARD                          │    │
│  │                        (MudBlazor UI)                                │    │
│  │                                                                      │    │
│  │  ┌─────────────┐ ┌─────────────┐ ┌─────────────┐ ┌─────────────┐   │    │
│  │  │  Dashboard  │ │  AI Usage   │ │    Cost     │ │  Settings   │   │    │
│  │  │   Overview  │ │  Analytics  │ │  Analytics  │ │  & Alerts   │   │    │
│  │  └─────────────┘ └─────────────┘ └─────────────┘ └─────────────┘   │    │
│  └─────────────────────────────────────────────────────────────────────┘    │
│                                    │                                         │
│                                    ▼                                         │
│  ┌─────────────────────────────────────────────────────────────────────┐    │
│  │                        SERVICE LAYER                                 │    │
│  │                                                                      │    │
│  │  ┌───────────────┐  ┌───────────────┐  ┌───────────────────────┐   │    │
│  │  │ AdminDashboard│  │ BudgetAlert   │  │ Export Service        │   │    │
│  │  │    Service    │  │   Service     │  │ (PDF/Excel Reports)   │   │    │
│  │  └───────────────┘  └───────────────┘  └───────────────────────┘   │    │
│  │                                                                      │    │
│  │  ┌───────────────┐  ┌───────────────┐  ┌───────────────────────┐   │    │
│  │  │ AiUsageTracking│ │ GcpMonitoring │  │ Background Services   │   │    │
│  │  │    Service    │  │   Service     │  │ (Alerts, Aggregation) │   │    │
│  │  └───────────────┘  └───────────────┘  └───────────────────────┘   │    │
│  └─────────────────────────────────────────────────────────────────────┘    │
│                │                    │                     │                  │
│                ▼                    ▼                     ▼                  │
│  ┌─────────────────────┐  ┌─────────────────┐  ┌─────────────────────┐     │
│  │    PostgreSQL       │  │  SignalR Hub    │  │   Google Cloud      │     │
│  │  (AI Usage Logs)    │  │(Real-time Alerts)│  │   Monitoring API    │     │
│  └─────────────────────┘  └─────────────────┘  └─────────────────────┘     │
│                                                                              │
└─────────────────────────────────────────────────────────────────────────────┘
```

---

## 📊 Features

### 1. Dashboard Overview
- **Real-time KPIs**: Today's scans, costs, tokens, success rate
- **Monthly projections**: Projected costs based on current usage
- **User statistics**: Active doctors, total patients, pharmacies
- **Recent activity feed**: Live scan activity stream

### 2. AI Usage Analytics
- **Token breakdown**: Input tokens, output tokens, image tokens
- **Daily/hourly trends**: Usage patterns over time
- **Model comparison**: Gemini Pro vs Flash usage
- **Request type distribution**: Consultations, prescriptions, lab results

### 3. Cost Analytics
- **Budget tracking**: Monthly budget vs actual spend
- **Cost per scan**: Average cost per request type
- **Model cost comparison**: Pro vs Flash cost efficiency
- **Pricing reference**: Live Vertex AI pricing info

### 4. Budget Alerts & Notifications
- **Configurable thresholds**: 50%, 80%, 90%, 100% alerts
- **Cost spike detection**: Alert when daily cost exceeds normal
- **Error rate monitoring**: Alert on high failure rates
- **Multi-channel notifications**: Email and Slack support
- **Real-time alerts**: SignalR push notifications

### 5. Export & Reports
- **PDF Reports**: Professional monthly billing reports
- **Excel Export**: Detailed usage logs with filtering
- **Scheduled Reports**: Automated weekly/monthly emails
- **Doctor Usage Reports**: Per-user billing breakdown

### 6. GCP Integration
- **Cloud Monitoring**: Real-time metrics from Vertex AI
- **Quota tracking**: API quota usage and limits
- **Billing data**: Direct integration with GCP billing

### 7. Background Services
- **Budget monitoring**: Checks thresholds every 15 minutes
- **Daily aggregation**: Summarizes usage at midnight
- **Monthly quota reset**: Resets doctor limits on 1st
- **Scheduled reports**: Sends weekly/monthly reports

---

## 🚀 Quick Start

### Prerequisites

- .NET 8 SDK
- PostgreSQL 16+
- Google Cloud account with Vertex AI enabled
- Service account with monitoring permissions

### 1. Configure GCP Credentials

```bash
# Set up service account
export GOOGLE_APPLICATION_CREDENTIALS="/path/to/service-account.json"

# Required IAM roles:
# - roles/monitoring.viewer
# - roles/aiplatform.user
# - roles/billing.viewer (optional, for billing data)
```

### 2. Update Configuration

```json
// appsettings.json
{
  "ConnectionStrings": {
    "PostgreSQL": "Host=localhost;Database=medconnect;Username=admin;Password=xxx"
  },
  "VertexAI": {
    "ProjectId": "your-gcp-project-id",
    "Location": "us-central1"
  }
}
```

### 3. Run the Dashboard

```bash
cd MedConnect.Admin
dotnet restore
dotnet run

# Dashboard available at: https://localhost:5001/admin
```

---

## 📁 Project Structure

```
MedConnect.Admin/
├── Program.cs                          # Application entry point
├── MedConnect.Admin.csproj             # Project file
├── appsettings.json                    # Configuration
│
├── Components/
│   ├── App.razor                       # Root component
│   ├── Routes.razor                    # Routing configuration
│   │
│   ├── Layout/
│   │   └── MainLayout.razor            # Admin layout with sidebar
│   │
│   └── Pages/
│       ├── Dashboard.razor             # Main dashboard with KPIs
│       ├── AiUsage.razor               # Detailed AI usage stats
│       ├── CostAnalytics.razor         # Cost breakdown & projections
│       ├── Quotas.razor                # Doctor quota management
│       ├── Settings.razor              # Budget alerts & export settings
│       └── SystemHealth.razor          # System monitoring
│
├── Services/
│   ├── AdminDashboardService.cs        # Dashboard data aggregation
│   ├── AiUsageTrackingService.cs       # AI request tracking
│   ├── GcpMonitoringService.cs         # GCP Cloud Monitoring integration
│   ├── TrackedGeminiOcrService.cs      # OCR with usage tracking
│   ├── BudgetAlertService.cs           # Budget alerts & notifications
│   ├── ExportService.cs                # PDF & Excel report generation
│   └── BackgroundServices.cs           # Scheduled tasks
│
└── Models/
    └── AiUsageModels.cs                # Usage tracking entities
```

---

## 📈 Token Tracking

### How Token Tracking Works

Every Gemini API call is tracked with:

```csharp
// Tracked for each scan
public class AiUsageLog
{
    public int InputTokens { get; set; }      // Prompt + system instructions
    public int OutputTokens { get; set; }     // JSON response
    public int? ImageTokens { get; set; }     // ~1290 per 1024x1024 image
    public decimal CostUsd { get; set; }      // Calculated cost
    public int LatencyMs { get; set; }        // Response time
}
```

### Cost Calculation

```csharp
// Gemini 1.5 Pro (per 1M tokens)
Input:  $1.25
Output: $5.00

// Gemini 1.5 Flash (per 1M tokens)
Input:  $0.075
Output: $0.30

// Example: Consultation scan
// Input: 2,500 tokens (prompt + 1290 image tokens)
// Output: 800 tokens
// Cost = (2500/1M × $1.25) + (800/1M × $5.00) = $0.007125
```

---

## 🔗 GCP Monitoring Integration

### Metrics Collected

| Metric | Source | Description |
|--------|--------|-------------|
| `prediction_count` | Cloud Monitoring | Total API requests |
| `token_count` | Cloud Monitoring | Tokens consumed |
| `prediction_latencies` | Cloud Monitoring | Response times |
| `error_count` | Cloud Monitoring | Failed requests |
| `quota/allocation/usage` | Cloud Monitoring | Quota usage |

### Setup Cloud Monitoring

```bash
# Enable required APIs
gcloud services enable monitoring.googleapis.com
gcloud services enable aiplatform.googleapis.com

# Create service account
gcloud iam service-accounts create medconnect-admin \
    --display-name="MedConnect Admin Dashboard"

# Grant permissions
gcloud projects add-iam-policy-binding $PROJECT_ID \
    --member="serviceAccount:medconnect-admin@$PROJECT_ID.iam.gserviceaccount.com" \
    --role="roles/monitoring.viewer"
```

---

## 💰 Pricing Reference (Vertex AI - Dec 2025)

| Model | Input (per 1M) | Output (per 1M) | Best For |
|-------|---------------|-----------------|----------|
| **Gemini 1.5 Pro** | $1.25 | $5.00 | Handwritten prescriptions |
| **Gemini 1.5 Flash** | $0.075 | $0.30 | Lab results, structured docs |
| **Gemini 2.0 Flash** | $0.10 | $0.40 | General purpose |

### Cost Optimization Tips

1. **Use Flash for lab results** - Structured data doesn't need Pro's reasoning
2. **Batch similar requests** - Reduce per-request overhead
3. **Cache common prompts** - Use Vertex AI context caching
4. **Monitor token usage** - Identify prompt optimization opportunities

---

## 🔐 Security

### Authentication

- JWT Bearer tokens for API access
- Admin-only policy enforcement
- Session timeout after inactivity

### Authorization Policies

```csharp
services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => 
        policy.RequireRole("Admin", "SuperAdmin"));
});
```

---

## 📦 Dependencies

| Package | Version | Purpose |
|---------|---------|---------|
| `MudBlazor` | 7.14.0 | UI Components |
| `Blazor-ApexCharts` | 3.6.0 | Charts & Visualizations |
| `Google.Cloud.Monitoring.V3` | 3.10.0 | GCP Metrics |
| `Google.GenAI` | 1.0.0 | Gemini SDK |
| `Npgsql.EntityFrameworkCore` | 8.0.10 | PostgreSQL |
| `QuestPDF` | 2024.10.2 | PDF Report Generation |
| `ClosedXML` | 0.104.1 | Excel Export |
| `Serilog.AspNetCore` | 8.0.2 | Logging |

---

## 🔔 Alert Configuration

### Budget Thresholds

Configure alert thresholds in the Settings page:

```json
{
  "MonthlyBudgetUsd": 500,
  "AlertThresholds": [50, 80, 90, 100],
  "DailySpikeThresholdMultiplier": 2.0,
  "ErrorRateThresholdPercent": 5.0
}
```

### Notification Channels

1. **Email**: Add recipient emails in Settings
2. **Slack**: Configure webhook URL for Slack notifications

### Alert Types

| Alert | Trigger | Severity |
|-------|---------|----------|
| Budget Threshold | Usage exceeds % of budget | Info → Critical |
| Cost Spike | Daily cost > 2x yesterday | Warning |
| High Error Rate | Error rate > 5% | Critical |
| Quota Exceeded | Doctor exceeds monthly limit | Warning |

---

## 🚢 Deployment

### Docker

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "MedConnect.Admin.dll"]
```

### Azure App Service

```bash
az webapp create --name medconnect-admin \
    --resource-group medconnect-rg \
    --plan medconnect-plan \
    --runtime "DOTNET|8.0"

az webapp config set --name medconnect-admin \
    --resource-group medconnect-rg \
    --https-only true
```

---

## 📄 License

Proprietary - All rights reserved.

---

## 🤝 Support

For technical support: admin@medconnect.app
