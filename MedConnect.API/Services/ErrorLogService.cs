using System.Security.Claims;
using System.Text.Json;
using MedConnect.API.Data;
using MedConnect.API.Models;
using Microsoft.EntityFrameworkCore;

namespace MedConnect.API.Services;

/// <summary>
/// Records failures users run into so admins can find them in the admin panel's Error Log.
/// Entries go to audit_logs with Action = "Error"; the user is shown a short reference
/// (ERR-&lt;id&gt;) instead of the exception text.
/// </summary>
public interface IErrorLogService
{
    /// <summary>Saves the failure and returns the reference to show the user (null if saving failed).</summary>
    Task<string?> LogAsync(string area, string? entityId, Exception exception, HttpContext? http = null);

    Task<List<ErrorLogEntry>> GetRecentAsync(int take, string? area = null);
}

public class ErrorLogEntry
{
    public long Id { get; set; }
    public string Reference { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public string? Area { get; set; }
    public string? EntityId { get; set; }
    public string? Message { get; set; }
    public string? ErrorType { get; set; }
    public List<string> Causes { get; set; } = new();
    public string? Path { get; set; }
    public string? UserId { get; set; }
    public string? UserPhone { get; set; }
    public string? Role { get; set; }
}

public class ErrorLogService : IErrorLogService
{
    public const string ErrorAction = "Error";

    private readonly MedConnectDbContext _db;
    private readonly ILogger<ErrorLogService> _logger;

    public ErrorLogService(MedConnectDbContext db, ILogger<ErrorLogService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public static string ReferenceFor(long id) => $"ERR-{id}";

    public async Task<string?> LogAsync(string area, string? entityId, Exception exception, HttpContext? http = null)
    {
        try
        {
            var causes = new List<string>();
            for (var inner = exception.InnerException; inner != null && causes.Count < 5; inner = inner.InnerException)
                causes.Add($"{inner.GetType().Name}: {inner.Message}");

            var user = http?.User;
            var details = new ErrorDetails
            {
                Message = exception.Message,
                ErrorType = exception.GetType().Name,
                Causes = causes,
                Path = http == null ? null : $"{http.Request.Method} {http.Request.Path}",
                UserId = user?.FindFirstValue(ClaimTypes.NameIdentifier),
                UserPhone = user?.FindFirstValue(ClaimTypes.MobilePhone) ?? user?.FindFirstValue("phone"),
                Role = user?.FindFirstValue(ClaimTypes.Role),
            };

            var entry = new AuditLog
            {
                Action = ErrorAction,
                EntityType = Truncate(area, 50),
                EntityId = Truncate(entityId, 50),
                Details = JsonSerializer.Serialize(details),
                IPAddress = Truncate(http?.Connection.RemoteIpAddress?.ToString(), 45),
                UserAgent = Truncate(http?.Request.Headers.UserAgent.ToString(), 500),
                CreatedAt = DateTime.UtcNow,
            };
            _db.AuditLogs.Add(entry);
            await _db.SaveChangesAsync();
            return ReferenceFor(entry.Id);
        }
        catch (Exception ex)
        {
            // Recording the error must never hide the original failure from the caller.
            _logger.LogError(ex, "Could not save error log entry for {Area} {EntityId}", area, entityId);
            return null;
        }
    }

    public async Task<List<ErrorLogEntry>> GetRecentAsync(int take, string? area = null)
    {
        var query = _db.AuditLogs.AsNoTracking().Where(a => a.Action == ErrorAction);
        if (!string.IsNullOrWhiteSpace(area)) query = query.Where(a => a.EntityType == area);

        var rows = await query.OrderByDescending(a => a.CreatedAt).Take(Math.Clamp(take, 1, 500)).ToListAsync();
        return rows.Select(a =>
        {
            ErrorDetails? d = null;
            try { d = string.IsNullOrEmpty(a.Details) ? null : JsonSerializer.Deserialize<ErrorDetails>(a.Details); }
            catch (JsonException) { /* older or hand-written entry: show the raw text */ }
            return new ErrorLogEntry
            {
                Id = a.Id,
                Reference = ReferenceFor(a.Id),
                CreatedAt = a.CreatedAt,
                Area = a.EntityType,
                EntityId = a.EntityId,
                Message = d?.Message ?? a.Details,
                ErrorType = d?.ErrorType,
                Causes = d?.Causes ?? new(),
                Path = d?.Path,
                UserId = d?.UserId,
                UserPhone = d?.UserPhone,
                Role = d?.Role,
            };
        }).ToList();
    }

    private static string? Truncate(string? value, int max) =>
        string.IsNullOrEmpty(value) || value.Length <= max ? value : value[..max];

    private class ErrorDetails
    {
        public string? Message { get; set; }
        public string? ErrorType { get; set; }
        public List<string> Causes { get; set; } = new();
        public string? Path { get; set; }
        public string? UserId { get; set; }
        public string? UserPhone { get; set; }
        public string? Role { get; set; }
    }
}

/// <summary>What a user sees when refining a prescription fails (pharmacy and doctor screens).</summary>
public static class RefineFailureMessage
{
    public static string For(bool region, string? reference)
    {
        var text = region
            ? "We couldn't read the selected area this time. Try selecting a slightly larger area, or rescan the whole prescription."
            : "We couldn't rescan this prescription this time. Please try again in a moment.";
        return reference == null ? text : $"{text} If it keeps happening, quote reference {reference} to support.";
    }
}
