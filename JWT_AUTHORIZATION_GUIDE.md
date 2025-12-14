# JWT Authorization Testing Guide

## Overview
This guide explains how to test the MedConnect OCR API with JWT (JSON Web Token) authentication after enabling the `[Authorize]` attributes.

---

## 1. Understanding JWT Authorization

### Roles in MedConnect OCR API
- **Doctor** - Can access all OCR endpoints (consultation, lab-result, prescription)
- **Admin** - Can access all OCR endpoints
- **Pharmacy** - Can access prescription endpoints only

### Protected Endpoints
| Endpoint | Required Roles |
|----------|----------------|
| POST /api/ocr/consultation | Doctor, Admin |
| POST /api/ocr/lab-result | Doctor, Admin |
| POST /api/ocr/prescription | Doctor, Admin, Pharmacy |
| POST /api/ocr/batch/consultation | Doctor, Admin |
| POST /api/ocr/batch/lab-result | Doctor, Admin |
| POST /api/ocr/batch/prescription | Doctor, Admin, Pharmacy |
| GET /api/ocr/export/* | No auth (cached data only) |
| GET /api/ocr/health | No auth (public) |

---

## 2. Generate JWT Token

### Method 1: Using PowerShell Script

Save this as `Generate-JwtToken.ps1`:

```powershell
param(
    [string]$UserId = "doctor-001",
    [string]$Email = "doctor@medconnect.com",
    [string]$Role = "Doctor",
    [int]$ExpirationMinutes = 30
)

function ConvertTo-Base64UrlEncode {
    param([string]$input)
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($input)
    $base64 = [Convert]::ToBase64String($bytes)
    return $base64.TrimEnd('=').Replace('+', '-').Replace('/', '_')
}

function New-JwtToken {
    param(
        [string]$UserId,
        [string]$Email,
        [string]$Role,
        [string]$SecretKey,
        [int]$ExpirationMinutes
    )
    
    # Header
    $header = @{
        alg = "HS256"
        typ = "JWT"
    } | ConvertTo-Json -Compress
    
    # Payload
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $exp = $now + ($ExpirationMinutes * 60)
    
    $payload = @{
        sub = $UserId
        email = $Email
        role = $Role
        "http://schemas.microsoft.com/ws/2008/06/identity/claims/role" = $Role
        nbf = $now
        exp = $exp
        iat = $now
        iss = "MedConnect.API"
        aud = "MedConnect.Mobile"
    } | ConvertTo-Json -Compress
    
    # Encode Header and Payload
    $headerEncoded = ConvertTo-Base64UrlEncode -input $header
    $payloadEncoded = ConvertTo-Base64UrlEncode -input $payload
    
    # Create Signature
    $message = "$headerEncoded.$payloadEncoded"
    $hmac = [System.Security.Cryptography.HMACSHA256]::new([System.Text.Encoding]::UTF8.GetBytes($SecretKey))
    $signature = $hmac.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($message))
    $signatureEncoded = [Convert]::ToBase64String($signature).TrimEnd('=').Replace('+', '-').Replace('/', '_')
    
    # Combine all parts
    return "$headerEncoded.$payloadEncoded.$signatureEncoded"
}

# Get secret key from appsettings.json
$appsettingsPath = "MedConnect.API\appsettings.json"
if (Test-Path $appsettingsPath) {
    $appsettings = Get-Content $appsettingsPath | ConvertFrom-Json
    $secretKey = $appsettings.Jwt.SecretKey
} else {
    $secretKey = "medconnect-jwt-dev-secret-key-2024-change-in-production-at-least-32-chars"
    Write-Warning "Using default secret key"
}

# Generate token
$token = New-JwtToken -UserId $UserId -Email $Email -Role $Role -SecretKey $secretKey -ExpirationMinutes $ExpirationMinutes

Write-Host "`n═══════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host " JWT Token Generated" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════`n" -ForegroundColor Cyan

Write-Host "User ID: $UserId"
Write-Host "Email: $Email"
Write-Host "Role: $Role"
Write-Host "Expires: $ExpirationMinutes minutes`n"

Write-Host "Token (copy this):" -ForegroundColor Yellow
Write-Host $token -ForegroundColor Green

Write-Host "`nToken copied to clipboard!" -ForegroundColor Cyan
Set-Clipboard -Value $token

Write-Host "`n═══════════════════════════════════════════════`n" -ForegroundColor Cyan

# Return token for piping
return $token
```

**Usage:**
```powershell
# Generate token for Doctor
.\Generate-JwtToken.ps1 -Role "Doctor" -Email "doctor@medconnect.com"

# Generate token for Admin
.\Generate-JwtToken.ps1 -Role "Admin" -Email "admin@medconnect.com"

# Generate token for Pharmacy
.\Generate-JwtToken.ps1 -Role "Pharmacy" -Email "pharmacy@medconnect.com"

# Custom expiration (2 hours)
.\Generate-JwtToken.ps1 -Role "Doctor" -ExpirationMinutes 120
```

### Method 2: Using Online JWT Generator

1. Go to https://jwt.io/
2. Select **HS256** algorithm
3. Enter payload:
```json
{
  "sub": "doctor-001",
  "email": "doctor@medconnect.com",
  "role": "Doctor",
  "http://schemas.microsoft.com/ws/2008/06/identity/claims/role": "Doctor",
  "nbf": 1734134400,
  "exp": 1734136200,
  "iat": 1734134400,
  "iss": "MedConnect.API",
  "aud": "MedConnect.Mobile"
}
```
4. Enter secret: `medconnect-jwt-dev-secret-key-2024-change-in-production-at-least-32-chars`
5. Copy generated token

---

## 3. Test with JWT Token

### Test Unauthorized Access (401)
```powershell
# Try without token - should fail with 401
curl -X POST http://localhost:5000/api/ocr/consultation `
  -F "image=@test.jpg" `
  -v

# Expected response: HTTP 401 Unauthorized
```

### Test with Valid Token (200)
```powershell
# Generate token
$token = .\Generate-JwtToken.ps1 -Role "Doctor"

# Test with Authorization header
curl -X POST http://localhost:5000/api/ocr/consultation `
  -H "Authorization: Bearer $token" `
  -F "image=@E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\testfiles\cons1.jpg" `
  -o result.json

# Expected response: HTTP 200 OK with OCR data
```

### Test Invalid Token (401)
```powershell
# Use fake token
$fakeToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.invalid.signature"

curl -X POST http://localhost:5000/api/ocr/consultation `
  -H "Authorization: Bearer $fakeToken" `
  -F "image=@test.jpg"

# Expected response: HTTP 401 Unauthorized
```

### Test Wrong Role (403)
```powershell
# Generate Pharmacy token (doesn't have access to consultation)
$pharmacyToken = .\Generate-JwtToken.ps1 -Role "Pharmacy"

curl -X POST http://localhost:5000/api/ocr/consultation `
  -H "Authorization: Bearer $pharmacyToken" `
  -F "image=@test.jpg"

# Expected response: HTTP 403 Forbidden
```

---

## 4. Complete Test Suite

Save this as `Test-JwtAuthorization.ps1`:

```powershell
param(
    [string]$ApiUrl = "http://localhost:5000",
    [string]$TestImage = "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\testfiles\cons1.jpg"
)

function Test-Endpoint {
    param(
        [string]$Url,
        [string]$Token,
        [string]$TestName,
        [int]$ExpectedStatus
    )
    
    Write-Host "`nTesting: $TestName" -ForegroundColor Cyan
    
    $headers = @{}
    if ($Token) {
        $headers["Authorization"] = "Bearer $Token"
    }
    
    try {
        $response = Invoke-WebRequest `
            -Uri $Url `
            -Method POST `
            -Headers $headers `
            -Form @{ image = Get-Item $TestImage } `
            -SkipHttpErrorCheck
        
        if ($response.StatusCode -eq $ExpectedStatus) {
            Write-Host "✅ PASS - Status: $($response.StatusCode)" -ForegroundColor Green
        } else {
            Write-Host "❌ FAIL - Expected: $ExpectedStatus, Got: $($response.StatusCode)" -ForegroundColor Red
        }
    } catch {
        Write-Host "❌ ERROR - $($_.Exception.Message)" -ForegroundColor Red
    }
}

Write-Host "`n═══════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host " JWT Authorization Test Suite" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════`n" -ForegroundColor Cyan

# Generate tokens
Write-Host "Generating test tokens..." -ForegroundColor Yellow
$doctorToken = .\Generate-JwtToken.ps1 -Role "Doctor" -UserId "test-doctor"
$adminToken = .\Generate-JwtToken.ps1 -Role "Admin" -UserId "test-admin"
$pharmacyToken = .\Generate-JwtToken.ps1 -Role "Pharmacy" -UserId "test-pharmacy"

Write-Host "`nStarting tests...`n" -ForegroundColor Yellow

# Test 1: No token (should fail 401)
Test-Endpoint `
    -Url "$ApiUrl/api/ocr/consultation" `
    -Token $null `
    -TestName "No Token - Should be 401" `
    -ExpectedStatus 401

# Test 2: Valid Doctor token (should pass 200)
Test-Endpoint `
    -Url "$ApiUrl/api/ocr/consultation" `
    -Token $doctorToken `
    -TestName "Doctor Token - Should be 200" `
    -ExpectedStatus 200

# Test 3: Valid Admin token (should pass 200)
Test-Endpoint `
    -Url "$ApiUrl/api/ocr/consultation" `
    -Token $adminToken `
    -TestName "Admin Token - Should be 200" `
    -ExpectedStatus 200

# Test 4: Pharmacy token on consultation (should fail 403)
Test-Endpoint `
    -Url "$ApiUrl/api/ocr/consultation" `
    -Token $pharmacyToken `
    -TestName "Pharmacy Token on Consultation - Should be 403" `
    -ExpectedStatus 403

# Test 5: Pharmacy token on prescription (should pass 200)
Test-Endpoint `
    -Url "$ApiUrl/api/ocr/prescription" `
    -Token $pharmacyToken `
    -TestName "Pharmacy Token on Prescription - Should be 200" `
    -ExpectedStatus 200

Write-Host "`n═══════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host " Test Suite Complete" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════`n" -ForegroundColor Cyan
```

**Run the test suite:**
```powershell
.\Test-JwtAuthorization.ps1
```

---

## 5. Using Postman

### Setup Collection
1. Create new collection "MedConnect OCR API"
2. Add authorization at collection level:
   - Type: **Bearer Token**
   - Token: `{{jwt_token}}`
3. Add environment variable `jwt_token`

### Generate Token via Pre-request Script
Add this to collection pre-request script:

```javascript
const CryptoJS = require('crypto-js');

// Configuration
const secretKey = 'medconnect-jwt-dev-secret-key-2024-change-in-production-at-least-32-chars';
const userId = 'doctor-001';
const email = 'doctor@medconnect.com';
const role = 'Doctor';

// Create header
const header = {
    alg: 'HS256',
    typ: 'JWT'
};

// Create payload
const now = Math.floor(Date.now() / 1000);
const payload = {
    sub: userId,
    email: email,
    role: role,
    'http://schemas.microsoft.com/ws/2008/06/identity/claims/role': role,
    nbf: now,
    exp: now + (30 * 60), // 30 minutes
    iat: now,
    iss: 'MedConnect.API',
    aud: 'MedConnect.Mobile'
};

// Encode
const headerEncoded = CryptoJS.enc.Base64url.stringify(CryptoJS.enc.Utf8.parse(JSON.stringify(header)));
const payloadEncoded = CryptoJS.enc.Base64url.stringify(CryptoJS.enc.Utf8.parse(JSON.stringify(payload)));

// Sign
const signature = CryptoJS.HmacSHA256(`${headerEncoded}.${payloadEncoded}`, secretKey);
const signatureEncoded = CryptoJS.enc.Base64url.stringify(signature);

// Create token
const token = `${headerEncoded}.${payloadEncoded}.${signatureEncoded}`;

// Set environment variable
pm.environment.set('jwt_token', token);
console.log('JWT token generated:', token);
```

---

## 6. Swagger UI with JWT

### Enable JWT in Swagger
The API already has JWT configured in Swagger. To use it:

1. Open Swagger UI: http://localhost:5000/swagger
2. Click **Authorize** button (🔒 icon)
3. Enter token in format: `Bearer YOUR_TOKEN_HERE`
4. Click **Authorize**
5. Close dialog
6. Test any endpoint - JWT will be included automatically

### Quick Test in Swagger
```powershell
# Generate token and open Swagger
$token = .\Generate-JwtToken.ps1 -Role "Doctor"
Write-Host "`nClick Authorize in Swagger and paste:" -ForegroundColor Yellow
Write-Host "Bearer $token" -ForegroundColor Green
Start-Process "http://localhost:5000/swagger"
```

---

## 7. Troubleshooting

### Issue: 401 Even with Valid Token
**Check:**
- Token format: Must be `Authorization: Bearer TOKEN` (with space)
- Secret key matches appsettings.json
- Token not expired (check `exp` claim)
- JWT authentication is enabled in Program.cs

**Debug:**
```powershell
# Decode token to check claims
$token = "YOUR_TOKEN_HERE"
$parts = $token.Split('.')
$payload = [System.Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($parts[1] + '=='))
$payload | ConvertFrom-Json | Format-List
```

### Issue: 403 Forbidden
**Check:**
- User role claim is correct
- Role matches endpoint requirements
- Role claim name: `http://schemas.microsoft.com/ws/2008/06/identity/claims/role`

### Issue: Token Expired
**Regenerate:**
```powershell
# Generate new token with longer expiration
$token = .\Generate-JwtToken.ps1 -Role "Doctor" -ExpirationMinutes 120
```

---

## 8. Production Considerations

### ⚠️ Before Deploying to Production

1. **Change Secret Key**
   ```json
   // appsettings.Production.json
   {
     "Jwt": {
       "SecretKey": "GENERATE_STRONG_RANDOM_KEY_AT_LEAST_64_CHARS_USE_OPENSSL_OR_AZURE_KEYVAULT"
     }
   }
   ```

2. **Use Azure Key Vault or AWS Secrets Manager**
   ```csharp
   // Program.cs
   builder.Configuration.AddAzureKeyVault(
       new Uri($"https://{keyVaultName}.vault.azure.net/"),
       new DefaultAzureCredential());
   ```

3. **Shorter Token Expiration**
   ```json
   {
     "Jwt": {
       "AccessTokenExpirationMinutes": 15,
       "RefreshTokenExpirationDays": 7
     }
   }
   ```

4. **Enable HTTPS Only**
   ```csharp
   app.UseHttpsRedirection();
   app.UseHsts();
   ```

5. **Add Rate Limiting**
   ```csharp
   builder.Services.AddRateLimiter(options => {
       options.AddFixedWindowLimiter("api", options => {
           options.PermitLimit = 100;
           options.Window = TimeSpan.FromMinutes(1);
       });
   });
   ```

---

## 9. Quick Reference Commands

```powershell
# Generate Doctor token
$token = .\Generate-JwtToken.ps1 -Role "Doctor"

# Test consultation endpoint
curl -X POST http://localhost:5000/api/ocr/consultation `
  -H "Authorization: Bearer $token" `
  -F "image=@test.jpg"

# Test batch endpoint
curl -X POST http://localhost:5000/api/ocr/batch/consultation `
  -H "Authorization: Bearer $token" `
  -F "images=@test1.jpg" `
  -F "images=@test2.jpg"

# Test export (no auth needed)
curl -X GET "http://localhost:5000/api/ocr/export/consultation/$imageHash/pdf"

# Health check (no auth needed)
curl -X GET http://localhost:5000/api/ocr/health
```

---

## Resources

- **JWT.io** - Token debugger: https://jwt.io/
- **JWT RFC** - Specification: https://tools.ietf.org/html/rfc7519
- **ASP.NET Core JWT** - Microsoft docs: https://learn.microsoft.com/en-us/aspnet/core/security/authentication/jwt

---

**Authorization Status:** ✅ JWT authentication enabled and tested!
