param(
    [string]$UserId = "doctor-001",
    [string]$Email = "doctor@medconnect.com",
    [string]$Role = "Doctor",
    [int]$ExpirationMinutes = 30
)

$ErrorActionPreference = 'Stop'

function ConvertTo-Base64UrlEncode {
    param([string]$inputString)
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($inputString)
    $base64 = [Convert]::ToBase64String($bytes)
    $urlEncoded = $base64.TrimEnd('=').Replace('+', '-').Replace('/', '_')
    return $urlEncoded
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
    $headerEncoded = ConvertTo-Base64UrlEncode -inputString $header
    $payloadEncoded = ConvertTo-Base64UrlEncode -inputString $payload
    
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
    Write-Warning "Using default secret key" | Out-Null
}

# Generate token
$token = New-JwtToken -UserId $UserId -Email $Email -Role $Role -SecretKey $secretKey -ExpirationMinutes $ExpirationMinutes

# Output only the token (no extra output)
Write-Output $token
