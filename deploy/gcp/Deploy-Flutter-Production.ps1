#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Deploy Flutter Web App to Google Cloud Platform (Production)

.DESCRIPTION
    This script builds and deploys the MedConnect Flutter web app to GCP App Engine.
    It ensures a clean build with production API configuration.

.PARAMETER SkipBuild
    Skip the Flutter build process and deploy existing build

.PARAMETER SkipTests
    Skip running Flutter tests before deployment

.EXAMPLE
    .\Deploy-Flutter-Production.ps1
    
.EXAMPLE
    .\Deploy-Flutter-Production.ps1 -SkipTests
#>

param(
    [switch]$SkipBuild,
    [switch]$SkipTests
)

# Script configuration
$ErrorActionPreference = "Stop"
$AppDirectory = "$PSScriptRoot\medconnect_app"
$ApiConstantsFile = "$AppDirectory\lib\core\constants\api_constants.dart"
$BuildDirectory = "$AppDirectory\build"
$ProductionApiUrl = "https://suhamai-api-dot-booming-being-472504-s5.el.r.appspot.com/api"

# Color output functions
function Write-ColorOutput {
    param(
        [string]$Message,
        [string]$Color = "White"
    )
    Write-Host $Message -ForegroundColor $Color
}

function Write-Step {
    param([string]$Message)
    Write-ColorOutput "`n===================================================" "Cyan"
    Write-ColorOutput $Message "Cyan"
    Write-ColorOutput "===================================================`n" "Cyan"
}

function Write-Success {
    param([string]$Message)
    Write-ColorOutput "✓ $Message" "Green"
}

function Write-Error-Custom {
    param([string]$Message)
    Write-ColorOutput "✗ $Message" "Red"
}

function Write-Warning-Custom {
    param([string]$Message)
    Write-ColorOutput "⚠ $Message" "Yellow"
}

# Check if running in correct directory
if (-not (Test-Path $AppDirectory)) {
    Write-Error-Custom "Flutter app directory not found at: $AppDirectory"
    exit 1
}

# Banner
Write-ColorOutput @"

╔═══════════════════════════════════════════════════════════╗
║                                                           ║
║         MedConnect Flutter Production Deployment         ║
║              to Google Cloud Platform                    ║
║                                                           ║
╚═══════════════════════════════════════════════════════════╝

"@ "Cyan"

# Step 1: Verify Prerequisites
Write-Step "Step 1: Verifying Prerequisites"

# Check Flutter installation
try {
    $flutterVersion = flutter --version 2>&1 | Select-String "Flutter" | Select-Object -First 1
    Write-Success "Flutter is installed: $flutterVersion"
} catch {
    Write-Error-Custom "Flutter is not installed or not in PATH"
    Write-Host "Install Flutter from: https://flutter.dev/docs/get-started/install"
    exit 1
}

# Check gcloud installation
try {
    $gcloudVersion = gcloud --version 2>&1 | Select-String "Google Cloud SDK" | Select-Object -First 1
    Write-Success "Google Cloud SDK is installed: $gcloudVersion"
} catch {
    Write-Error-Custom "Google Cloud SDK is not installed or not in PATH"
    Write-Host "Install gcloud from: https://cloud.google.com/sdk/docs/install"
    exit 1
}

# Check if logged into gcloud
Write-Host "Checking gcloud authentication..."
$gcloudAccount = gcloud auth list --filter=status:ACTIVE --format="value(account)" 2>&1
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($gcloudAccount)) {
    Write-Error-Custom "Not authenticated with gcloud"
    Write-Host "Run: gcloud auth login"
    exit 1
}
Write-Success "Authenticated as: $gcloudAccount"

# Check project configuration
$currentProject = gcloud config get-value project 2>&1
if ([string]::IsNullOrWhiteSpace($currentProject) -or $currentProject -eq "(unset)") {
    Write-Error-Custom "No GCP project configured"
    Write-Host "Run: gcloud config set project YOUR_PROJECT_ID"
    exit 1
}
Write-Success "GCP Project: $currentProject"

# Step 2: Backup current API configuration
Write-Step "Step 2: Configuring Production API URL"

if (-not (Test-Path $ApiConstantsFile)) {
    Write-Error-Custom "API constants file not found at: $ApiConstantsFile"
    exit 1
}

# Backup original file
$BackupFile = "$ApiConstantsFile.backup"
Copy-Item -Path $ApiConstantsFile -Destination $BackupFile -Force
Write-Success "Backed up API constants to: $BackupFile"

# Read current content
$apiConstantsContent = Get-Content -Path $ApiConstantsFile -Raw

# Update to production URL
$productionContent = $apiConstantsContent -replace "static const String baseUrl = '[^']*';", "static const String baseUrl = '$ProductionApiUrl';"

# Verify the change was made
if ($productionContent -notmatch [regex]::Escape($ProductionApiUrl)) {
    Write-Error-Custom "Failed to update API URL in constants file"
    Write-Host "Expected URL: $ProductionApiUrl"
    exit 1
}

# Write updated content
Set-Content -Path $ApiConstantsFile -Value $productionContent -NoNewline
Write-Success "Updated API URL to production: $ProductionApiUrl"

# Step 3: Clean previous builds
Write-Step "Step 3: Cleaning Previous Builds"

Set-Location $AppDirectory

if (Test-Path $BuildDirectory) {
    Write-Host "Deleting build directory..."
    Remove-Item -Path $BuildDirectory -Recurse -Force
    Write-Success "Deleted: $BuildDirectory"
}

# Clean Flutter cache
Write-Host "Running flutter clean..."
flutter clean | Out-Null
Write-Success "Flutter clean completed"

# Step 4: Get dependencies
Write-Step "Step 4: Getting Flutter Dependencies"

Write-Host "Running flutter pub get..."
flutter pub get
if ($LASTEXITCODE -ne 0) {
    Write-Error-Custom "flutter pub get failed"
    # Restore backup
    Copy-Item -Path $BackupFile -Destination $ApiConstantsFile -Force
    exit 1
}
Write-Success "Dependencies downloaded successfully"

# Step 5: Run tests (optional)
if (-not $SkipTests) {
    Write-Step "Step 5: Running Tests"
    
    Write-Host "Running flutter test..."
    flutter test
    if ($LASTEXITCODE -ne 0) {
        Write-Warning-Custom "Some tests failed. Continue anyway? (Y/N)"
        $response = Read-Host
        if ($response -ne 'Y' -and $response -ne 'y') {
            Write-Host "Deployment cancelled by user"
            # Restore backup
            Copy-Item -Path $BackupFile -Destination $ApiConstantsFile -Force
            exit 1
        }
    } else {
        Write-Success "All tests passed"
    }
} else {
    Write-Warning-Custom "Skipping tests (--SkipTests flag set)"
}

# Step 6: Build for web (production)
if (-not $SkipBuild) {
    Write-Step "Step 6: Building Flutter Web App (Production)"
    
    Write-Host "Building for web with production optimizations..."
    Write-Host "This may take several minutes..."
    
    flutter build web --release
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error-Custom "Flutter build failed"
        # Restore backup
        Copy-Item -Path $BackupFile -Destination $ApiConstantsFile -Force
        exit 1
    }
    
    Write-Success "Flutter web build completed successfully"
    
    # Verify build directory exists
    if (-not (Test-Path "$BuildDirectory\web")) {
        Write-Error-Custom "Build directory not found at: $BuildDirectory\web"
        # Restore backup
        Copy-Item -Path $BackupFile -Destination $ApiConstantsFile -Force
        exit 1
    }
    
    # Display build size
    $buildSize = (Get-ChildItem -Path "$BuildDirectory\web" -Recurse | Measure-Object -Property Length -Sum).Sum / 1MB
    Write-Success "Build size: $([math]::Round($buildSize, 2)) MB"
} else {
    Write-Warning-Custom "Skipping build (--SkipBuild flag set)"
    
    # Verify existing build
    if (-not (Test-Path "$BuildDirectory\web")) {
        Write-Error-Custom "No existing build found. Remove --SkipBuild flag to build."
        # Restore backup
        Copy-Item -Path $BackupFile -Destination $ApiConstantsFile -Force
        exit 1
    }
}

# Step 7: Verify app.yaml exists
Write-Step "Step 7: Verifying Deployment Configuration"

$appYamlPath = "$AppDirectory\app.yaml"
if (-not (Test-Path $appYamlPath)) {
    Write-Error-Custom "app.yaml not found at: $appYamlPath"
    Write-Host "Creating default app.yaml..."
    
    $defaultAppYaml = @"
runtime: python39
service: default

handlers:
  # Serve static files from the web build directory
  - url: /
    static_files: build/web/index.html
    upload: build/web/index.html

  - url: /(.*)
    static_files: build/web/\1
    upload: build/web/(.*)

  # Fallback to index.html for client-side routing
  - url: /.*
    static_files: build/web/index.html
    upload: build/web/index.html

# Configure caching
default_expiration: "1h"

# Environment variables (if needed)
env_variables:
  API_URL: "$ProductionApiUrl"
"@
    
    Set-Content -Path $appYamlPath -Value $defaultAppYaml
    Write-Success "Created app.yaml with default configuration"
}

Write-Success "Deployment configuration verified"

# Step 8: Deploy to Google Cloud Platform
Write-Step "Step 8: Deploying to Google Cloud Platform"

Write-ColorOutput @"

You are about to deploy to:
    Project: $currentProject
    Service: default (Flutter Web App)
    API URL: $ProductionApiUrl

"@ "Yellow"

Write-Host "Do you want to continue with deployment? (Y/N): " -NoNewline
$confirmation = Read-Host

if ($confirmation -ne 'Y' -and $confirmation -ne 'y') {
    Write-Warning-Custom "Deployment cancelled by user"
    # Restore backup
    Copy-Item -Path $BackupFile -Destination $ApiConstantsFile -Force
    exit 0
}

Write-Host "`nDeploying to App Engine..."
Write-Host "This may take several minutes...`n"

gcloud app deploy --quiet

if ($LASTEXITCODE -ne 0) {
    Write-Error-Custom "Deployment to GCP failed"
    # Restore backup
    Copy-Item -Path $BackupFile -Destination $ApiConstantsFile -Force
    exit 1
}

# Step 9: Restore original configuration
Write-Step "Step 9: Restoring Local Configuration"

Copy-Item -Path $BackupFile -Destination $ApiConstantsFile -Force
Remove-Item -Path $BackupFile -Force
Write-Success "Restored original API constants"

# Step 10: Get deployment URL
Write-Step "Step 10: Deployment Complete!"

try {
    $appUrl = gcloud app browse --no-launch-browser 2>&1 | Select-String "https://" | ForEach-Object { $_.Line.Trim() }
    
    if ($appUrl) {
        Write-ColorOutput @"

╔═══════════════════════════════════════════════════════════╗
║                                                           ║
║              ✓ DEPLOYMENT SUCCESSFUL!                    ║
║                                                           ║
╚═══════════════════════════════════════════════════════════╝

Your Flutter app is now live at:
$appUrl

"@ "Green"
    }
} catch {
    Write-Success "Deployment completed successfully!"
}

Write-ColorOutput @"

Next steps:
  1. Test the deployed application
  2. Monitor logs: gcloud app logs tail -s default
  3. Check metrics: https://console.cloud.google.com/appengine

"@ "Cyan"

# Summary
Write-Step "Deployment Summary"
Write-Success "Build cleaned and rebuilt with production configuration"
Write-Success "API URL configured: $ProductionApiUrl"
Write-Success "Deployed to GCP project: $currentProject"
Write-Success "Local configuration restored"

Write-ColorOutput "`n✓ All steps completed successfully!`n" "Green"
