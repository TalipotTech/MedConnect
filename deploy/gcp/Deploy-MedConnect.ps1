#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Deploy MedConnect.API to Google Cloud App Engine
.EXAMPLE
    .\Deploy-MedConnect.ps1
#>

param(
    [switch]$SkipConfirmation
)

$ErrorActionPreference = "Stop"

Write-Host "`n╔════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║   MedConnect API Deployment                   ║" -ForegroundColor Cyan
Write-Host "╚════════════════════════════════════════════════╝`n" -ForegroundColor Cyan

$ProjectId = "booming-being-472504-s5"
$ServiceName = "suhamai-api"
$ApiPath = Join-Path $PSScriptRoot "MedConnect.API"

# Check if logged in
Write-Host "Checking authentication..." -ForegroundColor Yellow
$account = gcloud auth list --filter=status:ACTIVE --format="value(account)" 2>$null
if (-not $account) {
    Write-Host "Not authenticated. Running gcloud auth login..." -ForegroundColor Red
    gcloud auth login
}
Write-Host "✓ Authenticated as: $account`n" -ForegroundColor Green

# Set project
Write-Host "Setting project to $ProjectId..." -ForegroundColor Yellow
gcloud config set project $ProjectId
Write-Host "✓ Project set`n" -ForegroundColor Green

# Navigate to API directory
Push-Location $ApiPath

Write-Host "═══════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "Deploying from: $ApiPath" -ForegroundColor White
Write-Host "Service: $ServiceName" -ForegroundColor White
Write-Host "New endpoints: Prescription & Lab Result APIs" -ForegroundColor White
Write-Host "═══════════════════════════════════════════════`n" -ForegroundColor Cyan

if (-not $SkipConfirmation) {
    $response = Read-Host "Continue with deployment? (yes/no)"
    if ($response -ne "yes" -and $response -ne "y") {
        Write-Host "Deployment cancelled" -ForegroundColor Yellow
        Pop-Location
        exit 0
    }
}

Write-Host "`nStarting deployment (this takes 5-10 minutes)...`n" -ForegroundColor Yellow
gcloud app deploy app.yaml --quiet

if ($LASTEXITCODE -eq 0) {
    Write-Host "`n╔════════════════════════════════════════════════╗" -ForegroundColor Green
    Write-Host "║   ✓ DEPLOYMENT SUCCESSFUL                     ║" -ForegroundColor Green
    Write-Host "╚════════════════════════════════════════════════╝`n" -ForegroundColor Green
    
    $url = "https://$ServiceName-dot-$ProjectId.el.r.appspot.com"
    Write-Host "API URL: $url`n" -ForegroundColor White
    
    Write-Host "New endpoints deployed:" -ForegroundColor Cyan
    Write-Host "  • /api/v1/prescriptions/scan" -ForegroundColor Gray
    Write-Host "  • /api/v1/prescriptions/{id}" -ForegroundColor Gray
    Write-Host "  • /api/v1/patients/{patientId}/prescriptions" -ForegroundColor Gray
    Write-Host "  • /api/v1/prescriptions/share" -ForegroundColor Gray
    Write-Host "  • /api/v1/lab-results/scan" -ForegroundColor Gray
    Write-Host "  • /api/v1/lab-results/{id}" -ForegroundColor Gray
    Write-Host "  • /api/v1/patients/{patientId}/lab-results`n" -ForegroundColor Gray
} else {
    Write-Host "`n✗ Deployment failed" -ForegroundColor Red
    Write-Host "Check logs: gcloud app logs tail -s $ServiceName`n" -ForegroundColor Yellow
}

Pop-Location
