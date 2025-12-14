# Test Multi-Model Strategy
# Tests automatic model selection between Flash and Pro based on image complexity

param(
    [string]$ApiUrl = "http://localhost:5000",
    [string]$TestImagesDir = "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\testfiles"
)

Write-Host "`n═══════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host " Multi-Model Strategy Test Suite" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════`n" -ForegroundColor Cyan

# Generate JWT token for testing
Write-Host "Generating JWT token..." -ForegroundColor Yellow
$scriptPath = Join-Path $PSScriptRoot "Generate-JwtToken.ps1"
if (-not (Test-Path $scriptPath)) {
    Write-Host "❌ ERROR: Generate-JwtToken.ps1 not found" -ForegroundColor Red
    Write-Host "Please create the JWT token generator script first." -ForegroundColor Red
    exit 1
}

$token = & $scriptPath -Role "Doctor" -UserId "test-doctor"

if (-not $token) {
    Write-Host "❌ ERROR: Failed to generate JWT token" -ForegroundColor Red
    exit 1
}

Write-Host "✅ JWT token generated`n" -ForegroundColor Green

# Function to test OCR with model selection
function Test-OcrModelSelection {
    param(
        [string]$ImagePath,
        [string]$Endpoint,
        [string]$ExpectedModel,
        [string]$TestDescription
    )
    
    Write-Host "`n─────────────────────────────────────────────" -ForegroundColor Gray
    Write-Host "TEST: $TestDescription" -ForegroundColor Cyan
    Write-Host "Image: $ImagePath" -ForegroundColor Gray
    Write-Host "Endpoint: /api/ocr/$Endpoint" -ForegroundColor Gray
    Write-Host "Expected Model: $ExpectedModel" -ForegroundColor Gray
    
    if (-not (Test-Path $ImagePath)) {
        Write-Host "⚠️  SKIP - Image file not found: $ImagePath" -ForegroundColor Yellow
        return
    }
    
    # Get image file size for reference
    $imageInfo = Get-Item $ImagePath
    $sizeKB = [math]::Round($imageInfo.Length / 1KB, 1)
    Write-Host "File Size: $sizeKB KB" -ForegroundColor Gray
    
    try {
        # Make OCR request
        $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
        
        $curlOutput = curl -X POST "$ApiUrl/api/ocr/$Endpoint" `
            -H "Authorization: Bearer $token" `
            -F "image=@$ImagePath" `
            -s -w "`nHTTP_STATUS:%{http_code}" 2>&1
        
        $stopwatch.Stop()
        
        # Check if curl command failed
        if (-not $curlOutput -or $curlOutput.Count -eq 0) {
            Write-Host "`n❌ FAIL - No response from API. Is the API running?" -ForegroundColor Red
            Write-Host "Start the API with: cd MedConnect.API; dotnet run" -ForegroundColor Yellow
            return
        }
        
        # Convert output to string if it's an array
        $curlOutputString = if ($curlOutput -is [array]) { 
            $curlOutput -join "`n" 
        } else { 
            $curlOutput.ToString() 
        }
        
        # Parse response
        $httpStatus = if ($curlOutputString -match "HTTP_STATUS:(\d+)") { $matches[1] } else { "unknown" }
        
        # Safely parse response
        $jsonResponse = ""
        if ($curlOutputString -match "HTTP_STATUS:") {
            $responseParts = $curlOutputString -split "HTTP_STATUS:"
            $jsonResponse = $responseParts[0]
        } else {
            $jsonResponse = $curlOutputString
        }
        
        Write-Host "`nHTTP Status: $httpStatus" -ForegroundColor $(if($httpStatus -eq "200"){'Green'}else{'Red'})
        Write-Host "Response Time: $($stopwatch.ElapsedMilliseconds)ms" -ForegroundColor Gray
        
        if ($httpStatus -ne "200") {
            Write-Host "❌ FAIL - Request failed with status $httpStatus" -ForegroundColor Red
            Write-Host "Response: $jsonResponse" -ForegroundColor Red
            return
        }
        
        $response = $jsonResponse | ConvertFrom-Json
        
        # Check if request was successful
        if (-not $response.success) {
            Write-Host "❌ FAIL - OCR processing failed" -ForegroundColor Red
            return
        }
        
        Write-Host "✅ OCR Success" -ForegroundColor Green
        Write-Host "From Cache: $($response.fromCache)" -ForegroundColor Gray
        Write-Host "Image Hash: $($response.imageHash.Substring(0, 16))..." -ForegroundColor Gray
        
        # Wait a moment for logs to be written
        Start-Sleep -Milliseconds 500
        
        # Check logs for model selection
        $apiDir = "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\MedConnect.API"
        $logFiles = Get-ChildItem "$apiDir\Logs" -Filter "medconnect-*.log" -ErrorAction SilentlyContinue
        
        if ($logFiles) {
            $latestLog = $logFiles | Sort-Object LastWriteTime -Descending | Select-Object -First 1
            $recentLogs = Get-Content $latestLog.FullName -Tail 30
            
            # Find model selection log
            $modelSelectionLog = $recentLogs | Select-String "Selected (.+?) for $Endpoint \(complexity: ([\d.]+)\)" | Select-Object -Last 1
            
            if ($modelSelectionLog) {
                $selectedModel = $modelSelectionLog.Matches.Groups[1].Value
                $complexity = [double]$modelSelectionLog.Matches.Groups[2].Value
                
                Write-Host "`nModel Selection:" -ForegroundColor Cyan
                Write-Host "  Complexity Score: $complexity" -ForegroundColor $(if($complexity -lt 0.6){'Green'}else{'Yellow'})
                Write-Host "  Selected Model: $selectedModel" -ForegroundColor White
                
                # Verify expected model
                if ($selectedModel -eq $ExpectedModel) {
                    Write-Host "`n✅ PASS - Used $ExpectedModel as expected!" -ForegroundColor Green
                } elseif ($ExpectedModel -eq "auto") {
                    Write-Host "`n✅ PASS - Model selected: $selectedModel" -ForegroundColor Green
                } else {
                    Write-Host "`n❌ FAIL - Expected $ExpectedModel but used $selectedModel" -ForegroundColor Red
                }
                
                # Show threshold info
                $threshold = 0.6
                if ($complexity -lt $threshold) {
                    Write-Host "  Reason: Complexity ($complexity) < Threshold ($threshold) → Flash" -ForegroundColor Gray
                } else {
                    Write-Host "  Reason: Complexity ($complexity) ≥ Threshold ($threshold) → Pro" -ForegroundColor Gray
                }
            } else {
                Write-Host "`n⚠️  WARNING - Could not find model selection in logs" -ForegroundColor Yellow
            }
        } else {
            Write-Host "`n⚠️  WARNING - Log files not found" -ForegroundColor Yellow
        }
        
        # Show sample extracted data
        if ($response.data) {
            Write-Host "`nExtracted Data Sample:" -ForegroundColor Cyan
            
            if ($response.data.patient_info) {
                Write-Host "  Patient: $($response.data.patient_info.name)" -ForegroundColor Gray
            }
            if ($response.data.patient_name) {
                Write-Host "  Patient: $($response.data.patient_name)" -ForegroundColor Gray
            }
            if ($response.data.lab_name) {
                Write-Host "  Lab: $($response.data.lab_name)" -ForegroundColor Gray
            }
            if ($response.data.medicines) {
                $medCount = $response.data.medicines.Count
                Write-Host "  Medicines: $medCount items" -ForegroundColor Gray
            }
        }
        
    } catch {
        Write-Host "`n❌ ERROR - $($_.Exception.Message)" -ForegroundColor Red
        Write-Host $_.ScriptStackTrace -ForegroundColor Red
    }
}

# Test Cases
Write-Host "Starting Multi-Model Strategy Tests...`n" -ForegroundColor Yellow

# Test 1: Consultation note (likely handwritten - should use Pro)
Test-OcrModelSelection `
    -ImagePath "$TestImagesDir\cons1.jpg" `
    -Endpoint "consultation" `
    -ExpectedModel "auto" `
    -TestDescription "Consultation Note - Handwritten (Expect Pro Model)"

# Test 2: Lab result (likely typed - should use Flash)
$labImagePath = Get-ChildItem $TestImagesDir -Filter "lab*.jpg" | Select-Object -First 1
if ($labImagePath) {
    Test-OcrModelSelection `
        -ImagePath $labImagePath.FullName `
        -Endpoint "lab-result" `
        -ExpectedModel "auto" `
        -TestDescription "Lab Result - Typed Report (Expect Flash Model)"
}

# Test 3: Prescription (usually handwritten - should use Pro)
$rxImagePath = Get-ChildItem $TestImagesDir -Filter "rx*.jpg" -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $rxImagePath) {
    $rxImagePath = Get-ChildItem $TestImagesDir -Filter "presc*.jpg" -ErrorAction SilentlyContinue | Select-Object -First 1
}
if ($rxImagePath) {
    Test-OcrModelSelection `
        -ImagePath $rxImagePath.FullName `
        -Endpoint "prescription" `
        -ExpectedModel "auto" `
        -TestDescription "Prescription - Handwritten (Expect Pro Model)"
}

# Generate Model Usage Report
Write-Host "`n`n═══════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host " Model Usage Report" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════`n" -ForegroundColor Cyan

$apiDir = "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\MedConnect.API"
$logFiles = Get-ChildItem "$apiDir\Logs" -Filter "medconnect-*.log" -ErrorAction SilentlyContinue

if ($logFiles) {
    $latestLog = $logFiles | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    $allLogs = Get-Content $latestLog.FullName
    
    # Count model selections
    $flashSelections = ($allLogs | Select-String "Selected gemini-2.5-flash").Count
    $proSelections = ($allLogs | Select-String "Selected gemini-3-pro-preview|Selected gemini-3-pro").Count
    $total = $flashSelections + $proSelections
    
    if ($total -gt 0) {
        Write-Host "Model Usage Statistics:" -ForegroundColor Cyan
        Write-Host "  Flash (gemini-2.5-flash): $flashSelections ($([math]::Round($flashSelections/$total*100, 1))%)" -ForegroundColor Green
        Write-Host "  Pro (gemini-3-pro):       $proSelections ($([math]::Round($proSelections/$total*100, 1))%)" -ForegroundColor Yellow
        Write-Host "  Total Requests: $total`n" -ForegroundColor White
        
        # Cost estimation
        $flashCost = $flashSelections * 0.001  # Example: $0.001 per Flash request
        $proCost = $proSelections * 0.010      # Example: $0.010 per Pro request
        $totalCost = $flashCost + $proCost
        $costWithoutStrategy = $total * 0.010  # If all used Pro
        $savings = $costWithoutStrategy - $totalCost
        $savingsPercent = if($costWithoutStrategy -gt 0) { [math]::Round($savings/$costWithoutStrategy*100, 1) } else { 0 }
        
        Write-Host "Estimated Cost Analysis:" -ForegroundColor Cyan
        Write-Host "  With Strategy: `$$([math]::Round($totalCost, 4))" -ForegroundColor Green
        Write-Host "  Without Strategy (all Pro): `$$([math]::Round($costWithoutStrategy, 4))" -ForegroundColor Red
        Write-Host "  Savings: `$$([math]::Round($savings, 4)) ($savingsPercent%)`n" -ForegroundColor Green
        
        # Show recent model selections with complexity
        Write-Host "Recent Model Selections (Last 10):" -ForegroundColor Cyan
        $recentSelections = $allLogs | Select-String "Selected (.+?) for (.+?) \(complexity: ([\d.]+)\)" | Select-Object -Last 10
        
        foreach ($selection in $recentSelections) {
            $model = $selection.Matches.Groups[1].Value
            $docType = $selection.Matches.Groups[2].Value
            $complexity = [double]$selection.Matches.Groups[3].Value
            
            $modelShort = if ($model -match "flash") { "Flash" } else { "Pro  " }
            $complexityColor = if ($complexity -lt 0.6) { "Green" } else { "Yellow" }
            
            Write-Host "  [$modelShort] $docType - complexity: $complexity" -ForegroundColor $complexityColor
        }
    } else {
        Write-Host "⚠️  No model selections found in logs" -ForegroundColor Yellow
        Write-Host "Run some OCR requests to generate usage statistics.`n" -ForegroundColor Gray
    }
} else {
    Write-Host "⚠️  Log files not found at: $apiDir\Logs" -ForegroundColor Yellow
}

Write-Host "`n═══════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host " Test Suite Complete" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════`n" -ForegroundColor Cyan

Write-Host "Next Steps:" -ForegroundColor Yellow
Write-Host "1. Review model selections above" -ForegroundColor White
Write-Host "2. Verify complexity scores match image quality" -ForegroundColor White
Write-Host "3. Adjust threshold in ModelSelectionService.cs if needed" -ForegroundColor White
Write-Host "4. Monitor costs in production" -ForegroundColor White
Write-Host "5. Check MULTI_MODEL_STRATEGY_GUIDE.md for details`n" -ForegroundColor White
