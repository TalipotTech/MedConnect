# ============================================
# Suham.AI - Quick Start Deployment Commands
# ============================================
# Copy and paste these commands step by step

# ============================================
# PART 1: BACKEND DEPLOYMENT (App Engine)
# ============================================

# 1. Set your project ID (CHANGE THIS!)
export PROJECT_ID="your-project-id"
export REGION="asia-south1"
export DB_INSTANCE="your-db-instance-name"

# 2. Configure gcloud
gcloud config set project $PROJECT_ID

# 3. Enable APIs
gcloud services enable appengine.googleapis.com sqladmin.googleapis.com secretmanager.googleapis.com cloudbuild.googleapis.com

# 4. Create App Engine app (skip if already exists)
gcloud app create --region=$REGION

# 5. Get your database connection name
gcloud sql instances describe $DB_INSTANCE --format="value(connectionName)"
# SAVE THIS OUTPUT - you'll need it for app.yaml

# 6. Create database and user
gcloud sql databases create suhamai --instance=$DB_INSTANCE
gcloud sql users create suhamai_user --instance=$DB_INSTANCE --password="YOUR_SECURE_PASSWORD"

# 7. Navigate to backend directory
cd backend

# 8. Edit app.yaml with your values:
# - Replace YOUR_CONNECTION_NAME with the connection name from step 5
# - Replace YOUR_PASSWORD with your database password
# - Replace YOUR_GEMINI_API_KEY with your Gemini API key

# 9. Build and deploy
dotnet restore
dotnet publish -c Release -o ./publish
gcloud app deploy app.yaml --quiet

# 10. Test the deployment
curl https://$PROJECT_ID.el.r.appspot.com/health
curl https://$PROJECT_ID.el.r.appspot.com/swagger

# ============================================
# PART 2: FLUTTER APP BUILD (Play Store)
# ============================================

# 1. Navigate to flutter directory
cd ../flutter

# 2. Update API URL in lib/services/api_service.dart
# Change: static const String baseUrl = 'https://YOUR_PROJECT_ID.el.r.appspot.com'
# To your actual project URL

# 3. Create signing key (first time only)
cd android
keytool -genkey -v -keystore upload-keystore.jks -keyalg RSA -keysize 2048 -validity 10000 -alias upload

# 4. Create key.properties file
cat > key.properties << EOF
storePassword=YOUR_KEYSTORE_PASSWORD
keyPassword=YOUR_KEY_PASSWORD
keyAlias=upload
storeFile=upload-keystore.jks
EOF

# 5. Go back to flutter root
cd ..

# 6. Copy app icons
mkdir -p assets/icons
cp ../suhamai-logos/png/android-playstore-512.png assets/icons/suhamai-icon.png

# 7. Build release
flutter clean
flutter pub get
flutter build appbundle --release

# 8. Your app bundle is ready at:
# build/app/outputs/bundle/release/app-release.aab

# ============================================
# PART 3: UPLOAD TO PLAY STORE
# ============================================

# 1. Go to https://play.google.com/console
# 2. Create new app
# 3. Fill in store listing details
# 4. Upload the .aab file
# 5. Submit for review

# ============================================
# USEFUL COMMANDS
# ============================================

# View backend logs
gcloud app logs tail -s default

# Check deployment status
gcloud app describe

# Rollback to previous version
gcloud app versions list
gcloud app services set-traffic default --splits=PREVIOUS_VERSION=1

# Test APK on device
flutter build apk --release
adb install build/app/outputs/flutter-apk/app-release.apk

# ============================================
# COST MONITORING
# ============================================

# List running instances
gcloud app instances list

# Check App Engine versions
gcloud app versions list

# Set budget alert (recommended!)
# Go to: https://console.cloud.google.com/billing/budgets
