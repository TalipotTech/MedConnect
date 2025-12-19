# Suham.AI - Complete Deployment Guide

## 📋 Table of Contents
1. [Prerequisites](#prerequisites)
2. [Backend Deployment (GCP App Engine)](#backend-deployment)
3. [Frontend Deployment (Play Store)](#frontend-deployment)
4. [Post-Deployment Configuration](#post-deployment)
5. [Monitoring & Maintenance](#monitoring)

---

## 🔧 Prerequisites <a name="prerequisites"></a>

### Required Tools
```bash
# Install Google Cloud SDK
curl https://sdk.cloud.google.com | bash
exec -l $SHELL
gcloud init

# Install .NET SDK 8.0
# Ubuntu/Debian
wget https://packages.microsoft.com/config/ubuntu/22.04/packages-microsoft-prod.deb -O packages-microsoft-prod.deb
sudo dpkg -i packages-microsoft-prod.deb
sudo apt-get update && sudo apt-get install -y dotnet-sdk-8.0

# Install Flutter
git clone https://github.com/flutter/flutter.git -b stable
export PATH="$PATH:`pwd`/flutter/bin"
flutter doctor
```

### GCP Requirements
- GCP Project with billing enabled
- PostgreSQL instance (Cloud SQL) - Already existing
- Gemini API key from Google AI Studio
- Service account with required permissions

---

## 🚀 Backend Deployment (GCP App Engine) <a name="backend-deployment"></a>

### Step 1: Configure Your Project

```bash
# Set your project ID
export PROJECT_ID="your-gcp-project-id"
export REGION="asia-south1"

# Login and set project
gcloud auth login
gcloud config set project $PROJECT_ID
```

### Step 2: Enable Required APIs

```bash
gcloud services enable appengine.googleapis.com
gcloud services enable sqladmin.googleapis.com
gcloud services enable secretmanager.googleapis.com
gcloud services enable cloudbuild.googleapis.com
```

### Step 3: Create App Engine Application

```bash
# Create App Engine app (one-time setup)
gcloud app create --region=$REGION
```

### Step 4: Configure Database Connection

```bash
# Get your Cloud SQL connection name
gcloud sql instances describe YOUR_DB_INSTANCE --format="value(connectionName)"
# Output: your-project:asia-south1:your-db-instance

# Create the database
gcloud sql databases create suhamai --instance=YOUR_DB_INSTANCE

# Create user
gcloud sql users create suhamai_user \
    --instance=YOUR_DB_INSTANCE \
    --password=YOUR_SECURE_PASSWORD
```

### Step 5: Set Up Secrets

```bash
# Store database password
echo -n "YOUR_DB_PASSWORD" | gcloud secrets create suhamai-db-password --data-file=-

# Store Gemini API key
echo -n "YOUR_GEMINI_API_KEY" | gcloud secrets create suhamai-gemini-key --data-file=-
```

### Step 6: Update app.yaml

Edit `backend/app.yaml` with your configuration:

```yaml
runtime: aspnetcore
env: flex

resources:
  cpu: 1
  memory_gb: 0.5
  disk_size_gb: 10

automatic_scaling:
  min_num_instances: 1
  max_num_instances: 2
  cpu_utilization:
    target_utilization: 0.8

env_variables:
  ASPNETCORE_ENVIRONMENT: "Production"
  ConnectionStrings__PostgreSQL: "Host=/cloudsql/YOUR_CONNECTION_NAME;Database=suhamai;Username=suhamai_user;Password=YOUR_PASSWORD"
  GEMINI_API_KEY: "YOUR_GEMINI_API_KEY"
  GeminiAI__Location: "asia-south1"

beta_settings:
  cloud_sql_instances: YOUR_CONNECTION_NAME

liveness_check:
  path: "/health"
  check_interval_sec: 30

readiness_check:
  path: "/health/ready"
  check_interval_sec: 5
```

### Step 7: Deploy

```bash
cd backend

# Restore and publish
dotnet restore
dotnet publish -c Release -o ./publish

# Deploy to App Engine
gcloud app deploy app.yaml --quiet

# Get the URL
gcloud app browse
```

### Step 8: Run Database Migration

```bash
# Connect to Cloud SQL and run migration
gcloud sql connect YOUR_DB_INSTANCE --user=suhamai_user --database=suhamai

# Then paste the contents of Migrations/001_InitialCreate.sql
```

### Verify Deployment

```bash
# Check app status
gcloud app describe

# View logs
gcloud app logs tail -s default

# Test endpoints
curl https://YOUR_PROJECT_ID.el.r.appspot.com/health
curl https://YOUR_PROJECT_ID.el.r.appspot.com/swagger
```

---

## 📱 Frontend Deployment (Play Store) <a name="frontend-deployment"></a>

### Step 1: Update API URL

Edit `flutter/lib/services/api_service.dart`:

```dart
static const String baseUrl = 'https://YOUR_PROJECT_ID.el.r.appspot.com';
```

### Step 2: Create Keystore for Signing

```bash
cd flutter/android

# Generate upload keystore
keytool -genkey -v -keystore upload-keystore.jks \
    -storetype JKS \
    -keyalg RSA \
    -keysize 2048 \
    -validity 10000 \
    -alias upload

# Create key.properties file
cat > key.properties << EOF
storePassword=YOUR_STORE_PASSWORD
keyPassword=YOUR_KEY_PASSWORD
keyAlias=upload
storeFile=../upload-keystore.jks
EOF
```

### Step 3: Add App Icons

```bash
cd flutter

# Copy the Suham.AI icon
cp ../suhamai-logos/png/android-playstore-512.png assets/icons/suhamai-icon.png

# Generate launcher icons
flutter pub get
flutter pub run flutter_launcher_icons
```

### Step 4: Build Release APK/Bundle

```bash
cd flutter

# Clean and get dependencies
flutter clean
flutter pub get

# Build App Bundle (recommended for Play Store)
flutter build appbundle --release

# Or build APK
flutter build apk --release --split-per-abi

# Output locations:
# Bundle: build/app/outputs/bundle/release/app-release.aab
# APK: build/app/outputs/flutter-apk/app-arm64-v8a-release.apk
```

### Step 5: Create Play Store Listing

1. Go to [Google Play Console](https://play.google.com/console)
2. Create new app
3. Fill in app details:

**App Details:**
```
App name: Suham.AI
Short description: AI-powered prescription scanner - I'm Cured!
Full description: 
Suham.AI is your personal healthcare companion powered by artificial intelligence. 
Scan your prescriptions instantly and get organized medication details.

Features:
• AI-powered prescription scanning
• Instant medication extraction
• Scan history management
• Works with handwritten prescriptions
• Secure and private

"Suham" means "I'm Cured" - because your health matters!
```

**Store Listing Assets:**
- App icon: 512×512 PNG
- Feature graphic: 1024×500 PNG
- Screenshots: At least 2 phone screenshots

### Step 6: Upload and Release

1. Go to **Production** → **Create new release**
2. Upload the `.aab` file
3. Add release notes:
   ```
   Version 1.0.0
   - Initial release
   - AI-powered prescription scanning
   - Medication extraction and organization
   - Scan history
   ```
4. Submit for review

### Step 7: Set Up App Signing

1. Go to **Setup** → **App signing**
2. Use Google Play App Signing (recommended)
3. Upload your upload key certificate

---

## ⚙️ Post-Deployment Configuration <a name="post-deployment"></a>

### Configure Custom Domain (Optional)

```bash
# Map custom domain
gcloud app domain-mappings create api.suham.ai

# Add DNS records as instructed
```

### Set Up SSL/HTTPS

App Engine provides automatic SSL. For custom domains:

```bash
# Verify domain ownership first
gcloud domains verify api.suham.ai

# Create SSL certificate
gcloud app domain-mappings update api.suham.ai --certificate-id=YOUR_CERT_ID
```

### Configure Firebase (Optional, for Push Notifications)

```bash
# Add Firebase to Flutter app
flutter pub add firebase_core firebase_messaging

# Configure in Android
# Add google-services.json to android/app/
```

---

## 📊 Monitoring & Maintenance <a name="monitoring"></a>

### View Logs

```bash
# Real-time logs
gcloud app logs tail -s default

# Historical logs
gcloud logging read "resource.type=gae_app" --limit=100
```

### Monitor Costs

```bash
# View App Engine usage
gcloud app instances list

# Check billing
gcloud billing accounts list
```

### Scale Configuration

```bash
# Minimum configuration (cost-optimized)
# In app.yaml:
automatic_scaling:
  min_num_instances: 1
  max_num_instances: 2

# For zero-cost when idle (but slower cold starts)
automatic_scaling:
  min_num_instances: 0
  max_num_instances: 2
```

### Update Deployment

```bash
# Deploy new version
cd backend
dotnet publish -c Release -o ./publish
gcloud app deploy --quiet

# Rollback if needed
gcloud app versions list
gcloud app services set-traffic default --splits=PREVIOUS_VERSION=1
```

---

## 💰 Cost Estimation (Minimum Configuration)

| Service | Estimated Monthly Cost |
|---------|----------------------|
| App Engine (Flex, 1 instance) | ~$30-50 |
| Cloud SQL (db-f1-micro) | ~$10-15 |
| Cloud Storage | ~$1-5 |
| Gemini API (1000 scans/month) | ~$5-10 |
| **Total** | **~$50-80/month** |

### Cost Optimization Tips

1. **Use App Engine Standard** instead of Flex (if possible)
2. **Set min_instances to 0** for dev environments
3. **Use Gemini Flash** instead of Pro (94% cheaper)
4. **Enable budget alerts** in GCP Console

---

## 🆘 Troubleshooting

### Backend Issues

```bash
# Check deployment status
gcloud app versions list

# View detailed logs
gcloud app logs read --service=default --limit=50

# SSH into instance (Flex only)
gcloud app instances ssh INSTANCE_ID --service=default --version=VERSION
```

### Database Connection Issues

```bash
# Test Cloud SQL connection
gcloud sql connect YOUR_INSTANCE --user=suhamai_user

# Check if Cloud SQL Admin API is enabled
gcloud services list --enabled | grep sqladmin
```

### Flutter Build Issues

```bash
# Clean build
flutter clean
flutter pub get
flutter build appbundle --release

# Check for issues
flutter doctor -v
```

---

## 📞 Support

- **GCP Documentation**: https://cloud.google.com/appengine/docs
- **Flutter Deployment**: https://docs.flutter.dev/deployment/android
- **Play Console Help**: https://support.google.com/googleplay/android-developer

---

## ✅ Deployment Checklist

### Backend
- [ ] GCP project created and configured
- [ ] APIs enabled (App Engine, Cloud SQL, Secret Manager)
- [ ] Database created and migrated
- [ ] Secrets configured
- [ ] app.yaml updated with correct values
- [ ] Deployed and health check passing
- [ ] Swagger UI accessible

### Frontend
- [ ] API URL updated in code
- [ ] Keystore created
- [ ] App icons added
- [ ] Release build generated
- [ ] Play Store listing created
- [ ] App bundle uploaded
- [ ] Submitted for review

---

**Congratulations! Your Suham.AI app is now deployed! 🎉**

*"सुहम.AI - I'm Cured. I'm OK."*
