using MedConnect.API.Data;
using MedConnect.API.DTOs;
using MedConnect.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;

namespace MedConnect.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly MedConnectDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthController> _logger;
    
    public AuthController(
        MedConnectDbContext context,
        IConfiguration configuration,
        ILogger<AuthController> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
    }
    
    /// <summary>
    /// Register a new user (Doctor, Patient, Pharmacy, etc.)
    /// </summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        try
        {
            // Check if user already exists
            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Phone == request.Phone);
            
            if (existingUser != null)
            {
                return Conflict(new { error = "Phone number already registered" });
            }
            
            // Parse role
            if (!Enum.TryParse<Models.UserRole>(request.Role, true, out var userRole))
            {
                return BadRequest(new { error = "Invalid role specified" });
            }
            
            // Hash password
            var passwordHash = HashPassword(request.Password);
            
            // Create user
            var user = new User
            {
                Phone = request.Phone,
                Email = request.Email,
                PasswordHash = passwordHash,
                Role = userRole,
                IsVerified = false,
                IsActive = true
            };
            
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            
            // Create role-specific profile
            long? profileId = null;
            
            if (userRole == Models.UserRole.Doctor)
            {
                var doctor = new Models.Doctor
                {
                    UserId = user.Id,
                    FullName = request.FullName,
                    LicenseNumber = request.LicenseNumber ?? "TEMP-" + DateTime.UtcNow.Ticks,
                    Specialization = request.Specialization
                };
                _context.Doctors.Add(doctor);
                await _context.SaveChangesAsync();
                profileId = doctor.Id;
            }
            else if (userRole == Models.UserRole.Patient)
            {
                var patient = new Patient
                {
                    UserId = user.Id,
                    Phone = user.Phone,
                    FullName = request.FullName ?? user.Phone
                };
                _context.Patients.Add(patient);
                await _context.SaveChangesAsync();
                profileId = patient.Id;
            }
            else if (userRole == Models.UserRole.Pharmacy)
            {
                var pharmacy = new Pharmacy
                {
                    UserId = user.Id,
                    Name = request.PharmacyName ?? "Pharmacy " + request.Phone
                };
                _context.Pharmacies.Add(pharmacy);
                await _context.SaveChangesAsync();
                profileId = pharmacy.Id;
            }
            
            // Generate tokens
            var accessToken = GenerateAccessToken(user, profileId);
            var refreshToken = GenerateRefreshToken(user);
            
            _logger.LogInformation("User registered: {Phone} as {Role}", user.Phone, user.Role);
            
            var response = new AuthResponse
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                User = new UserInfo
                {
                    Id = user.Id,
                    Phone = user.Phone,
                    Email = user.Email,
                    Role = user.Role.ToString(),
                    IsVerified = user.IsVerified,
                    ProfileId = profileId
                }
            };
            
            return CreatedAtAction(nameof(GetProfile), response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during registration");
            return StatusCode(500, new { error = "Registration failed", details = ex.Message });
        }
    }
    
    /// <summary>
    /// Login with phone and password
    /// </summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        try
        {
            // Find user
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Phone == request.Phone);
            
            if (user == null || !VerifyPassword(request.Password, user.PasswordHash))
            {
                return Unauthorized(new { error = "Invalid phone or password" });
            }
            
            if (!user.IsActive)
            {
                return Unauthorized(new { error = "Account is inactive" });
            }
            
            // Get profile ID
            long? profileId = null;
            
            if (user.Role == Models.UserRole.Doctor)
            {
                var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == user.Id);
                profileId = doctor?.Id;
            }
            else if (user.Role == Models.UserRole.Patient)
            {
                var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == user.Id);
                profileId = patient?.Id;
            }
            else if (user.Role == Models.UserRole.Pharmacy)
            {
                var pharmacy = await _context.Providers.FirstOrDefaultAsync(p => p.UserId == user.Id);
                profileId = pharmacy?.Id;
            }
            
            // Generate tokens
            var accessToken = GenerateAccessToken(user, profileId);
            var refreshToken = GenerateRefreshToken(user);
            
            _logger.LogInformation("User logged in: {Phone} as {Role}", user.Phone, user.Role);
            
            var response = new AuthResponse
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                User = new UserInfo
                {
                    Id = user.Id,
                    Phone = user.Phone,
                    Email = user.Email,
                    Role = user.Role.ToString(),
                    IsVerified = user.IsVerified,
                    ProfileId = profileId
                }
            };
            
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login");
            return StatusCode(500, new { error = "Login failed", details = ex.Message });
        }
    }
    
    /// <summary>
    /// Refresh access token using refresh token
    /// </summary>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(AuthResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        try
        {
            if (string.IsNullOrEmpty(request.RefreshToken))
            {
                return BadRequest(new { error = "Refresh token is required" });
            }
            
            // For simplicity, we'll decode the refresh token to get user ID
            // In production, you should store refresh tokens in database with expiry
            var handler = new JwtSecurityTokenHandler();
            JwtSecurityToken? jwtToken;
            
            try
            {
                // Validate the token with proper parameters
                var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
                    _configuration["Jwt:SecretKey"] ?? throw new Exception("JWT SecretKey not configured")));
                
                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = key,
                    ValidateIssuer = true,
                    ValidIssuer = _configuration["Jwt:Issuer"],
                    ValidateAudience = true,
                    ValidAudience = _configuration["Jwt:Audience"],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };
                
                handler.ValidateToken(request.RefreshToken, validationParameters, out var validatedToken);
                jwtToken = (JwtSecurityToken)validatedToken;
            }
            catch (SecurityTokenExpiredException)
            {
                return Unauthorized(new { error = "Refresh token has expired" });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Invalid refresh token");
                return Unauthorized(new { error = "Invalid refresh token" });
            }
            
            var userIdClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !long.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { error = "Invalid refresh token claims" });
            }
            
            // Verify user still exists
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return Unauthorized(new { error = "User not found" });
            }
            
            // Get profile ID
            long? profileId = null;
            if (user.Role == Models.UserRole.Doctor)
            {
                var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == user.Id);
                profileId = doctor?.Id;
            }
            else if (user.Role == Models.UserRole.Patient)
            {
                var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == user.Id);
                profileId = patient?.Id;
            }
            else if (user.Role == Models.UserRole.Pharmacy)
            {
                var pharmacy = await _context.Pharmacies.FirstOrDefaultAsync(p => p.UserId == user.Id);
                profileId = pharmacy?.Id;
            }
            
            // Generate new tokens
            var newAccessToken = GenerateAccessToken(user, profileId);
            var newRefreshToken = GenerateRefreshToken(user);
            
            var response = new AuthResponse
            {
                AccessToken = newAccessToken,
                RefreshToken = newRefreshToken,
                User = new UserInfo
                {
                    Id = user.Id,
                    Phone = user.Phone,
                    Email = user.Email,
                    Role = user.Role.ToString(),
                    IsVerified = user.IsVerified,
                    ProfileId = profileId
                }
            };
            
            _logger.LogInformation("Token refreshed for user {UserId}", userId);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during token refresh");
            return StatusCode(500, new { error = "Token refresh failed", details = ex.Message });
        }
    }
    
    /// <summary>
    /// Get current user profile
    /// </summary>
    [HttpGet("profile")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    [ProducesResponseType(typeof(UserInfo), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetProfile()
    {
        try
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !long.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { error = "Invalid token" });
            }
            
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return NotFound(new { error = "User not found" });
            }
            
            // Get profile ID and additional profile details
            long? profileId = null;
            object? profileDetails = null;
            
            if (user.Role == Models.UserRole.Doctor)
            {
                var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == user.Id);
                profileId = doctor?.Id;
                if (doctor != null)
                {
                    profileDetails = new
                    {
                        doctor.FullName,
                        doctor.Specialization,
                        doctor.LicenseNumber,
                        doctor.ClinicName,
                        doctor.ClinicAddress
                    };
                }
            }
            else if (user.Role == Models.UserRole.Patient)
            {
                var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == user.Id);
                profileId = patient?.Id;
                if (patient != null)
                {
                    profileDetails = new
                    {
                        patient.FullName,
                        patient.DateOfBirth,
                        patient.Gender
                    };
                }
            }
            else if (user.Role == Models.UserRole.Pharmacy)
            {
                var pharmacy = await _context.Pharmacies.FirstOrDefaultAsync(p => p.UserId == user.Id);
                profileId = pharmacy?.Id;
                if (pharmacy != null)
                {
                    profileDetails = new
                    {
                        pharmacy.Name,
                        pharmacy.Address
                    };
                }
            }
            
            var response = new
            {
                Id = user.Id,
                Phone = user.Phone,
                Email = user.Email,
                Role = user.Role.ToString(),
                IsVerified = user.IsVerified,
                ProfileId = profileId,
                ProfileDetails = profileDetails
            };
            
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting profile");
            return StatusCode(500, new { error = "Failed to get profile" });
        }
    }
    
    // ============================================================================
    // HELPER METHODS
    // ============================================================================
    
    private string HashPassword(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password);
    }
    
    private bool VerifyPassword(string password, string passwordHash)
    {
        return BCrypt.Net.BCrypt.Verify(password, passwordHash);
    }
    
    private string GenerateAccessToken(User user, long? profileId)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Phone),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim("phone", user.Phone)
        };
        
        if (!string.IsNullOrEmpty(user.Email))
        {
            claims.Add(new Claim(ClaimTypes.Email, user.Email));
        }
        
        if (profileId.HasValue)
        {
            claims.Add(new Claim("profileId", profileId.Value.ToString()));
            
            // Add role-specific claims for easier access in controllers
            switch (user.Role)
            {
                case Models.UserRole.Doctor:
                    claims.Add(new Claim("DoctorId", profileId.Value.ToString()));
                    break;
                case Models.UserRole.Patient:
                    claims.Add(new Claim("PatientId", profileId.Value.ToString()));
                    break;
                case Models.UserRole.Pharmacy:
                    claims.Add(new Claim("PharmacyId", profileId.Value.ToString()));
                    break;
                case Models.UserRole.Lab:
                    claims.Add(new Claim("LabId", profileId.Value.ToString()));
                    break;
            }
        }
        
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            _configuration["Jwt:SecretKey"] ?? throw new Exception("JWT SecretKey not configured")));
        
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        
        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(
                _configuration.GetValue<int>("Jwt:AccessTokenExpirationMinutes", 30)),
            signingCredentials: credentials
        );
        
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
    
    private string GenerateRefreshToken(User user)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim("tokenType", "refresh")
        };
        
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            _configuration["Jwt:SecretKey"] ?? throw new Exception("JWT SecretKey not configured")));
        
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        
        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddDays(
                _configuration.GetValue<int>("Jwt:RefreshTokenExpirationDays", 7)),
            signingCredentials: credentials
        );
        
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public class RefreshTokenRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}
