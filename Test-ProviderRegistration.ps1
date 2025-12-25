# Test-ProviderRegistration.ps1
# Test the Provider registration endpoint

param(
    [string]$BaseUrl = "http://localhost:5000"
)

Write-Host "🧪 Testing Provider Registration" -ForegroundColor Cyan
Write-Host "API URL: $BaseUrl/api/v1/providers/register" -ForegroundColor Gray
Write-Host ""

# Sample provider registration data
$providerData = @{
    businessName = "Apollo Pharmacy - Jayanagar"
    businessType = "Pharmacy"
    email = "apollo.jayanagar@medconnect.test"
    phone = "9876543220"
    password = "Apollo@123"
    address = "123, 9th Main Road, Jayanagar 4th Block"
    city = "Bengaluru"
    state = "Karnataka"
    pincode = "560041"
    latitude = 12.9252
    longitude = 77.5946
    licenseNumber = "KA-BLR-PHARM-2024-001"
    gstNumber = "29ABCDE1234F1Z5"
} | ConvertTo-Json

Write-Host "📋 Registration Data:" -ForegroundColor Cyan
Write-Host $providerData -ForegroundColor White
Write-Host ""

try {
    Write-Host "📡 Sending registration request..." -ForegroundColor Yellow
    
    $response = Invoke-RestMethod -Uri "$BaseUrl/api/v1/providers/register" `
        -Method POST `
        -ContentType "application/json" `
        -Body $providerData `
        -ErrorAction Stop
    
    Write-Host "✅ Registration successful!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Provider Details:" -ForegroundColor Cyan
    Write-Host "  ID: $($response.data.id)" -ForegroundColor White
    Write-Host "  Business Name: $($response.data.businessName)" -ForegroundColor White
    Write-Host "  Type: $($response.data.businessType)" -ForegroundColor White
    Write-Host "  Status: $($response.data.verificationStatus)" -ForegroundColor White
    Write-Host "  Email: $($response.data.email)" -ForegroundColor White
    Write-Host "  Phone: $($response.data.phone)" -ForegroundColor White
    Write-Host "  City: $($response.data.city), $($response.data.state)" -ForegroundColor White
    Write-Host ""
    Write-Host "Message: $($response.message)" -ForegroundColor Green
    
    # Save Provider ID for future tests
    $response.data.id | Out-File -FilePath ".\test-provider-id.txt" -Force
    Write-Host ""
    Write-Host "💾 Provider ID saved to test-provider-id.txt" -ForegroundColor Gray
}
catch {
    Write-Host "❌ Registration failed!" -ForegroundColor Red
    Write-Host ""
    
    if ($_.Exception.Response) {
        $statusCode = $_.Exception.Response.StatusCode.value__
        Write-Host "Status Code: $statusCode" -ForegroundColor Red
        
        try {
            $errorStream = $_.Exception.Response.GetResponseStream()
            $reader = New-Object System.IO.StreamReader($errorStream)
            $errorBody = $reader.ReadToEnd()
            $errorData = $errorBody | ConvertFrom-Json
            
            Write-Host "Error Details:" -ForegroundColor Red
            Write-Host $errorData.message -ForegroundColor Yellow
            
            if ($errorData.errors) {
                Write-Host ""
                Write-Host "Validation Errors:" -ForegroundColor Red
                $errorData.errors.PSObject.Properties | ForEach-Object {
                    Write-Host "  $($_.Name): $($_.Value -join ', ')" -ForegroundColor Yellow
                }
            }
        }
        catch {
            Write-Host "Raw Error: $($_.Exception.Message)" -ForegroundColor Yellow
        }
    }
    else {
        Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Yellow
    }
    
    Write-Host ""
    Write-Host "Possible causes:" -ForegroundColor Gray
    Write-Host "  1. API is not running on $BaseUrl" -ForegroundColor Gray
    Write-Host "  2. Database connection issue" -ForegroundColor Gray
    Write-Host "  3. Provider with this phone/email already exists" -ForegroundColor Gray
    exit 1
}
