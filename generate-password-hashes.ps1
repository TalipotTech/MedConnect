# Generate BCrypt hashes for Admin and Lab users
# Run this script to get the correct password hashes

# You need to install BCrypt.Net-Next package first
# Install-Package BCrypt.Net-Next

Add-Type -Path "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\MedConnect.API\bin\Debug\net8.0\BCrypt.Net-Next.dll"

$adminPassword = "Admin@123"
$labPassword = "Lab@123"

$adminHash = [BCrypt.Net.BCrypt]::HashPassword($adminPassword)
$labHash = [BCrypt.Net.BCrypt]::HashPassword($labPassword)

Write-Host "Admin Password Hash: $adminHash" -ForegroundColor Green
Write-Host "Lab Password Hash: $labHash" -ForegroundColor Green

# Generate the SQL script
$sql = @"
-- Add Admin User with correct BCrypt hash
DELETE FROM Users WHERE Phone = '+919999999999';
INSERT INTO Users (Phone, PasswordHash, Role, CreatedAt, UpdatedAt, IsActive, IsVerified)
VALUES (
    '+919999999999',
    '$adminHash',
    'Admin',
    GETDATE(),
    GETDATE(),
    1,
    1
);

-- Add Lab User with correct BCrypt hash
DELETE FROM Users WHERE Phone = '+918888888888';
INSERT INTO Users (Phone, PasswordHash, Role, CreatedAt, UpdatedAt, IsActive, IsVerified)
VALUES (
    '+918888888888',
    '$labHash',
    'Lab',
    GETDATE(),
    GETDATE(),
    1,
    1
);

-- Verify users
SELECT Phone, Role, IsActive, IsVerified, CreatedAt 
FROM Users 
WHERE Role IN ('Admin', 'Lab')
ORDER BY CreatedAt DESC;
"@

$sql | Out-File -FilePath "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\add-admin-lab-users-with-hash.sql" -Encoding UTF8

Write-Host "`nSQL script generated: add-admin-lab-users-with-hash.sql" -ForegroundColor Cyan
