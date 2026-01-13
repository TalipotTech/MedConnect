-- ============================================================================
-- Add Admin and Lab Users to MedConnect
-- ============================================================================
-- IMPORTANT: Run this script AFTER updating the UserRole enum to include Admin and Lab
-- The password hashes below are generated using BCrypt with default work factor (11)
-- 
-- Option 1: Use the API /api/auth/register endpoint (RECOMMENDED)
-- Option 2: Run this SQL script directly
-- ============================================================================

-- Admin User: +919999999999 / Admin@123
-- Lab User: +918888888888 / Lab@123

-- NOTE: The password hashes below are examples. For production, you should:
-- 1. Use the API registration endpoint, OR
-- 2. Generate proper BCrypt hashes using the backend PasswordHasher

-- Delete existing users if they exist (optional)
DELETE FROM Users WHERE Phone IN ('+919999999999', '+918888888888');

-- Add Admin User
-- Password: Admin@123
-- Hash generated with: BCrypt.Net.BCrypt.HashPassword("Admin@123")
INSERT INTO Users (Phone, PasswordHash, Role, CreatedAt, UpdatedAt, IsActive, IsVerified)
VALUES (
    '+919999999999',
    '$2a$11$YourActualBCryptHashForAdminPasswordHere', -- Replace with actual hash
    'Admin',
    GETDATE(),
    GETDATE(),
    1,
    1
);

-- Add Lab User  
-- Password: Lab@123
-- Hash generated with: BCrypt.Net.BCrypt.HashPassword("Lab@123")
INSERT INTO Users (Phone, PasswordHash, Role, CreatedAt, UpdatedAt, IsActive, IsVerified)
VALUES (
    '+918888888888',
    '$2a$11$YourActualBCryptHashForLabPasswordHere', -- Replace with actual hash
    'Lab',
    GETDATE(),
    GETDATE(),
    1,
    1
);

-- Verify users were created
SELECT 
    Id,
    Phone, 
    Role, 
    IsActive, 
    IsVerified,
    CreatedAt 
FROM Users 
WHERE Role IN ('Admin', 'Lab')
ORDER BY CreatedAt DESC;

-- ============================================================================
-- ALTERNATIVE: Use API Registration (RECOMMENDED)
-- ============================================================================
-- Instead of running this SQL, you can use the API:
-- 
-- POST http://localhost:5000/api/auth/register
-- Content-Type: application/json
-- 
-- For Admin:
-- {
--   "phone": "+919999999999",
--   "password": "Admin@123",
--   "role": "Admin"
-- }
--
-- For Lab:
-- {
--   "phone": "+918888888888",
--   "password": "Lab@123",
--   "role": "Lab"
-- }
-- ============================================================================

