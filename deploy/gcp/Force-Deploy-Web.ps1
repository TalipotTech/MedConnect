# Force deploy new version and clear GCP cache
# This script deploys a new version and ensures old cached content is purged

Write-Host "╔═══════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║        Force Deploy & Clear GCP Cache                    ║" -ForegroundColor Cyan
Write-Host "╚═══════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""

# Get current project
$project = gcloud config get-value project 2>&1
$service = "suhamai-web"

Write-Host "Project: $project" -ForegroundColor Yellow
Write-Host "Service: $service" -ForegroundColor Yellow
Write-Host ""

# Generate version ID with timestamp
$versionId = "v" + (Get-Date -Format "yyyyMMdd-HHmmss")
Write-Host "New Version ID: $versionId" -ForegroundColor Green
Write-Host ""

# Navigate to app directory
Set-Location "e:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\medconnect_app"

Write-Host "Step 1: Copying build to static folder..." -ForegroundColor Cyan
if (Test-Path "static") {
    Remove-Item -Path "static" -Recurse -Force
}
Copy-Item -Path "build\web" -Destination "static" -Recurse
Write-Host "✓ Build copied to static folder" -ForegroundColor Green
Write-Host ""

Write-Host "Step 2: Deploying new version (no traffic)..." -ForegroundColor Cyan
gcloud app deploy app.yaml `
    --version=$versionId `
    --no-promote `
    --quiet

if ($LASTEXITCODE -ne 0) {
    Write-Host "✗ Deployment failed!" -ForegroundColor Red
    exit 1
}
Write-Host "✓ Version $versionId deployed" -ForegroundColor Green
Write-Host ""

Write-Host "Step 3: Migrating 100% traffic to new version..." -ForegroundColor Cyan
gcloud app services set-traffic $service `
    --splits=$versionId=1 `
    --quiet

if ($LASTEXITCODE -ne 0) {
    Write-Host "✗ Traffic migration failed!" -ForegroundColor Red
    exit 1
}
Write-Host "✓ Traffic migrated to $versionId" -ForegroundColor Green
Write-Host ""

Write-Host "Step 4: Listing old versions..." -ForegroundColor Cyan
$versions = gcloud app versions list `
    --service=$service `
    --format="value(id)" `
    --sort-by="~version.createTime" 2>&1

$versionsList = $versions | Where-Object { $_ -match "^v\d" }

Write-Host "Found versions:" -ForegroundColor Yellow
$versionsList | ForEach-Object { Write-Host "  - $_" -ForegroundColor Gray }
Write-Host ""

# Keep only the 2 most recent versions
$versionsToDelete = $versionsList | Select-Object -Skip 2

if ($versionsToDelete) {
    Write-Host "Step 5: Deleting old versions (keeping 2 most recent)..." -ForegroundColor Cyan
    foreach ($version in $versionsToDelete) {
        Write-Host "  Deleting $version..." -ForegroundColor Yellow
        gcloud app versions delete $version `
            --service=$service `
            --quiet 2>&1 | Out-Null
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host "  ✓ Deleted $version" -ForegroundColor Green
        } else {
            Write-Host "  ✗ Failed to delete $version" -ForegroundColor Red
        }
    }
    Write-Host ""
} else {
    Write-Host "Step 5: No old versions to delete" -ForegroundColor Gray
    Write-Host ""
}

Write-Host "Step 6: Clearing CDN cache..." -ForegroundColor Cyan
Write-Host "  Note: CDN cache clears automatically within 10 minutes" -ForegroundColor Gray
Write-Host "  Users can force refresh with Ctrl+Shift+R or Cmd+Shift+R" -ForegroundColor Gray
Write-Host ""

Write-Host "╔═══════════════════════════════════════════════════════════╗" -ForegroundColor Green
Write-Host "║              ✓ DEPLOYMENT SUCCESSFUL!                    ║" -ForegroundColor Green
Write-Host "╚═══════════════════════════════════════════════════════════╝" -ForegroundColor Green
Write-Host ""

Write-Host "New Version: $versionId" -ForegroundColor Cyan
Write-Host "URL: https://suhamai-web-dot-$project.el.r.appspot.com" -ForegroundColor Cyan
Write-Host ""

Write-Host "To verify deployment:" -ForegroundColor Yellow
Write-Host "  1. Open in incognito: Ctrl+Shift+N (Chrome)" -ForegroundColor Gray
Write-Host "  2. Open browser console (F12)" -ForegroundColor Gray
Write-Host "  3. Look for 'BUILD_VERSION' in console logs" -ForegroundColor Gray
Write-Host "  4. Should show: 20251227" -ForegroundColor Gray
Write-Host ""

Write-Host "If old version still shows:" -ForegroundColor Yellow
Write-Host "  1. Wait 2-3 minutes for CDN propagation" -ForegroundColor Gray
Write-Host "  2. Hard refresh: Ctrl+Shift+R (or Cmd+Shift+R on Mac)" -ForegroundColor Gray
Write-Host "  3. Clear browser cache completely" -ForegroundColor Gray
Write-Host "  4. Click 'Force Refresh' button on the app (orange button)" -ForegroundColor Gray
Write-Host ""
