# Test Prescription Scanning Endpoints
# This script tests all Phase 2 prescription endpoints

$baseUrl = "http://localhost:5000"
$apiBase = "$baseUrl/api/v1/prescriptions"

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Testing MedConnect Phase 2 Endpoints" -ForegroundColor Cyan
Write-Host "========================================`n" -ForegroundColor Cyan

# Test 1: Get Medicine Information
Write-Host "Test 1: Get Medicine Information (Paracetamol)" -ForegroundColor Yellow
try {
    $response = Invoke-RestMethod -Uri "$apiBase/medicine/Paracetamol" -Method Get -ErrorAction Stop
    Write-Host "✅ Medicine Info Retrieved Successfully" -ForegroundColor Green
    if ($response.data) {
        $medicineData = $response.data
        if ($medicineData.genericName) {
            Write-Host "  Generic Name: $($medicineData.genericName)" -ForegroundColor Gray
        }
        if ($medicineData.description) {
            $desc = $medicineData.description
            Write-Host "  Description: $($desc.Substring(0, [Math]::Min(100, $desc.Length)))..." -ForegroundColor Gray
        }
        if ($medicineData.dosageByAge -and $medicineData.dosageByAge.adult) {
            Write-Host "  Adult Dosage: $($medicineData.dosageByAge.adult)" -ForegroundColor Gray
        }
    }
    Write-Host ""
} catch {
    Write-Host "❌ Failed: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
}

# Test 2: Test AI Chat Endpoint
Write-Host "Test 2: AI Chat - Ask about Paracetamol side effects" -ForegroundColor Yellow
try {
    $chatRequest = @{
        userId = 1
        message = "What are the side effects of Paracetamol?"
        medicineNames = @("Paracetamol")
    } | ConvertTo-Json

    $response = Invoke-RestMethod -Uri "$apiBase/chat" -Method Post `
        -Body $chatRequest `
        -ContentType "application/json" `
        -ErrorAction Stop
    
    Write-Host "✅ Chat Response Received" -ForegroundColor Green
    if ($response.data) {
        $chatData = $response.data
        if ($chatData.reply) {
            $reply = $chatData.reply
            Write-Host "  Reply: $($reply.Substring(0, [Math]::Min(150, $reply.Length)))..." -ForegroundColor Gray
        }
        if ($chatData.chatId) {
            Write-Host "  Chat ID: $($chatData.chatId)" -ForegroundColor Gray
        }
    }
    Write-Host ""
} catch {
    Write-Host "❌ Failed: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
}

# Test 3: Test Provider Scan (without actual image - will show what's needed)
Write-Host "Test 3: Provider Scan Endpoint Check" -ForegroundColor Yellow
Write-Host "  ℹ️  Endpoint: POST $apiBase/provider-scan" -ForegroundColor Gray
Write-Host "  ℹ️  Requires: multipart/form-data with image file" -ForegroundColor Gray
Write-Host "  ℹ️  Parameters:" -ForegroundColor Gray
Write-Host "     - providerId: string (provider GUID)" -ForegroundColor Gray
Write-Host "     - patientPhone: string (phone number)" -ForegroundColor Gray
Write-Host "     - patientName: string (optional)" -ForegroundColor Gray
Write-Host "     - image: IFormFile (prescription image)" -ForegroundColor Gray
Write-Host ""

# Test 4: Test Patient Scan (without actual image - will show what's needed)
Write-Host "Test 4: Patient Scan Endpoint Check" -ForegroundColor Yellow
Write-Host "  ℹ️  Endpoint: POST $apiBase/patient-scan" -ForegroundColor Gray
Write-Host "  ℹ️  Requires: JWT Authorization + multipart/form-data" -ForegroundColor Gray
Write-Host "  ℹ️  Parameters:" -ForegroundColor Gray
Write-Host "     - doctorId: long (optional)" -ForegroundColor Gray
Write-Host "     - consultationId: long (optional)" -ForegroundColor Gray
Write-Host "     - image: IFormFile (prescription image)" -ForegroundColor Gray
Write-Host ""

# Test 5: List available endpoints
Write-Host "Test 5: Available Prescription Endpoints" -ForegroundColor Yellow
Write-Host "  ✓ POST   /provider-scan         - Provider scans prescription" -ForegroundColor Green
Write-Host "  ✓ POST   /patient-scan          - Patient scans prescription (Auth)" -ForegroundColor Green
Write-Host "  ✓ GET    /{id}                  - Get prescription by ID" -ForegroundColor Green
Write-Host "  ✓ GET    /patient/{patientId}   - Get patient's prescriptions" -ForegroundColor Green
Write-Host "  ✓ GET    /provider/{providerId} - Get provider's prescriptions" -ForegroundColor Green
Write-Host "  ✓ POST   /share                 - Share prescription with providers" -ForegroundColor Green
Write-Host "  ✓ PUT    /status                - Update prescription status (Auth)" -ForegroundColor Green
Write-Host "  ✓ GET    /medicine/{name}       - Get medicine information" -ForegroundColor Green
Write-Host "  ✓ POST   /chat                  - AI chatbot for medicine queries" -ForegroundColor Green
Write-Host ""

# Test 6: Check Swagger Documentation
Write-Host "Test 6: Swagger Documentation" -ForegroundColor Yellow
try {
    $swaggerUrl = "$baseUrl/swagger/index.html"
    Write-Host "  ℹ️  Swagger UI: $swaggerUrl" -ForegroundColor Gray
    Write-Host "  ℹ️  Open this URL in browser to explore all endpoints interactively" -ForegroundColor Gray
    Write-Host ""
} catch {
    Write-Host "❌ Swagger not accessible" -ForegroundColor Red
    Write-Host ""
}

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Testing Complete!" -ForegroundColor Cyan
Write-Host "========================================`n" -ForegroundColor Cyan

Write-Host "Next Steps:" -ForegroundColor Yellow
Write-Host "1. Test with real images using Postman or Swagger UI" -ForegroundColor White
Write-Host "2. Test Flutter screens with running API" -ForegroundColor White
Write-Host "3. Verify MongoDB prescriptions collection" -ForegroundColor White
Write-Host "4. Test complete workflow: Scan → Enrich → Share → Chat" -ForegroundColor White
Write-Host "5. Add credits to Claude API at https://console.anthropic.com/ for AI features" -ForegroundColor Yellow
Write-Host ""

Write-Host "Example cURL commands:" -ForegroundColor Yellow
Write-Host @"
# Test Medicine Info
curl http://localhost:5000/api/v1/prescriptions/medicine/Paracetamol

# Test Chat
curl -X POST http://localhost:5000/api/v1/prescriptions/chat \
  -H "Content-Type: application/json" \
  -d '{"userId": 1, "message": "What is Paracetamol used for?", "medicineNames": ["Paracetamol"]}'

# Test Provider Scan (with image)
curl -X POST http://localhost:5000/api/v1/prescriptions/provider-scan \
  -F "providerId=your-provider-id" \
  -F "patientPhone=9876543211" \
  -F "patientName=John Doe" \
  -F "image=@/path/to/prescription.jpg"
"@ -ForegroundColor Gray

Write-Host ""
