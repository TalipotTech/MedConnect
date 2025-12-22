# ============================================================================
# PRESCRIPTION & LAB RESULT OCR - TEST SCRIPT
# ============================================================================
# Tests the prescription reading and lab result reading features

$baseUrl = "http://localhost:5000"  # Update if different
$testDataDir = "testfiles"

Write-Host "======================================" -ForegroundColor Cyan
Write-Host "Prescription & Lab Result OCR Tests" -ForegroundColor Cyan
Write-Host "======================================" -ForegroundColor Cyan
Write-Host ""

# ============================================================================
# Test 1: Scan Prescription
# ============================================================================
Write-Host "Test 1: Scanning Prescription Image..." -ForegroundColor Yellow

$prescriptionImage = Get-ChildItem "$testDataDir\prescription*.jpg" -ErrorAction SilentlyContinue | Select-Object -First 1

if ($prescriptionImage) {
    $form = @{
        file = Get-Item $prescriptionImage.FullName
        consultationId = 1
        patientId = 1
        doctorId = 1
    }
    
    try {
        $response = Invoke-RestMethod -Uri "$baseUrl/api/v1/prescriptions/scan" `
            -Method Post `
            -Form $form `
            -ContentType "multipart/form-data"
        
        Write-Host "✓ Prescription scanned successfully!" -ForegroundColor Green
        Write-Host "  Prescription ID: $($response.prescriptionId)" -ForegroundColor Gray
        Write-Host "  Medicine Count: $($response.medicineCount)" -ForegroundColor Gray
        Write-Host "  Image URL: $($response.imageUrl)" -ForegroundColor Gray
        
        $prescriptionId = $response.prescriptionId
    }
    catch {
        Write-Host "✗ Failed to scan prescription: $_" -ForegroundColor Red
    }
}
else {
    Write-Host "⚠ No prescription test image found in $testDataDir" -ForegroundColor Yellow
    Write-Host "  Please add a prescription image (prescription.jpg)" -ForegroundColor Gray
}

Write-Host ""

# ============================================================================
# Test 2: Get Prescription Details
# ============================================================================
if ($prescriptionId) {
    Write-Host "Test 2: Retrieving Prescription Details..." -ForegroundColor Yellow
    
    try {
        $prescription = Invoke-RestMethod -Uri "$baseUrl/api/v1/prescriptions/$prescriptionId" `
            -Method Get
        
        Write-Host "✓ Prescription retrieved successfully!" -ForegroundColor Green
        Write-Host "  Patient: $($prescription.patientName)" -ForegroundColor Gray
        Write-Host "  Doctor: $($prescription.doctorName)" -ForegroundColor Gray
        Write-Host "  Status: $($prescription.status)" -ForegroundColor Gray
        Write-Host "  Medicines:" -ForegroundColor Gray
        
        foreach ($medicine in $prescription.extractedData.medicines) {
            Write-Host "    - $($medicine.drugName) ($($medicine.strength))" -ForegroundColor DarkGray
            Write-Host "      Frequency: $($medicine.frequency)" -ForegroundColor DarkGray
            Write-Host "      Duration: $($medicine.duration)" -ForegroundColor DarkGray
        }
    }
    catch {
        Write-Host "✗ Failed to retrieve prescription: $_" -ForegroundColor Red
    }
    
    Write-Host ""
}

# ============================================================================
# Test 3: Share Prescription with Pharmacy
# ============================================================================
if ($prescriptionId) {
    Write-Host "Test 3: Sharing Prescription with Pharmacy..." -ForegroundColor Yellow
    
    $shareRequest = @{
        prescriptionId = $prescriptionId
        pharmacyId = 1
        deliveryAddress = "123 Main St, City, State 12345"
    } | ConvertTo-Json
    
    try {
        $shareResponse = Invoke-RestMethod -Uri "$baseUrl/api/v1/prescriptions/share" `
            -Method Post `
            -Body $shareRequest `
            -ContentType "application/json"
        
        Write-Host "✓ Prescription shared successfully!" -ForegroundColor Green
        Write-Host "  Pharmacy: $($shareResponse.pharmacyName)" -ForegroundColor Gray
        Write-Host "  Shared At: $($shareResponse.sharedAt)" -ForegroundColor Gray
        Write-Host "  Delivery Requested: $($shareResponse.deliveryRequested)" -ForegroundColor Gray
    }
    catch {
        Write-Host "✗ Failed to share prescription: $_" -ForegroundColor Red
    }
    
    Write-Host ""
}

# ============================================================================
# Test 4: Scan Lab Result
# ============================================================================
Write-Host "Test 4: Scanning Lab Result Image..." -ForegroundColor Yellow

$labResultImage = Get-ChildItem "$testDataDir\lab*.jpg" -ErrorAction SilentlyContinue | Select-Object -First 1

if ($labResultImage) {
    $form = @{
        file = Get-Item $labResultImage.FullName
        patientId = 1
    }
    
    try {
        $response = Invoke-RestMethod -Uri "$baseUrl/api/v1/lab-results/scan" `
            -Method Post `
            -Form $form `
            -ContentType "multipart/form-data"
        
        Write-Host "✓ Lab result scanned successfully!" -ForegroundColor Green
        Write-Host "  Lab Result ID: $($response.labResultId)" -ForegroundColor Gray
        Write-Host "  Test Count: $($response.testCount)" -ForegroundColor Gray
        Write-Host "  OCR Confidence: $($response.ocrConfidence)" -ForegroundColor Gray
        Write-Host "  Image URL: $($response.imageUrl)" -ForegroundColor Gray
        
        $labResultId = $response.labResultId
    }
    catch {
        Write-Host "✗ Failed to scan lab result: $_" -ForegroundColor Red
    }
}
else {
    Write-Host "⚠ No lab result test image found in $testDataDir" -ForegroundColor Yellow
    Write-Host "  Please add a lab result image (lab.jpg)" -ForegroundColor Gray
}

Write-Host ""

# ============================================================================
# Test 5: Get Lab Result Details
# ============================================================================
if ($labResultId) {
    Write-Host "Test 5: Retrieving Lab Result Details..." -ForegroundColor Yellow
    
    try {
        $labResult = Invoke-RestMethod -Uri "$baseUrl/api/v1/lab-results/$labResultId" `
            -Method Get
        
        Write-Host "✓ Lab result retrieved successfully!" -ForegroundColor Green
        Write-Host "  Patient: $($labResult.patientName)" -ForegroundColor Gray
        Write-Host "  Lab: $($labResult.labName)" -ForegroundColor Gray
        Write-Host "  Result Type: $($labResult.resultType)" -ForegroundColor Gray
        Write-Host "  Test Date: $($labResult.testDate)" -ForegroundColor Gray
        Write-Host "  Parameters:" -ForegroundColor Gray
        
        foreach ($param in $labResult.extractedData.parameters) {
            $flagColor = if ($param.flag -and $param.flag -ne "Normal") { "Red" } else { "DarkGray" }
            Write-Host "    - $($param.testName): $($param.value) $($param.unit)" -ForegroundColor $flagColor
            if ($param.referenceRange) {
                Write-Host "      Reference: $($param.referenceRange)" -ForegroundColor DarkGray
            }
            if ($param.flag -and $param.flag -ne "Normal") {
                Write-Host "      ⚠ FLAG: $($param.flag)" -ForegroundColor Red
            }
        }
    }
    catch {
        Write-Host "✗ Failed to retrieve lab result: $_" -ForegroundColor Red
    }
    
    Write-Host ""
}

# ============================================================================
# Test 6: Get Patient's All Prescriptions
# ============================================================================
Write-Host "Test 6: Retrieving Patient's Prescriptions..." -ForegroundColor Yellow

try {
    $prescriptions = Invoke-RestMethod -Uri "$baseUrl/api/v1/patients/1/prescriptions" `
        -Method Get
    
    Write-Host "✓ Retrieved $($prescriptions.Count) prescriptions" -ForegroundColor Green
    foreach ($rx in $prescriptions) {
        Write-Host "  - ID: $($rx.id) | Doctor: $($rx.doctorName) | Medicines: $($rx.medicineCount) | Status: $($rx.status)" -ForegroundColor Gray
    }
}
catch {
    Write-Host "✗ Failed to retrieve prescriptions: $_" -ForegroundColor Red
}

Write-Host ""

# ============================================================================
# Test 7: Get Patient's All Lab Results
# ============================================================================
Write-Host "Test 7: Retrieving Patient's Lab Results..." -ForegroundColor Yellow

try {
    $labResults = Invoke-RestMethod -Uri "$baseUrl/api/v1/patients/1/lab-results" `
        -Method Get
    
    Write-Host "✓ Retrieved $($labResults.Count) lab results" -ForegroundColor Green
    foreach ($lr in $labResults) {
        Write-Host "  - ID: $($lr.id) | Lab: $($lr.labName) | Type: $($lr.resultType) | Tests: $($lr.parameterCount) | Abnormal: $($lr.abnormalCount)" -ForegroundColor Gray
    }
}
catch {
    Write-Host "✗ Failed to retrieve lab results: $_" -ForegroundColor Red
}

Write-Host ""
Write-Host "======================================" -ForegroundColor Cyan
Write-Host "Test Suite Completed!" -ForegroundColor Cyan
Write-Host "======================================" -ForegroundColor Cyan
