# Register Admin and Lab Users via API
# Usage: .\register-users.ps1

Write-Host "Waiting for backend to be ready..." -ForegroundColor Yellow
Start-Sleep -Seconds 5

Write-Host "`n=== Registering Admin User ===" -ForegroundColor Cyan
$adminBody = @{
    phone = "+919999999999"
    password = "Admin@123"
    role = "Admin"
    fullName = "System Admin"
    email = "admin@medconnect.test"
} | ConvertTo-Json

try {
    $adminResponse = Invoke-RestMethod -Uri "http://localhost:5000/api/auth/register" `
        -Method POST `
        -ContentType "application/json" `
        -Body $adminBody
    
    Write-Host "✅ Admin user registered successfully!" -ForegroundColor Green
    Write-Host "Phone: +919999999999" -ForegroundColor White
    Write-Host "Password: Admin@123" -ForegroundColor White
    Write-Host "Token: $($adminResponse.token)" -ForegroundColor Gray
} catch {
    $errorResponse = $_.ErrorDetails.Message | ConvertFrom-Json
    if ($errorResponse.message -like "*already exists*") {
        Write-Host "ℹ️  Admin user already exists" -ForegroundColor Yellow
    } else {
        Write-Host "❌ Failed to register Admin: $($errorResponse.message)" -ForegroundColor Red
    }
}

Write-Host "`n=== Registering Lab User ===" -ForegroundColor Cyan
$labBody = @{
    phone = "+918888888888"
    password = "Lab@123"
    role = "Lab"
    fullName = "Lab Technician"
    email = "lab@medconnect.test"
} | ConvertTo-Json

try {
    $labResponse = Invoke-RestMethod -Uri "http://localhost:5000/api/auth/register" `
        -Method POST `
        -ContentType "application/json" `
        -Body $labBody
    
    Write-Host "✅ Lab user registered successfully!" -ForegroundColor Green
    Write-Host "Phone: +918888888888" -ForegroundColor White
    Write-Host "Password: Lab@123" -ForegroundColor White
    Write-Host "Token: $($labResponse.token)" -ForegroundColor Gray
} catch {
    $errorResponse = $_.ErrorDetails.Message | ConvertFrom-Json
    if ($errorResponse.message -like "*already exists*") {
        Write-Host "ℹ️  Lab user already exists" -ForegroundColor Yellow
    } else {
        Write-Host "❌ Failed to register Lab: $($errorResponse.message)" -ForegroundColor Red
    }
}

Write-Host "`n=== Summary ===" -ForegroundColor Cyan
Write-Host "Admin User: +919999999999 / Admin@123 → Redirects to /dashboard (Full Features)" -ForegroundColor White
Write-Host "Lab User:   +918888888888 / Lab@123    → Redirects to /lab-dashboard" -ForegroundColor White
Write-Host "`nYou can now login with these credentials in the Flutter app." -ForegroundColor Green
