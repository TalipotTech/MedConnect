using MedConnect.API.Models;
using MedConnect.API.Repositories;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace MedConnect.API.Services;

/// <summary>
/// OTP Service for phone verification using Twilio
/// </summary>
public interface IOtpService
{
    Task<(bool Success, DateTime ExpiresAt, string Message)> SendOtpAsync(string phone, string purpose);
    Task<(bool Success, string Message)> VerifyOtpAsync(string phone, string otpCode, string purpose);
}

public class OtpService : IOtpService
{
    private readonly IOtpRepository _otpRepository;
    private readonly IConfiguration _configuration;
    private readonly ILogger<OtpService> _logger;
    private readonly bool _isProduction;
    private readonly string? _twilioAccountSid;
    private readonly string? _twilioAuthToken;
    private readonly string? _twilioFromNumber;

    public OtpService(
        IOtpRepository otpRepository,
        IConfiguration configuration,
        ILogger<OtpService> logger,
        IWebHostEnvironment environment)
    {
        _otpRepository = otpRepository;
        _configuration = configuration;
        _logger = logger;
        _isProduction = environment.IsProduction();

        // Twilio configuration
        _twilioAccountSid = configuration["Twilio:AccountSid"];
        _twilioAuthToken = configuration["Twilio:AuthToken"];
        _twilioFromNumber = configuration["Twilio:FromNumber"];

        // Initialize Twilio client if credentials are provided
        if (!string.IsNullOrEmpty(_twilioAccountSid) && !string.IsNullOrEmpty(_twilioAuthToken))
        {
            TwilioClient.Init(_twilioAccountSid, _twilioAuthToken);
        }
    }

    public async Task<(bool Success, DateTime ExpiresAt, string Message)> SendOtpAsync(string phone, string purpose)
    {
        try
        {
            // MVP: Use default OTP "123456" for all users
            var otpCode = "123456"; // Default OTP for MVP
            var expiresAt = DateTime.UtcNow.AddMinutes(10); // OTP expires in 10 minutes

            // Save to database
            var otp = new OtpVerification
            {
                Phone = phone,
                OtpCode = otpCode,
                Purpose = purpose,
                ExpiresAt = expiresAt
            };

            await _otpRepository.CreateAsync(otp);

            // Log for MVP - Always use default OTP
            _logger.LogInformation("🔐 MVP MODE: OTP for {Phone} is always: 123456 (expires in 10 minutes)", phone);
            Console.WriteLine($"[MVP MODE] OTP for {phone}: 123456 (default)");

            // Production Twilio code (commented out for MVP):
            /*
            if (_isProduction && !string.IsNullOrEmpty(_twilioAccountSid))
            {
                var smsMessage = $"Your Suham.AI verification code is: {otpCode}. Valid for 10 minutes. Do not share this code.";
                try
                {
                    var message = await MessageResource.CreateAsync(
                        to: new PhoneNumber(phone),
                        from: new PhoneNumber(_twilioFromNumber),
                        body: smsMessage
                    );
                    _logger.LogInformation("OTP sent via Twilio to {Phone}, SID: {MessageSid}", phone, message.Sid);
                }
                catch (Exception twilioEx)
                {
                    _logger.LogError(twilioEx, "Failed to send OTP via Twilio to {Phone}", phone);
                    return (false, expiresAt, "Failed to send OTP via SMS");
                }
            }
            */

            return (true, expiresAt, "OTP sent successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending OTP to {Phone}", phone);
            return (false, DateTime.UtcNow, "Failed to send OTP");
        }
    }

    public async Task<(bool Success, string Message)> VerifyOtpAsync(string phone, string otpCode, string purpose)
    {
        try
        {
            // Find valid OTP
            var otp = await _otpRepository.GetValidOtpAsync(phone, otpCode, purpose);

            if (otp == null)
            {
                _logger.LogWarning("Invalid or expired OTP for {Phone}", phone);
                return (false, "Invalid or expired OTP code");
            }

            // Mark as used
            await _otpRepository.MarkAsUsedAsync(otp.Id);

            _logger.LogInformation("OTP verified successfully for {Phone}", phone);
            return (true, "OTP verified successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying OTP for {Phone}", phone);
            return (false, "Failed to verify OTP");
        }
    }

    private static string GenerateOtpCode()
    {
        var random = new Random();
        return random.Next(100000, 999999).ToString();
    }
}
