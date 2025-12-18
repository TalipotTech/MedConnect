# Query MongoDB for consultation OCR data
# This script helps find the actual consultation records

$apiBaseUrl = "http://localhost:5000"

Write-Host "═══════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "  MongoDB Consultation Data Query" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

# Function to login and get auth token
function Get-AuthToken {
    param(
        [string]$Phone = "9876543210",
        [string]$Password = "Doctor@123"
    )
    
    Write-Host "Authenticating..." -ForegroundColor Yellow
    
    try {
        $uri = "$apiBaseUrl/api/auth/login"
        
        $body = @{
            phone = $Phone
            password = $Password
        } | ConvertTo-Json
        
        $response = Invoke-RestMethod -Uri $uri -Method Post -Body $body -ContentType "application/json" -SkipCertificateCheck
        
        if ($response.accessToken) {
            Write-Host "✅ Authenticated as $($response.user.phone)" -ForegroundColor Green
            Write-Host ""
            return $response.accessToken
        }
    } catch {
        Write-Host "❌ Authentication failed: $($_.Exception.Message)" -ForegroundColor Red
        return $null
    }
}

# Get consultation ID from user
$consultationId = Read-Host "Enter Consultation ID to query (e.g., 8)"

if (-not $consultationId) {
    Write-Host "❌ No consultation ID provided" -ForegroundColor Red
    exit
}

# Authenticate
$token = Get-AuthToken
if (-not $token) {
    Write-Host "❌ Cannot proceed without authentication" -ForegroundColor Red
    exit
}

Write-Host "Querying consultation #$consultationId..." -ForegroundColor Yellow
Write-Host ""

try {
    # Get consultation details first
    $uri = "$apiBaseUrl/api/consultations/$consultationId/details"
    $headers = @{ Authorization = "Bearer $token" }
    
    $consultation = Invoke-RestMethod -Uri $uri -Method Get -Headers $headers -SkipCertificateCheck
    
    Write-Host "📋 Consultation Details:" -ForegroundColor Cyan
    Write-Host "  Patient: $($consultation.patientName)" -ForegroundColor White
    Write-Host "  Doctor: $($consultation.doctorName)" -ForegroundColor White
    Write-Host "  Date: $($consultation.dateOfVisit)" -ForegroundColor White
    Write-Host "  Confidence: $([math]::Round($consultation.confidenceScore * 100, 2))%" -ForegroundColor White
    Write-Host "  MongoDB ID: $($consultation.mongoDocumentId)" -ForegroundColor Yellow
    Write-Host ""
    
    if (-not $consultation.mongoDocumentId) {
        Write-Host "⚠️  No MongoDB document ID found for this consultation" -ForegroundColor Yellow
        Write-Host "   This consultation may not have been processed yet." -ForegroundColor Gray
        Write-Host ""
        exit
    }
    
    # Get extracted data from MongoDB
    Write-Host "Fetching extracted OCR data from MongoDB..." -ForegroundColor Yellow
    
    $uri = "$apiBaseUrl/api/consultations/$consultationId/extracted-data"
    $extractedData = Invoke-RestMethod -Uri $uri -Method Get -Headers $headers -SkipCertificateCheck
    
    Write-Host "✅ Successfully retrieved data from consultation_records collection" -ForegroundColor Green
    Write-Host ""
    
    Write-Host "═══════════════════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host "  EXTRACTED OCR DATA" -ForegroundColor Cyan
    Write-Host "═══════════════════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host ""
    
    Write-Host "📊 Document Type: $($extractedData.extracted_data.document_type)" -ForegroundColor Cyan
    Write-Host "📈 OCR Confidence: $([math]::Round($extractedData.extracted_data.ocr_confidence * 100, 2))%" -ForegroundColor Cyan
    Write-Host "🤖 Model: $($extractedData.processing_model)" -ForegroundColor Cyan
    Write-Host "⏱️  Processed: $($extractedData.processed_at)" -ForegroundColor Cyan
    Write-Host ""
    
    Write-Host "👤 PATIENT INFO:" -ForegroundColor Yellow
    Write-Host "  Name: $($extractedData.extracted_data.patient_info.name)" -ForegroundColor White
    Write-Host "  Age: $($extractedData.extracted_data.patient_info.age)" -ForegroundColor White
    Write-Host "  Gender: $($extractedData.extracted_data.patient_info.gender)" -ForegroundColor White
    Write-Host "  Visit Date: $($extractedData.extracted_data.patient_info.date_of_visit)" -ForegroundColor White
    Write-Host ""
    
    Write-Host "🩺 VITALS:" -ForegroundColor Yellow
    $vitals = $extractedData.extracted_data.vitals
    if ($vitals.blood_pressure) { Write-Host "  BP: $($vitals.blood_pressure)" -ForegroundColor White }
    if ($vitals.temperature) { Write-Host "  Temperature: $($vitals.temperature)" -ForegroundColor White }
    if ($vitals.pulse) { Write-Host "  Pulse: $($vitals.pulse)" -ForegroundColor White }
    if ($vitals.weight) { Write-Host "  Weight: $($vitals.weight)" -ForegroundColor White }
    if ($vitals.spo2) { Write-Host "  SpO2: $($vitals.spo2)" -ForegroundColor White }
    Write-Host ""
    
    Write-Host "🏥 CLINICAL INFO:" -ForegroundColor Yellow
    Write-Host "  Chief Complaint: $($extractedData.extracted_data.chief_complaint)" -ForegroundColor White
    Write-Host ""
    
    if ($extractedData.extracted_data.symptoms -and $extractedData.extracted_data.symptoms.Count -gt 0) {
        Write-Host "  Symptoms:" -ForegroundColor Cyan
        foreach ($symptom in $extractedData.extracted_data.symptoms) {
            Write-Host "    • $symptom" -ForegroundColor White
        }
        Write-Host ""
    }
    
    if ($extractedData.extracted_data.diagnosis -and $extractedData.extracted_data.diagnosis.Count -gt 0) {
        Write-Host "  Diagnosis:" -ForegroundColor Cyan
        foreach ($diagnosis in $extractedData.extracted_data.diagnosis) {
            Write-Host "    • $diagnosis" -ForegroundColor White
        }
        Write-Host ""
    }
    
    if ($extractedData.extracted_data.clinical_notes) {
        Write-Host "  Clinical Notes:" -ForegroundColor Cyan
        Write-Host "    $($extractedData.extracted_data.clinical_notes)" -ForegroundColor White
        Write-Host ""
    }
    
    Write-Host "═══════════════════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host "  FULL JSON RESPONSE" -ForegroundColor Cyan
    Write-Host "═══════════════════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host ""
    
    $extractedData | ConvertTo-Json -Depth 10 | Write-Host -ForegroundColor Gray
    Write-Host ""
    
} catch {
    Write-Host "❌ Error querying consultation: $($_.Exception.Message)" -ForegroundColor Red
    
    if ($_.ErrorDetails.Message) {
        Write-Host "Details: $($_.ErrorDetails.Message)" -ForegroundColor Gray
    }
    Write-Host ""
}

Write-Host "═══════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""
Write-Host "MongoDB Collections:" -ForegroundColor Yellow
Write-Host "  • consultation_records  - Main OCR data (what you see above)" -ForegroundColor White
Write-Host "  • ocr_refinements       - Refinement history" -ForegroundColor White
Write-Host "  • region_extractions    - Partial image extractions" -ForegroundColor White
Write-Host ""
