# ==============================================================================
# MedConnect API - New Controllers Test Suite
# Tests AuthController, PatientsController, ConsultationsController, PrescriptionsController
# ==============================================================================

param(
    [string]$ApiUrl = "https://localhost:5000",
    [switch]$SkipSsl
)

$ErrorActionPreference = "Continue"

# Colors for output
function Write-Success { param($msg) Write-Host "✓ $msg" -ForegroundColor Green }
function Write-Error { param($msg) Write-Host "✗ $msg" -ForegroundColor Red }
function Write-Info { param($msg) Write-Host "ℹ $msg" -ForegroundColor Cyan }
function Write-Section { param($msg) Write-Host "`n═══ $msg ═══`n" -ForegroundColor Yellow }

# Initialize test results
$testResults = @{
    Total = 0
    Passed = 0
    Failed = 0
    Skipped = 0
}

function Test-Endpoint {
    param(
        [string]$Name,
        [string]$Method,
        [string]$Endpoint,
        [string]$Body = $null,
        [hashtable]$Headers = @{},
        [int]$ExpectedStatus = 200
    )
    
    $testResults.Total++
    
    try {
        Write-Info "Testing: $Name"
        
        $curlArgs = @(
            "-X", $Method,
            "$ApiUrl$Endpoint",
            "-H", "Content-Type: application/json"
        )
        
        if ($SkipSsl) {
            $curlArgs += "-k"
        }
        
        foreach ($key in $Headers.Keys) {
            $curlArgs += "-H"
            $curlArgs += "$key`: $($Headers[$key])"
        }
        
        if ($Body) {
            $curlArgs += "-d"
            $curlArgs += $Body
        }
        
        $curlArgs += "-w"
        $curlArgs += "`n%{http_code}"
        $curlArgs += "-s"
        
        $result = & curl $curlArgs 2>&1
        
        if ($result -is [array]) {
            $result = $result -join "`n"
        }
        
        # Extract status code (last line)
        $lines = $result -split "`n"
        $statusCode = [int]$lines[-1]
        $responseBody = ($lines[0..($lines.Length-2)] -join "`n").Trim()
        
        if ($statusCode -eq $ExpectedStatus) {
            Write-Success "$Name - Status: $statusCode"
            $testResults.Passed++
            
            # Try to parse JSON response
            if ($responseBody -and $responseBody -ne "") {
                try {
                    $json = $responseBody | ConvertFrom-Json
                    return @{ Success = $true; StatusCode = $statusCode; Data = $json }
                } catch {
                    return @{ Success = $true; StatusCode = $statusCode; Data = $responseBody }
                }
            }
            return @{ Success = $true; StatusCode = $statusCode }
        } else {
            Write-Error "$Name - Expected: $ExpectedStatus, Got: $statusCode"
            if ($responseBody) {
                Write-Host "  Response: $responseBody" -ForegroundColor DarkGray
            }
            $testResults.Failed++
            return @{ Success = $false; StatusCode = $statusCode; Data = $responseBody }
        }
    }
    catch {
        Write-Error "$Name - Exception: $($_.Exception.Message)"
        $testResults.Failed++
        return @{ Success = $false; Error = $_.Exception.Message }
    }
}

# ==============================================================================
# TEST SUITE
# ==============================================================================

Write-Host "`n╔═══════════════════════════════════════════════════════════════╗" -ForegroundColor Magenta
Write-Host "║     MedConnect API - New Controllers Test Suite              ║" -ForegroundColor Magenta
Write-Host "╚═══════════════════════════════════════════════════════════════╝`n" -ForegroundColor Magenta

Write-Info "API URL: $ApiUrl"
Write-Info "Skip SSL Verification: $SkipSsl`n"

# ==============================================================================
# 1. AUTH CONTROLLER TESTS
# ==============================================================================

Write-Section "AUTH CONTROLLER"

# Test 1: Register Doctor
Write-Info "Test 1: Register Doctor"
$doctorPhone = "+254712345" + (Get-Random -Minimum 100 -Maximum 999)
$registerDoctorBody = @{
    phone = $doctorPhone
    password = "Doctor@123"
    role = "Doctor"
    email = "doctor$((Get-Random -Minimum 100 -Maximum 999))@test.com"
    fullName = "Dr. Test Doctor"
    licenseNumber = "MD12345"
    specialization = "General Practice"
} | ConvertTo-Json

$doctorRegResult = Test-Endpoint `
    -Name "Register Doctor" `
    -Method "POST" `
    -Endpoint "/api/auth/register" `
    -Body $registerDoctorBody `
    -ExpectedStatus 201

$doctorToken = $null
$doctorId = $null
$doctorProfileId = $null

if ($doctorRegResult.Success -and $doctorRegResult.Data) {
    $doctorToken = $doctorRegResult.Data.accessToken
    $doctorId = $doctorRegResult.Data.user.id
    $doctorProfileId = $doctorRegResult.Data.user.profileId
    Write-Success "Doctor registered - ID: $doctorId, Token obtained"
}

# Test 2: Register Patient
Write-Info "`nTest 2: Register Patient"
$patientPhone = "+254798765" + (Get-Random -Minimum 100 -Maximum 999)
$registerPatientBody = @{
    phone = $patientPhone
    password = "Patient@123"
    role = "Patient"
    email = "patient$((Get-Random -Minimum 100 -Maximum 999))@test.com"
    fullName = "Test Patient"
} | ConvertTo-Json

$patientRegResult = Test-Endpoint `
    -Name "Register Patient" `
    -Method "POST" `
    -Endpoint "/api/auth/register" `
    -Body $registerPatientBody `
    -ExpectedStatus 201

$patientToken = $null
$patientId = $null

if ($patientRegResult.Success -and $patientRegResult.Data) {
    $patientToken = $patientRegResult.Data.accessToken
    $patientId = $patientRegResult.Data.user.id
    Write-Success "Patient registered - ID: $patientId, Token obtained"
}

# Test 3: Login Doctor (using pre-seeded account)
Write-Info "`nTest 3: Login Doctor (Pre-seeded)"
$loginDoctorBody = @{
    phone = "9876543210"
    password = "Doctor@123"
} | ConvertTo-Json

$loginResult = Test-Endpoint `
    -Name "Login Doctor" `
    -Method "POST" `
    -Endpoint "/api/auth/login" `
    -Body $loginDoctorBody `
    -ExpectedStatus 200

# Test 4: Get Doctor Profile
if ($doctorToken) {
    Write-Info "`nTest 4: Get Doctor Profile"
    Test-Endpoint `
        -Name "Get Profile (Authenticated)" `
        -Method "GET" `
        -Endpoint "/api/auth/profile" `
        -Headers @{ "Authorization" = "Bearer $doctorToken" } `
        -ExpectedStatus 200
}

# Test 5: Invalid Login
Write-Info "`nTest 5: Invalid Login"
$invalidLoginBody = @{
    phone = "+254700000000"
    password = "WrongPassword"
} | ConvertTo-Json

Test-Endpoint `
    -Name "Login with Invalid Credentials" `
    -Method "POST" `
    -Endpoint "/api/auth/login" `
    -Body $invalidLoginBody `
    -ExpectedStatus 401

# ==============================================================================
# 2. PATIENTS CONTROLLER TESTS
# ==============================================================================

Write-Section "PATIENTS CONTROLLER"

$createdPatientId = $null

if ($doctorToken) {
    # Test 6: Create Patient (as Doctor)
    Write-Info "Test 6: Create Patient"
    $createPatientBody = @{
        phone = "+254711" + (Get-Random -Minimum 100000 -Maximum 999999)
        fullName = "Shadow Patient"
        dateOfBirth = "1985-06-15"
        gender = "Male"
        bloodGroup = "O+"
        emergencyContact = "+254722000000"
        latitude = -1.2921
        longitude = 36.8219
    } | ConvertTo-Json
    
    $patientCreateResult = Test-Endpoint `
        -Name "Create Patient (Shadow Account)" `
        -Method "POST" `
        -Endpoint "/api/patients" `
        -Body $createPatientBody `
        -Headers @{ "Authorization" = "Bearer $doctorToken" } `
        -ExpectedStatus 201
    
    if ($patientCreateResult.Success -and $patientCreateResult.Data) {
        $createdPatientId = $patientCreateResult.Data.id
        Write-Success "Patient created - ID: $createdPatientId"
    }
    
    # Test 7: Get Patient by ID
    if ($createdPatientId) {
        Write-Info "`nTest 7: Get Patient by ID"
        Test-Endpoint `
            -Name "Get Patient Details" `
            -Method "GET" `
            -Endpoint "/api/patients/$createdPatientId" `
            -Headers @{ "Authorization" = "Bearer $doctorToken" } `
            -ExpectedStatus 200
    }
    
    # Test 8: Search Patients
    Write-Info "`nTest 8: Search Patients"
    Test-Endpoint `
        -Name "Search Patients" `
        -Method "GET" `
        -Endpoint "/api/patients/search?query=254711" `
        -Headers @{ "Authorization" = "Bearer $doctorToken" } `
        -ExpectedStatus 200
    
    # Test 9: Update Patient
    if ($createdPatientId) {
        Write-Info "`nTest 9: Update Patient"
        $updatePatientBody = @{
            fullName = "Shadow Patient Updated"
            bloodGroup = "A+"
        } | ConvertTo-Json
        
        Test-Endpoint `
            -Name "Update Patient" `
            -Method "PUT" `
            -Endpoint "/api/patients/$createdPatientId" `
            -Body $updatePatientBody `
            -Headers @{ "Authorization" = "Bearer $doctorToken" } `
            -ExpectedStatus 200
    }
}

# ==============================================================================
# 3. CONSULTATIONS CONTROLLER TESTS
# ==============================================================================

Write-Section "CONSULTATIONS CONTROLLER"

$createdConsultationId = $null

if ($doctorToken -and $createdPatientId) {
    # Test 10: Create Consultation
    Write-Info "Test 10: Create Consultation"
    $createConsultationBody = @{
        patientId = $createdPatientId
        originalImageUrl = "https://storage.googleapis.com/test-bucket/consultation-123.jpg"
        mongoDocumentId = "60d5f" + (Get-Random -Minimum 10000000 -Maximum 99999999)
        summaryTags = @("fever", "headache", "prescription")
        confidenceScore = 0.92
    } | ConvertTo-Json
    
    $consultationResult = Test-Endpoint `
        -Name "Create Consultation" `
        -Method "POST" `
        -Endpoint "/api/consultations" `
        -Body $createConsultationBody `
        -Headers @{ "Authorization" = "Bearer $doctorToken" } `
        -ExpectedStatus 201
    
    if ($consultationResult.Success -and $consultationResult.Data) {
        $createdConsultationId = $consultationResult.Data.id
        Write-Success "Consultation created - ID: $createdConsultationId"
    }
    
    # Test 11: Get Consultation by ID
    if ($createdConsultationId) {
        Write-Info "`nTest 11: Get Consultation by ID"
        Test-Endpoint `
            -Name "Get Consultation Details" `
            -Method "GET" `
            -Endpoint "/api/consultations/$createdConsultationId" `
            -Headers @{ "Authorization" = "Bearer $doctorToken" } `
            -ExpectedStatus 200
    }
    
    # Test 12: List Consultations
    Write-Info "`nTest 12: List Consultations"
    Test-Endpoint `
        -Name "List All Consultations" `
        -Method "GET" `
        -Endpoint "/api/consultations?page=1&pageSize=10" `
        -Headers @{ "Authorization" = "Bearer $doctorToken" } `
        -ExpectedStatus 200
    
    # Test 13: Search by Tags
    Write-Info "`nTest 13: Search Consultations by Tags"
    Test-Endpoint `
        -Name "Search by Tags" `
        -Method "GET" `
        -Endpoint "/api/consultations/search?tags=fever,headache" `
        -Headers @{ "Authorization" = "Bearer $doctorToken" } `
        -ExpectedStatus 200
    
    # Test 14: Get Doctor Stats
    if ($doctorProfileId) {
        Write-Info "`nTest 14: Get Doctor Statistics"
        Test-Endpoint `
            -Name "Get Doctor Stats" `
            -Method "GET" `
            -Endpoint "/api/consultations/stats/doctor/$doctorProfileId" `
            -Headers @{ "Authorization" = "Bearer $doctorToken" } `
            -ExpectedStatus 200
    }
    
    # Test 15: Get Patient Consultations
    Write-Info "`nTest 15: Get Patient Consultations"
    Test-Endpoint `
        -Name "Get Patient Consultation History" `
        -Method "GET" `
        -Endpoint "/api/patients/$createdPatientId/consultations" `
        -Headers @{ "Authorization" = "Bearer $doctorToken" } `
        -ExpectedStatus 200
}

# ==============================================================================
# 4. PRESCRIPTIONS CONTROLLER TESTS
# ==============================================================================

Write-Section "PRESCRIPTIONS CONTROLLER"

$createdPrescriptionId = $null

if ($doctorToken -and $createdConsultationId) {
    # Test 16: Create Prescription
    Write-Info "Test 16: Create Prescription"
    $createPrescriptionBody = @{
        consultationId = $createdConsultationId
        mongoDocumentId = "60d5p" + (Get-Random -Minimum 10000000 -Maximum 99999999)
    } | ConvertTo-Json
    
    $prescriptionResult = Test-Endpoint `
        -Name "Create Prescription" `
        -Method "POST" `
        -Endpoint "/api/prescriptions" `
        -Body $createPrescriptionBody `
        -Headers @{ "Authorization" = "Bearer $doctorToken" } `
        -ExpectedStatus 201
    
    if ($prescriptionResult.Success -and $prescriptionResult.Data) {
        $createdPrescriptionId = $prescriptionResult.Data.id
        Write-Success "Prescription created - ID: $createdPrescriptionId"
    }
    
    # Test 17: Get Prescription by ID
    if ($createdPrescriptionId) {
        Write-Info "`nTest 17: Get Prescription by ID"
        Test-Endpoint `
            -Name "Get Prescription Details" `
            -Method "GET" `
            -Endpoint "/api/prescriptions/$createdPrescriptionId" `
            -Headers @{ "Authorization" = "Bearer $doctorToken" } `
            -ExpectedStatus 200
    }
    
    # Test 18: List Prescriptions
    Write-Info "`nTest 18: List Prescriptions"
    Test-Endpoint `
        -Name "List All Prescriptions" `
        -Method "GET" `
        -Endpoint "/api/prescriptions?page=1&pageSize=10" `
        -Headers @{ "Authorization" = "Bearer $doctorToken" } `
        -ExpectedStatus 200
    
    # Test 19: Get Patient Prescriptions
    if ($createdPatientId) {
        Write-Info "`nTest 19: Get Patient Prescriptions"
        Test-Endpoint `
            -Name "Get Patient's Prescription List" `
            -Method "GET" `
            -Endpoint "/api/prescriptions/patient/$createdPatientId" `
            -Headers @{ "Authorization" = "Bearer $doctorToken" } `
            -ExpectedStatus 200
    }
    
    # Test 20: Update Prescription Status
    if ($createdPrescriptionId) {
        Write-Info "`nTest 20: Update Prescription Status"
        $updateStatusBody = @{
            status = "SharedWithPharmacy"
        } | ConvertTo-Json
        
        Test-Endpoint `
            -Name "Update Prescription Status" `
            -Method "PATCH" `
            -Endpoint "/api/prescriptions/$createdPrescriptionId/status" `
            -Body $updateStatusBody `
            -Headers @{ "Authorization" = "Bearer $doctorToken" } `
            -ExpectedStatus 200
    }
}

# ==============================================================================
# TEST SUMMARY
# ==============================================================================

Write-Host "`n╔═══════════════════════════════════════════════════════════════╗" -ForegroundColor Magenta
Write-Host "║                      TEST SUMMARY                             ║" -ForegroundColor Magenta
Write-Host "╚═══════════════════════════════════════════════════════════════╝`n" -ForegroundColor Magenta

Write-Host "Total Tests:  " -NoNewline
Write-Host $testResults.Total -ForegroundColor White

Write-Host "Passed:       " -NoNewline
Write-Host $testResults.Passed -ForegroundColor Green

Write-Host "Failed:       " -NoNewline
Write-Host $testResults.Failed -ForegroundColor Red

Write-Host "Success Rate: " -NoNewline
if ($testResults.Total -gt 0) {
    $successRate = [math]::Round(($testResults.Passed / $testResults.Total) * 100, 2)
    if ($successRate -ge 90) {
        Write-Host "$successRate%" -ForegroundColor Green
    } elseif ($successRate -ge 70) {
        Write-Host "$successRate%" -ForegroundColor Yellow
    } else {
        Write-Host "$successRate%" -ForegroundColor Red
    }
} else {
    Write-Host "N/A" -ForegroundColor Gray
}

Write-Host "`n"

# Exit with appropriate code
if ($testResults.Failed -eq 0) {
    exit 0
} else {
    exit 1
}
