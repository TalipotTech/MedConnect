# Suham.AI Deployment Guide

## 🚀 Overview

This guide covers deploying **Suham.AI** (formerly MedConnect) to:
- Google Cloud Platform (GCP)
- Google Play Store

---

## 📱 Play Store Deployment

### Prerequisites

1. **Google Play Console Account**
   - Create account at https://play.google.com/console
   - Pay one-time registration fee ($25 USD)

2. **App Signing Key**
   - Generate release signing key
   - Keep secure backup of keystore file

### Step 1: Generate Signing Key

```powershell
# Create keystore directory
New-Item -ItemType Directory -Path "android\app\keystore" -Force

# Generate release keystore
keytool -genkey -v -keystore android\app\keystore\suhamai-release.keystore `
  -alias suhamai-key-alias `
  -keyalg RSA -keysize 2048 -validity 10000 `
  -storepass <YOUR_KEYSTORE_PASSWORD> `
  -keypass <YOUR_KEY_PASSWORD>
```

**Important**: Store these credentials securely!

### Step 2: Configure Signing in Android

Create `android/key.properties`:

```properties
storePassword=<YOUR_KEYSTORE_PASSWORD>
keyPassword=<YOUR_KEY_PASSWORD>
keyAlias=suhamai-key-alias
storeFile=keystore/suhamai-release.keystore
```

Update `android/app/build.gradle.kts`:

```kotlin
// Add before android block
val keystorePropertiesFile = rootProject.file("key.properties")
val keystoreProperties = Properties()
if (keystorePropertiesFile.exists()) {
    keystoreProperties.load(FileInputStream(keystorePropertiesFile))
}

android {
    // ... existing config
    
    signingConfigs {
        create("release") {
            keyAlias = keystoreProperties["keyAlias"] as String
            keyPassword = keystoreProperties["keyPassword"] as String
            storeFile = file(keystoreProperties["storeFile"] as String)
            storePassword = keystoreProperties["storePassword"] as String
        }
    }
    
    buildTypes {
        release {
            signingConfig = signingConfigs.getByName("release")
            // Enable code shrinking, obfuscation, and optimization
            isMinifyEnabled = true
            isShrinkResources = true
            proguardFiles(
                getDefaultProguardFile("proguard-android-optimize.txt"),
                "proguard-rules.pro"
            )
        }
    }
}
```

### Step 3: Build Release APK/AAB

```powershell
# Navigate to Flutter app directory
cd medconnect_app

# Clean previous builds
flutter clean

# Get dependencies
flutter pub get

# Build Android App Bundle (AAB) - Recommended for Play Store
flutter build appbundle --release

# Output: build/app/outputs/bundle/release/app-release.aab

# Or build APK (for testing)
flutter build apk --release --split-per-abi

# Outputs:
# - build/app/outputs/flutter-apk/app-armeabi-v7a-release.apk
# - build/app/outputs/flutter-apk/app-arm64-v8a-release.apk
# - build/app/outputs/flutter-apk/app-x86_64-release.apk
```

### Step 4: Prepare Play Store Listing

**Required Assets:**

1. **App Icon** (already set)
   - High-res icon: 512×512 PNG
   - Location: `IconsWithPerson/Suham.AI-Brand-Assets/suhamai-logos/png/android-playstore-512.png`

2. **Screenshots** (create 2-8 screenshots)
   - Phone: 1080×1920 or 1080×2340
   - 7-inch tablet: 1200×1920
   - 10-inch tablet: 1600×2560

3. **Feature Graphic**
   - Size: 1024×500 PNG
   - Can create using logo: `logo-horizontal-1440x360.png`

4. **App Details**
   ```
   App Name: Suham.AI
   Short Description: AI-Powered Healthcare Platform. I'm Cured. I'm OK.
   Full Description: (See below)
   Category: Medical
   Content Rating: Everyone
   Privacy Policy URL: <YOUR_PRIVACY_POLICY_URL>
   ```

**Full Description Template:**
```
Suham.AI - AI-Powered Healthcare Platform

मैं ठीक हूं (Main Theek Hoon) - "I'm Cured. I'm OK."

Transform your healthcare practice with Suham.AI, the next-generation AI-powered healthcare platform designed for modern medical professionals.

🏥 KEY FEATURES:

✓ AI-Powered Consultations - Smart medical record management
✓ Intelligent OCR - Extract medical information from documents
✓ Patient Management - Comprehensive patient tracking
✓ Secure & Compliant - HIPAA-compliant data security
✓ Real-time Collaboration - Connect with healthcare teams
✓ Advanced Analytics - Data-driven insights

🎯 PERFECT FOR:

• Doctors and Medical Practitioners
• Healthcare Clinics
• Medical Students
• Healthcare Administrators

🔐 SECURITY & PRIVACY:

Your patients' data is protected with enterprise-grade security and encryption. Suham.AI is built with healthcare compliance standards in mind.

🌟 WHY SUHAM.AI?

Suham (सुहम) means "I'm cured" or "I'm well" in Sanskrit/Hindi - reflecting our mission to empower healthcare providers with AI tools that improve patient outcomes.

📱 GET STARTED TODAY!

Download Suham.AI and experience the future of healthcare management.

---

Support: support@suhamai.com
Website: https://suhamai.com
```

### Step 5: Upload to Play Console

1. **Create App in Play Console**
   - Go to https://play.google.com/console
   - Click "Create app"
   - Enter app details:
     - App name: Suham.AI
     - Default language: English
     - App type: App
     - Category: Medical

2. **Set Up App Content**
   - Privacy Policy URL
   - Target audience and content
   - News app status
   - COVID-19 contact tracing or status app
   - Data safety form

3. **Upload Release**
   - Production → Create new release
   - Upload `app-release.aab`
   - Add release notes
   - Review and rollout

4. **Complete Store Listing**
   - Upload all graphics and screenshots
   - Fill in all required fields
   - Submit for review

### Step 6: Internal Testing (Optional but Recommended)

Before production release:

```
1. Create internal testing track
2. Add test users (up to 100)
3. Upload AAB to internal testing
4. Share test link with team
5. Gather feedback
6. Fix issues
7. Promote to production
```

---

## ☁️ GCP Deployment

### Architecture

**Suham.AI Cloud Infrastructure:**
- Backend API: Cloud Run (containerized .NET API)
- Database: Cloud SQL (PostgreSQL)
- NoSQL: MongoDB (via MongoDB Atlas)
- AI Services: Vertex AI + Gemini
- Storage: Cloud Storage
- Frontend: Firebase Hosting (Flutter Web)

### Prerequisites

1. **GCP Account with billing enabled**
2. **gcloud CLI installed**
3. **Docker installed**
4. **GCP Project setup**

### Step 1: Initialize GCP Project

```powershell
# Authenticate
gcloud auth login
gcloud auth application-default login

# Set project
$PROJECT_ID = "suhamai-production"
gcloud config set project $PROJECT_ID

# Enable required APIs
gcloud services enable `
  run.googleapis.com `
  sqladmin.googleapis.com `
  storage.googleapis.com `
  aiplatform.googleapis.com `
  cloudbuild.googleapis.com `
  artifactregistry.googleapis.com
```

### Step 2: Deploy Backend API to Cloud Run

#### 2.1 Prepare Docker Configuration

Update `MedConnect.API/Dockerfile`:

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["MedConnect.API.csproj", "./"]
RUN dotnet restore "MedConnect.API.csproj"
COPY . .
RUN dotnet build "MedConnect.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "MedConnect.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "MedConnect.API.dll"]
```

#### 2.2 Build and Deploy

```powershell
# Navigate to API directory
cd MedConnect.API

# Build and deploy to Cloud Run
gcloud run deploy suhamai-api `
  --source . `
  --platform managed `
  --region us-central1 `
  --allow-unauthenticated `
  --memory 2Gi `
  --cpu 2 `
  --min-instances 1 `
  --max-instances 10 `
  --set-env-vars "ASPNETCORE_ENVIRONMENT=Production" `
  --service-account suhamai-api@$PROJECT_ID.iam.gserviceaccount.com

# Get API URL
$API_URL = gcloud run services describe suhamai-api --region us-central1 --format 'value(status.url)'
Write-Host "API deployed at: $API_URL"
```

### Step 3: Configure Cloud SQL

```powershell
# Create Cloud SQL instance
gcloud sql instances create suhamai-db `
  --database-version=POSTGRES_15 `
  --tier=db-f1-micro `
  --region=us-central1 `
  --root-password=<STRONG_PASSWORD> `
  --storage-type=SSD `
  --storage-size=10GB `
  --backup-start-time=03:00

# Create database
gcloud sql databases create medconnect `
  --instance=suhamai-db

# Create user
gcloud sql users create suhamai_user `
  --instance=suhamai-db `
  --password=<USER_PASSWORD>

# Get connection name
$DB_CONNECTION = gcloud sql instances describe suhamai-db --format='value(connectionName)'
Write-Host "Cloud SQL Connection: $DB_CONNECTION"

# Update Cloud Run to connect to Cloud SQL
gcloud run services update suhamai-api `
  --region us-central1 `
  --add-cloudsql-instances $DB_CONNECTION `
  --set-env-vars "ConnectionStrings__DefaultConnection=Host=/cloudsql/$DB_CONNECTION;Database=medconnect;Username=suhamai_user;Password=<USER_PASSWORD>"
```

### Step 4: Deploy Flutter Web to Firebase

#### 4.1 Install Firebase CLI

```powershell
npm install -g firebase-tools
firebase login
```

#### 4.2 Initialize Firebase

```powershell
cd medconnect_app

# Initialize Firebase
firebase init hosting

# Select options:
# - Use existing project or create new
# - Public directory: build/web
# - Single-page app: Yes
# - GitHub auto-deploy: Optional
```

#### 4.3 Update Firebase Configuration

Create/update `firebase.json`:

```json
{
  "hosting": {
    "public": "build/web",
    "ignore": [
      "firebase.json",
      "**/.*",
      "**/node_modules/**"
    ],
    "rewrites": [
      {
        "source": "**",
        "destination": "/index.html"
      }
    ],
    "headers": [
      {
        "source": "**",
        "headers": [
          {
            "key": "Cache-Control",
            "value": "no-cache, no-store, must-revalidate"
          }
        ]
      },
      {
        "source": "**/*.@(jpg|jpeg|gif|png|svg|webp|js|css|woff|woff2)",
        "headers": [
          {
            "key": "Cache-Control",
            "value": "max-age=31536000"
          }
        ]
      }
    ]
  }
}
```

#### 4.4 Build and Deploy

```powershell
# Build Flutter web
flutter build web --release --web-renderer html

# Update index.html with API URL
$indexPath = "build\web\index.html"
(Get-Content $indexPath) -replace 'http://localhost:5000', $API_URL | Set-Content $indexPath

# Deploy to Firebase
firebase deploy --only hosting

# Get hosting URL
$WEB_URL = firebase hosting:channel:list --json | ConvertFrom-Json | Select-Object -ExpandProperty url
Write-Host "Web app deployed at: $WEB_URL"
```

### Step 5: Configure Environment Variables

Create `.env.production` for API:

```bash
# Database
ConnectionStrings__DefaultConnection=Host=/cloudsql/<CONNECTION_NAME>;Database=medconnect;Username=suhamai_user;Password=<PASSWORD>
ConnectionStrings__MongoDb=mongodb+srv://<USERNAME>:<PASSWORD>@<CLUSTER>.mongodb.net/medconnect?retryWrites=true&w=majority

# GCP
GCP__ProjectId=suhamai-production
GCP__Location=us-central1
GCP__ServiceAccountKeyPath=/secrets/service-account.json

# Vertex AI
VertexAI__ModelId=gemini-2.5-flash
VertexAI__Location=us-central1

# Storage
CloudStorage__BucketName=suhamai-uploads
CloudStorage__PublicUrl=https://storage.googleapis.com/suhamai-uploads

# App Settings
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://+:8080
AllowedHosts=*
CorsOrigins=https://<YOUR_FIREBASE_DOMAIN>.web.app,https://suhamai.com
```

### Step 6: Set Up CI/CD (Optional)

#### GitHub Actions Workflow

Create `.github/workflows/deploy-gcp.yml`:

```yaml
name: Deploy to GCP

on:
  push:
    branches: [main]

jobs:
  deploy-api:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      
      - name: Setup gcloud
        uses: google-github-actions/setup-gcloud@v1
        with:
          service_account_key: ${{ secrets.GCP_SA_KEY }}
          project_id: ${{ secrets.GCP_PROJECT_ID }}
      
      - name: Deploy to Cloud Run
        run: |
          cd MedConnect.API
          gcloud run deploy suhamai-api \
            --source . \
            --region us-central1 \
            --platform managed

  deploy-web:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      
      - name: Setup Flutter
        uses: subosito/flutter-action@v2
        with:
          flutter-version: '3.16.0'
      
      - name: Build Flutter Web
        run: |
          cd medconnect_app
          flutter pub get
          flutter build web --release
      
      - name: Deploy to Firebase
        uses: FirebaseExtended/action-hosting-deploy@v0
        with:
          repoToken: '${{ secrets.GITHUB_TOKEN }}'
          firebaseServiceAccount: '${{ secrets.FIREBASE_SERVICE_ACCOUNT }}'
          channelId: live
          projectId: ${{ secrets.FIREBASE_PROJECT_ID }}
```

### Step 7: Configure Custom Domain (Optional)

#### For Firebase Hosting

```powershell
# Add custom domain
firebase hosting:channel:deploy production `
  --site suhamai `
  --expires 30d

# Follow instructions to verify domain ownership
# Update DNS records as instructed
```

#### For Cloud Run

```powershell
# Map custom domain
gcloud beta run domain-mappings create `
  --service suhamai-api `
  --domain api.suhamai.com `
  --region us-central1

# Configure DNS
# Add A and AAAA records as shown in output
```

---

## 🔒 Security Checklist

### Before Production Deployment

- [ ] Update all default passwords
- [ ] Enable Cloud SQL SSL/TLS
- [ ] Configure VPC for Cloud SQL
- [ ] Set up Cloud Armor for DDoS protection
- [ ] Enable Cloud Audit Logs
- [ ] Configure Identity-Aware Proxy (IAP)
- [ ] Set up Secret Manager for sensitive data
- [ ] Enable automatic backups
- [ ] Configure monitoring and alerting
- [ ] Review and restrict IAM permissions
- [ ] Enable CORS only for known domains
- [ ] Implement rate limiting
- [ ] Add API authentication (JWT)
- [ ] Scan for vulnerabilities
- [ ] Review HIPAA compliance requirements

---

## 📊 Monitoring & Maintenance

### Cloud Monitoring

```powershell
# Set up monitoring
gcloud monitoring dashboards create --config-from-file=monitoring-dashboard.json

# Create alert policies
gcloud alpha monitoring policies create \
  --notification-channels=<CHANNEL_ID> \
  --display-name="API High Error Rate" \
  --condition-display-name="Error rate > 5%" \
  --condition-threshold-value=0.05
```

### Log Analysis

```powershell
# View Cloud Run logs
gcloud run logs read suhamai-api --region us-central1 --limit 50

# View Cloud SQL logs
gcloud sql operations list --instance suhamai-db

# Export logs to BigQuery for analysis
gcloud logging sinks create suhamai-logs \
  bigquery.googleapis.com/projects/$PROJECT_ID/datasets/logs \
  --log-filter='resource.type="cloud_run_revision"'
```

---

## 💰 Cost Optimization

### Estimated Monthly Costs

- **Cloud Run**: ~$10-50 (based on usage)
- **Cloud SQL**: ~$10-25 (db-f1-micro)
- **Firebase Hosting**: Free (Spark plan) or $25 (Blaze plan)
- **Cloud Storage**: ~$1-5
- **Vertex AI**: Pay per use (~$0.001 per request)

**Total**: ~$50-150/month for moderate usage

### Cost Saving Tips

1. Use Cloud Run min-instances=0 for dev environments
2. Set up Cloud SQL automated backups (cheaper than manual)
3. Use Cloud CDN for static assets
4. Implement request caching
5. Monitor and set budget alerts

---

## 🆘 Troubleshooting

### Common Issues

**Issue**: Cloud Run deployment fails
```powershell
# Check logs
gcloud run services logs read suhamai-api --region us-central1

# Verify Docker build locally
docker build -t suhamai-api .
docker run -p 8080:8080 suhamai-api
```

**Issue**: Cannot connect to Cloud SQL
```powershell
# Test connection with Cloud SQL Proxy
./cloud_sql_proxy -instances=<CONNECTION_NAME>=tcp:5432

# Verify IAM permissions
gcloud projects get-iam-policy $PROJECT_ID
```

**Issue**: Flutter web build errors
```powershell
# Clean and rebuild
flutter clean
flutter pub get
flutter pub upgrade
flutter build web --release
```

---

## 📚 Additional Resources

- [Cloud Run Documentation](https://cloud.google.com/run/docs)
- [Firebase Hosting Guide](https://firebase.google.com/docs/hosting)
- [Play Console Help](https://support.google.com/googleplay/android-developer)
- [Flutter Deployment Guide](https://docs.flutter.dev/deployment)
- [GCP Best Practices](https://cloud.google.com/architecture/framework)

---

## ✅ Deployment Checklist

### Pre-Deployment

- [ ] All tests passing
- [ ] Code reviewed and merged
- [ ] Environment variables configured
- [ ] Database migrations ready
- [ ] Backups configured
- [ ] Monitoring setup
- [ ] Security audit completed

### Play Store

- [ ] Release build successful
- [ ] App signed with production key
- [ ] All store assets prepared
- [ ] Privacy policy published
- [ ] Terms of service published
- [ ] Store listing completed
- [ ] Internal testing passed

### GCP

- [ ] API deployed to Cloud Run
- [ ] Database migrated to Cloud SQL
- [ ] Flutter web deployed to Firebase
- [ ] Custom domains configured
- [ ] SSL certificates installed
- [ ] CORS configured
- [ ] Monitoring enabled
- [ ] Backup jobs scheduled

---

**Last Updated**: December 18, 2025
**Version**: 1.0.0
**App**: Suham.AI - AI-Powered Healthcare Platform
