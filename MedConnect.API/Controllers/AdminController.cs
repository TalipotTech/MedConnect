using MedConnect.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedConnect.API.Controllers;

/// <summary>
/// Admin-only tools. Error log: failures users ran into, each with the reference they were shown.
/// </summary>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IErrorLogService _errorLog;

    public AdminController(IErrorLogService errorLog)
    {
        _errorLog = errorLog;
    }

    /// <summary>Most recent errors first. Optional area filter, e.g. "Prescription refine".</summary>
    [HttpGet("error-logs")]
    [ProducesResponseType(typeof(List<ErrorLogEntry>), 200)]
    public async Task<IActionResult> GetErrorLogs([FromQuery] int take = 100, [FromQuery] string? area = null)
    {
        var entries = await _errorLog.GetRecentAsync(take, area);
        return Ok(new { success = true, data = entries });
    }
}
