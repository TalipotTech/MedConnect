using MedConnect.API.DTOs;
using MedConnect.API.Models;
using MedConnect.API.Repositories;
using MedConnect.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetTopologySuite.Geometries;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MedConnect.API.Data;
using MedConnect.API.Services.Storage;

namespace MedConnect.API.Controllers;

/// <summary>
/// Provider Controller for pharmacy, lab, and diagnostic center operations
/// Based on PRD-SuhamAI-v2.0 specifications
/// </summary>
[ApiController]
[Route("api/v1/providers")]
public class ProviderController : ControllerBase
{
    private readonly IProviderRepository _providerRepository;
    private readonly IPrescriptionRefRepository _prescriptionRefRepository;
    private readonly IOtpService _otpService;
    private readonly IClaudeAiService _claudeService;
    private readonly IGeminiOcrService _geminiService;
    private readonly IFileStorage _storageService;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly MedConnectDbContext _context;
    private readonly ILogger<ProviderController> _logger;

    public ProviderController(
        IProviderRepository providerRepository,
        IPrescriptionRefRepository prescriptionRefRepository,
        IOtpService otpService,
        IClaudeAiService claudeService,
        IGeminiOcrService geminiService,
        IFileStorage storageService,
        IAuditLogRepository auditLogRepository,
        MedConnectDbContext context,
        ILogger<ProviderController> logger)
    {
        _providerRepository = providerRepository;
        _prescriptionRefRepository = prescriptionRefRepository;
        _otpService = otpService;
        _claudeService = claudeService;
        _geminiService = geminiService;
        _storageService = storageService;
        _auditLogRepository = auditLogRepository;
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Register a new provider (Pharmacy, Lab, etc.)
    /// </summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(ProviderResponse), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Register([FromBody] ProviderRegisterRequest request)
    {
        try
        {
            // Check if phone already exists
            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Phone == request.Phone);
            if (existingUser != null)
            {
                return Conflict(new { error = "Phone number already registered" });
            }

            // Hash password
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

            // Create user
            var user = new User
            {
                Phone = request.Phone,
                Email = request.Email,
                PasswordHash = passwordHash,
                Role = Models.UserRole.Pharmacy, // Will be updated based on business type
                IsVerified = false,
                IsActive = true
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Create provider
            Point? location = null;
            if (request.Latitude.HasValue && request.Longitude.HasValue)
            {
                location = new Point(request.Longitude.Value, request.Latitude.Value) { SRID = 4326 };
            }

            var provider = new Provider
            {
                UserId = user.Id,
                BusinessName = request.BusinessName,
                BusinessType = request.BusinessType,
                LicenseNumber = request.LicenseNumber,
                GSTNumber = request.GSTNumber,
                Address = request.Address,
                City = request.City,
                State = request.State,
                Pincode = request.Pincode,
                Location = location,
                VerificationStatus = "Pending",
                ServiceRadiusKm = request.ServiceRadiusKm,
                DeliveryEnabled = request.DeliveryEnabled
            };

            var providerId = await _providerRepository.CreateAsync(provider);

            await _auditLogRepository.LogAsync(
                providerId,
                "PROVIDER_REGISTERED",
                "Provider",
                providerId.ToString(),
                $"New provider registered: {request.BusinessName}",
                HttpContext.Connection.RemoteIpAddress?.ToString(),
                HttpContext.Request.Headers["User-Agent"].ToString()
            );

            _logger.LogInformation("Provider registered: {BusinessName}, Phone: {Phone}", request.BusinessName, request.Phone);

            var response = new ProviderResponse
            {
                Id = providerId,
                UserId = user.Id,
                BusinessName = provider.BusinessName,
                BusinessType = provider.BusinessType,
                LicenseNumber = provider.LicenseNumber,
                GSTNumber = provider.GSTNumber,
                Address = provider.Address,
                City = provider.City,
                State = provider.State,
                Pincode = provider.Pincode,
                Location = location != null ? new LocationDto { Latitude = location.Y, Longitude = location.X } : null,
                VerificationStatus = provider.VerificationStatus,
                IsActive = provider.IsActive,
                ServiceRadiusKm = provider.ServiceRadiusKm,
                DeliveryEnabled = provider.DeliveryEnabled,
                CreatedAt = DateTime.UtcNow
            };

            return CreatedAtAction(nameof(GetProfile), new { id = providerId }, response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering provider");
            return StatusCode(500, new { error = "Provider registration failed", details = ex.Message });
        }
    }

    /// <summary>
    /// Get provider profile
    /// </summary>
    [HttpGet("profile")]
    [Authorize]
    [ProducesResponseType(typeof(ProviderResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetProfile()
    {
        try
        {
            var userId = long.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var provider = await _providerRepository.GetByUserIdAsync(userId);

            if (provider == null)
            {
                return NotFound(new { error = "Provider not found" });
            }

            var response = MapToProviderResponse(provider);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting provider profile");
            return StatusCode(500, new { error = "Failed to retrieve profile" });
        }
    }

    /// <summary>
    /// Get provider profile by ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ProviderResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetProfile(int id)
    {
        try
        {
            var provider = await _providerRepository.GetByIdAsync(id);

            if (provider == null)
            {
                return NotFound(new { error = "Provider not found" });
            }

            var response = MapToProviderResponse(provider);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting provider profile");
            return StatusCode(500, new { error = "Failed to retrieve profile" });
        }
    }

    /// <summary>
    /// Update provider profile
    /// </summary>
    [HttpPut("profile")]
    [Authorize]
    [ProducesResponseType(typeof(ProviderResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProviderRequest request)
    {
        try
        {
            var userId = long.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var provider = await _providerRepository.GetByUserIdAsync(userId);

            if (provider == null)
            {
                return NotFound(new { error = "Provider not found" });
            }

            // Update fields
            if (!string.IsNullOrEmpty(request.BusinessName))
                provider.BusinessName = request.BusinessName;
            
            if (!string.IsNullOrEmpty(request.Address))
                provider.Address = request.Address;
            
            if (!string.IsNullOrEmpty(request.City))
                provider.City = request.City;
            
            if (!string.IsNullOrEmpty(request.State))
                provider.State = request.State;
            
            if (!string.IsNullOrEmpty(request.Pincode))
                provider.Pincode = request.Pincode;
            
            if (request.Latitude.HasValue && request.Longitude.HasValue)
            {
                provider.Location = new Point(request.Longitude.Value, request.Latitude.Value) { SRID = 4326 };
            }
            
            if (request.ServiceRadiusKm.HasValue)
                provider.ServiceRadiusKm = request.ServiceRadiusKm.Value;
            
            if (request.DeliveryEnabled.HasValue)
                provider.DeliveryEnabled = request.DeliveryEnabled.Value;

            await _providerRepository.UpdateAsync(provider);

            await _auditLogRepository.LogAsync(
                provider.Id,
                "PROVIDER_UPDATED",
                "Provider",
                provider.Id.ToString(),
                "Provider profile updated",
                HttpContext.Connection.RemoteIpAddress?.ToString(),
                HttpContext.Request.Headers["User-Agent"].ToString()
            );

            var response = MapToProviderResponse(provider);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating provider profile");
            return StatusCode(500, new { error = "Failed to update profile" });
        }
    }

    /// <summary>
    /// Get provider dashboard with stats
    /// </summary>
    [HttpGet("dashboard")]
    [Authorize]
    [ProducesResponseType(typeof(ProviderDashboardResponse), 200)]
    public async Task<IActionResult> GetDashboard()
    {
        try
        {
            var userId = long.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var provider = await _providerRepository.GetByUserIdAsync(userId);

            if (provider == null)
            {
                return NotFound(new { error = "Provider not found" });
            }

            var todayScans = await _providerRepository.GetTodayScansCountAsync(provider.Id);
            var totalPatients = await _providerRepository.GetTotalPatientsCountAsync(provider.Id);

            // Get recent scans (placeholder - implement based on your needs)
            var recentScans = new List<RecentScanDto>();

            var response = new ProviderDashboardResponse
            {
                Provider = MapToProviderResponse(provider),
                TodayScans = todayScans,
                TotalPatients = totalPatients,
                PendingShares = 0, // Implement if needed
                RecentScans = recentScans
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting provider dashboard");
            return StatusCode(500, new { error = "Failed to retrieve dashboard" });
        }
    }

    /// <summary>
    /// Search nearby providers
    /// </summary>
    [HttpGet("nearby")]
    [ProducesResponseType(typeof(List<ProviderResponse>), 200)]
    public async Task<IActionResult> SearchNearby(
        [FromQuery] double latitude,
        [FromQuery] double longitude,
        [FromQuery] int radiusKm = 5,
        [FromQuery] string? businessType = null)
    {
        try
        {
            var providers = await _providerRepository.SearchNearbyAsync(latitude, longitude, radiusKm, businessType);
            var response = providers.Select(MapToProviderResponse).ToList();
            
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching nearby providers");
            return StatusCode(500, new { error = "Failed to search providers" });
        }
    }

    private ProviderResponse MapToProviderResponse(Provider provider)
    {
        return new ProviderResponse
        {
            Id = provider.Id,
            UserId = provider.UserId,
            BusinessName = provider.BusinessName,
            BusinessType = provider.BusinessType,
            LicenseNumber = provider.LicenseNumber,
            GSTNumber = provider.GSTNumber,
            Address = provider.Address,
            City = provider.City,
            State = provider.State,
            Pincode = provider.Pincode,
            Location = provider.Location != null 
                ? new LocationDto { Latitude = provider.Location.Y, Longitude = provider.Location.X }
                : null,
            VerificationStatus = provider.VerificationStatus,
            VerifiedAt = provider.VerifiedAt,
            IsActive = provider.IsActive,
            ServiceRadiusKm = provider.ServiceRadiusKm,
            DeliveryEnabled = provider.DeliveryEnabled,
            DocumentUrls = string.IsNullOrEmpty(provider.DocumentUrls)
                ? null
                : JsonSerializer.Deserialize<List<string>>(provider.DocumentUrls),
            CreatedAt = provider.CreatedAt,
            UpdatedAt = provider.UpdatedAt
        };
    }
}
