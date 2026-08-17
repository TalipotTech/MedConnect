# Suham.AI v2.0 - Implementation TODO & Next Steps

## ✅ Completed

### Backend Core
- [x] PRD Document (PRD-SuhamAI-v2.0.md)
- [x] MS SQL Server DbContext with all entities
- [x] MongoDB Context with prescription documents
- [x] Gemini OCR Service (Vertex AI integration)
- [x] Claude AI Service (Medicine info + Chatbot)
- [x] Prescription Controller with all endpoints
- [x] Program.cs with dependency injection
- [x] Project file with NuGet packages

### Database Schema
- [x] Users table
- [x] Providers table
- [x] Patients table
- [x] ProviderPatientLinks table
- [x] PrescriptionRefs table
- [x] AuditLogs table
- [x] MongoDB Prescriptions collection
- [x] MongoDB ChatSessions collection
- [x] MongoDB MedicineCache collection

---

## 📋 TODO - Backend

### Authentication & Authorization
- [ ] Create AuthController with endpoints:
  - [ ] POST /api/v1/auth/register
  - [ ] POST /api/v1/auth/login
  - [ ] POST /api/v1/auth/send-otp
  - [ ] POST /api/v1/auth/verify-otp
  - [ ] POST /api/v1/auth/refresh-token
- [ ] Implement JWT token service
- [ ] Implement OTP service (Twilio/MSG91)

### Provider Management
- [ ] Create ProviderController:
  - [ ] POST /api/v1/providers/register
  - [ ] PUT /api/v1/providers/profile
  - [ ] POST /api/v1/providers/upload-license
  - [ ] GET /api/v1/providers/dashboard
- [ ] License document upload to GCS
- [ ] Admin verification workflow

### Patient Management
- [ ] Create PatientController:
  - [ ] POST /api/v1/patients/profile
  - [ ] GET /api/v1/patients/prescriptions
  - [ ] PUT /api/v1/patients/health-profile

### Image Storage
- [ ] Implement Google Cloud Storage service
- [ ] Upload prescription images
- [ ] Generate signed URLs
- [ ] Thumbnail generation

### Notifications
- [ ] SMS integration (Twilio/MSG91)
- [ ] Push notification service (Firebase)
- [ ] WhatsApp Business API (future)

### Admin Dashboard
- [ ] Admin authentication
- [ ] Provider verification queue
- [ ] Analytics dashboard
- [ ] Usage monitoring

---

## 📋 TODO - Flutter App

### Provider App Screens
- [ ] Splash & Onboarding
- [ ] Registration flow
  - [ ] Business details form
  - [ ] License upload
  - [ ] OTP verification
  - [ ] Pending approval screen
- [ ] Dashboard
  - [ ] Today's scans
  - [ ] Recent patients
  - [ ] Quick actions
- [ ] Scan Prescription
  - [ ] Camera capture
  - [ ] Image preview
  - [ ] Processing animation
  - [ ] Results display
- [ ] Prescription Details
  - [ ] Patient info
  - [ ] Medication list
  - [ ] Medicine info cards
  - [ ] AI Chatbot widget
  - [ ] Share button
- [ ] Patient Search
  - [ ] Phone number input
  - [ ] Search results
  - [ ] Create new patient
- [ ] Scan History
  - [ ] List view
  - [ ] Filter by date
  - [ ] Search

### Patient App Screens
- [ ] Registration (simplified)
- [ ] Home Dashboard
- [ ] Scan Prescription
- [ ] My Prescriptions
- [ ] Prescription Details
- [ ] Medicine Info
- [ ] Profile & Settings

### Shared Components
- [ ] Custom camera widget
- [ ] Loading indicators
- [ ] Error handling
- [ ] Offline mode
- [ ] Push notifications

---

## 📋 TODO - Website (suhamai.com)

- [ ] Deploy React website to Vercel
- [ ] Configure DNS for suhamai.com
- [ ] Add Provider registration CTA
- [ ] Add Patient app download section
- [ ] SEO optimization
- [ ] Blog section (future)

---

## 🔧 Configuration Required

### Environment Variables

```bash
# GCP
GCP_PROJECT_ID=your-project-id
GOOGLE_APPLICATION_CREDENTIALS=/path/to/service-account.json

# Database
SQL_CONNECTION_STRING=Server=...;Database=SuhamaiDb;...
MONGODB_URI=mongodb+srv://...

# AI APIs
CLAUDE_API_KEY=sk-ant-...

# JWT
JWT_SECRET_KEY=your-256-bit-secret-key

# SMS (choose one)
TWILIO_ACCOUNT_SID=...
TWILIO_AUTH_TOKEN=...
TWILIO_FROM_NUMBER=...

# Or MSG91
MSG91_AUTH_KEY=...
MSG91_SENDER_ID=...
```

### GCP Setup

```bash
# Enable APIs
gcloud services enable aiplatform.googleapis.com
gcloud services enable storage.googleapis.com
gcloud services enable sqladmin.googleapis.com

# Create Storage Bucket
gsutil mb -l asia-south1 gs://suhamai-prescriptions

# Grant permissions
gcloud projects add-iam-policy-binding $PROJECT_ID \
    --member="serviceAccount:$SERVICE_ACCOUNT" \
    --role="roles/aiplatform.user"
```

### Azure SQL (Alternative to GCP)

```bash
# Create SQL Server
az sql server create \
    --name suhamai-sql \
    --resource-group suhamai-rg \
    --location centralindia \
    --admin-user suhamiadmin \
    --admin-password <password>

# Create Database
az sql db create \
    --name SuhamaiDb \
    --server suhamai-sql \
    --resource-group suhamai-rg \
    --service-objective Basic
```

---

## 💰 Monthly Cost Estimate (Updated)

| Service | Usage | Cost |
|---------|-------|------|
| **AI Services** | | |
| Gemini 2.5 Flash | 50K scans | ~$50 |
| Gemini 2.5 Pro | 5K fallback | ~$40 |
| Claude Sonnet | 50K med info | ~$200 |
| Claude Haiku | 100K chat | ~$50 |
| **Infrastructure** | | |
| GCP App Engine | Flex instance | ~$50 |
| Azure SQL Basic | 2GB | ~$5 |
| MongoDB Atlas M10 | Shared | ~$60 |
| GCS Storage | 50GB | ~$1 |
| **Communications** | | |
| Twilio SMS | 10K SMS | ~$75 |
| Firebase (Push) | Free tier | $0 |
| **Total** | | **~$530/month** |

---

## 🚀 Deployment Checklist

### Backend Deployment
- [ ] Update appsettings.Production.json
- [ ] Set environment variables in GCP
- [ ] Run database migrations
- [ ] Deploy to App Engine
- [ ] Test all endpoints
- [ ] Set up monitoring

### Flutter App Deployment
- [ ] Update API base URL
- [ ] Build release APK/Bundle
- [ ] Test on multiple devices
- [ ] Create Play Store listing
- [ ] Upload to Play Console
- [ ] Submit for review

### Website Deployment
- [ ] Build production bundle
- [ ] Deploy to Vercel
- [ ] Configure custom domain
- [ ] Test SEO tags
- [ ] Set up analytics

---

## 📞 API Keys Required

| Service | Purpose | Get From |
|---------|---------|----------|
| Claude API | Medicine info, Chat | https://console.anthropic.com |
| GCP Service Account | Vertex AI, Storage | GCP Console |
| Twilio | SMS OTP | https://twilio.com |
| Firebase | Push Notifications | Firebase Console |

---

## 📚 Documentation Links

- [Vertex AI Gemini](https://cloud.google.com/vertex-ai/docs/generative-ai/model-reference/gemini)
- [Anthropic Claude API](https://docs.anthropic.com/claude/reference/getting-started-with-the-api)
- [MongoDB .NET Driver](https://www.mongodb.com/docs/drivers/csharp/current/)
- [EF Core SQL Server](https://learn.microsoft.com/en-us/ef/core/providers/sql-server/)

---

*Last Updated: December 2025*
