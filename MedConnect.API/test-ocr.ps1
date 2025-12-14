# MedConnect OCR API Test Script
# This script demonstrates how to test the Vertex AI Gemini OCR integration

# API Configuration
$apiBaseUrl = "http://localhost:5000"  # Using HTTP for development testing
$skipCertCheck = $true  # Set to $false in production

Write-Host "═══════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "  MedConnect Vertex AI Gemini OCR Test Suite" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

# Function to test OCR endpoint
function Test-OcrEndpoint {
    param(
        [string]$EndpointPath,
        [string]$ImagePath,
        [string]$DocumentType
    )
    
    Write-Host "Testing $DocumentType OCR..." -ForegroundColor Yellow
    Write-Host "Endpoint: $EndpointPath" -ForegroundColor Gray
    Write-Host "Image: $ImagePath" -ForegroundColor Gray
    Write-Host ""
    
    try {
        # Check if image exists
        if (-not (Test-Path $ImagePath)) {
            Write-Host "❌ Error: Image file not found: $ImagePath" -ForegroundColor Red
            Write-Host ""
            return
        }
        
        $imageFile = Get-Item -Path $ImagePath
        Write-Host "📄 File size: $($imageFile.Length / 1KB) KB" -ForegroundColor Gray
        
        # Prepare the request
        $uri = "$apiBaseUrl/api/ocr/$EndpointPath"
        
        $form = @{
            image = $imageFile
        }
        
        Write-Host "🚀 Sending request to Vertex AI..." -ForegroundColor Cyan
        $startTime = Get-Date
        
        # Make the API call
        $response = if ($skipCertCheck) {
            Invoke-RestMethod -Uri $uri -Method Post -Form $form -SkipCertificateCheck
        } else {
            Invoke-RestMethod -Uri $uri -Method Post -Form $form
        }
        
        $endTime = Get-Date
        $duration = ($endTime - $startTime).TotalSeconds
        
        Write-Host "✅ Success! Processing time: $([math]::Round($duration, 2))s" -ForegroundColor Green
        Write-Host ""
        
        # Display results
        Write-Host "📊 Extracted Data:" -ForegroundColor Cyan
        Write-Host "─────────────────────────────────────────────────────" -ForegroundColor Gray
        $response.data | ConvertTo-Json -Depth 10 | Write-Host -ForegroundColor White
        Write-Host "─────────────────────────────────────────────────────" -ForegroundColor Gray
        Write-Host ""
        
        if ($response.imageUrl) {
            Write-Host "🔗 Image URL: $($response.imageUrl)" -ForegroundColor Gray
        }
        
        Write-Host "🕒 Processed at: $($response.processedAt)" -ForegroundColor Gray
        Write-Host ""
        
    } catch {
        Write-Host "❌ Error: $($_.Exception.Message)" -ForegroundColor Red
        
        if ($_.ErrorDetails.Message) {
            Write-Host "Details: $($_.ErrorDetails.Message)" -ForegroundColor Red
        }
        Write-Host ""
    }
}

# Function to test health endpoint
function Test-HealthEndpoint {
    Write-Host "Testing OCR Service Health..." -ForegroundColor Yellow
    
    try {
        $uri = "$apiBaseUrl/api/ocr/health"
        
        $response = if ($skipCertCheck) {
            Invoke-RestMethod -Uri $uri -Method Get -SkipCertificateCheck
        } else {
            Invoke-RestMethod -Uri $uri -Method Get
        }
        
        Write-Host "✅ Service Status: $($response.status)" -ForegroundColor Green
        Write-Host "🔧 Service: $($response.service)" -ForegroundColor Cyan
        Write-Host "📅 Timestamp: $($response.timestamp)" -ForegroundColor Gray
        Write-Host ""
        Write-Host "Available Features:" -ForegroundColor Cyan
        foreach ($feature in $response.features) {
            Write-Host "  ✓ $feature" -ForegroundColor Green
        }
        Write-Host ""
        
    } catch {
        Write-Host "❌ Health check failed: $($_.Exception.Message)" -ForegroundColor Red
        Write-Host ""
    }
}

# Function to check GCP authentication
function Test-GcpAuthentication {
    Write-Host "Checking GCP Authentication..." -ForegroundColor Yellow
    
    try {
        $token = gcloud auth application-default print-access-token 2>&1
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host "✅ GCP Authentication: OK" -ForegroundColor Green
            Write-Host "🔑 Access token available (length: $($token.Length))" -ForegroundColor Gray
        } else {
            Write-Host "❌ GCP Authentication: Failed" -ForegroundColor Red
            Write-Host "Run: gcloud auth application-default login" -ForegroundColor Yellow
        }
        Write-Host ""
        
    } catch {
        Write-Host "⚠️  gcloud CLI not found or not authenticated" -ForegroundColor Yellow
        Write-Host "Please install gcloud CLI and run:" -ForegroundColor Cyan
        Write-Host "  gcloud auth application-default login" -ForegroundColor White
        Write-Host ""
    }
}

# Function to check if API is running
function Test-ApiConnection {
    Write-Host "Checking API Connection..." -ForegroundColor Yellow
    
    try {
        $uri = "$apiBaseUrl/health"
        
        $response = if ($skipCertCheck) {
            Invoke-RestMethod -Uri $uri -Method Get -SkipCertificateCheck -TimeoutSec 5
        } else {
            Invoke-RestMethod -Uri $uri -Method Get -TimeoutSec 5
        }
        
        Write-Host "✅ API is running: $($response.Status)" -ForegroundColor Green
        Write-Host "🌐 Environment: $($response.Environment)" -ForegroundColor Gray
        Write-Host "📦 Version: $($response.Version)" -ForegroundColor Gray
        Write-Host ""
        
    } catch {
        Write-Host "❌ Cannot connect to API at $apiBaseUrl" -ForegroundColor Red
        Write-Host "Make sure the API is running (dotnet run)" -ForegroundColor Yellow
        Write-Host ""
        exit
    }
}

# Main execution
Write-Host "Starting OCR API Tests..." -ForegroundColor Cyan
Write-Host ""

# Step 1: Check prerequisites
Test-ApiConnection
Test-GcpAuthentication

# Step 2: Test health endpoint
Test-HealthEndpoint

# Step 3: Prompt for test images
Write-Host "═══════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "  OCR Document Processing Tests" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

Write-Host "To test OCR extraction, provide image file paths:" -ForegroundColor Yellow
Write-Host ""

# Test Consultation OCR
Write-Host "1️⃣  Consultation Note OCR" -ForegroundColor Cyan
$consultationImage = Read-Host "   Path to consultation image (or press Enter to skip)"
if ($consultationImage -and (Test-Path $consultationImage)) {
    Test-OcrEndpoint -EndpointPath "consultation" -ImagePath $consultationImage -DocumentType "Consultation"
} else {
    Write-Host "   ⏭️  Skipped" -ForegroundColor Gray
    Write-Host ""
}

# Test Lab Result OCR
Write-Host "2️⃣  Lab Result OCR" -ForegroundColor Cyan
$labResultImage = Read-Host "   Path to lab result image (or press Enter to skip)"
if ($labResultImage -and (Test-Path $labResultImage)) {
    Test-OcrEndpoint -EndpointPath "lab-result" -ImagePath $labResultImage -DocumentType "Lab Result"
} else {
    Write-Host "   ⏭️  Skipped" -ForegroundColor Gray
    Write-Host ""
}

# Test Prescription OCR
Write-Host "3️⃣  Prescription OCR" -ForegroundColor Cyan
$prescriptionImage = Read-Host "   Path to prescription image (or press Enter to skip)"
if ($prescriptionImage -and (Test-Path $prescriptionImage)) {
    Test-OcrEndpoint -EndpointPath "prescription" -ImagePath $prescriptionImage -DocumentType "Prescription"
} else {
    Write-Host "   ⏭️  Skipped" -ForegroundColor Gray
    Write-Host ""
}

# Summary
Write-Host "═══════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "  Test Complete!" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""
Write-Host "Next Steps:" -ForegroundColor Yellow
Write-Host "  1. Review extracted data accuracy" -ForegroundColor White
Write-Host "  2. Test with more sample images" -ForegroundColor White
Write-Host "  3. Adjust system prompts if needed" -ForegroundColor White
Write-Host "  4. Monitor Vertex AI usage in GCP Console" -ForegroundColor White
Write-Host ""
Write-Host "Documentation: VERTEX_AI_INTEGRATION.md" -ForegroundColor Cyan
Write-Host ""
