using System.Security.Claims;
using MedConnect.API.DTOs;

namespace MedConnect.API.Services;

/// <summary>
/// Decides who receives the vitals (BP, pulse, …) read from a prescription.
/// Roles in <c>Prescriptions:VitalsVisibleToRoles</c> (default: Admin, Doctor, Lab) always see them;
/// a Patient sees them only on their own prescriptions. Everyone else (Pharmacy,
/// DeliveryAgent, anonymous callers) gets the prescription without vitals. Applied in the API,
/// not the app, so the data never reaches a client that may not show it.
/// </summary>
public interface IPrescriptionVitalsPolicy
{
    /// <summary>Removes the vitals from <paramref name="prescription"/> unless <paramref name="user"/> may see them.</summary>
    ScannedPrescriptionResponse? Apply(ScannedPrescriptionResponse? prescription, ClaimsPrincipal user);

    /// <summary>True when <paramref name="user"/> may see vitals of the patient <paramref name="patientId"/> (0 = unknown patient).</summary>
    bool CanSeeVitals(ClaimsPrincipal user, long patientId);
}

public class PrescriptionVitalsPolicy : IPrescriptionVitalsPolicy
{
    private static readonly string[] DefaultRoles = { "Admin", "Doctor", "Lab" };
    private readonly string[] _rolesWithAccess;

    public PrescriptionVitalsPolicy(IConfiguration configuration)
    {
        var roles = configuration.GetSection("Prescriptions:VitalsVisibleToRoles").Get<string[]>();
        _rolesWithAccess = roles is { Length: > 0 } ? roles : DefaultRoles;
    }

    public ScannedPrescriptionResponse? Apply(ScannedPrescriptionResponse? prescription, ClaimsPrincipal user)
    {
        if (prescription?.OcrData?.Vitals != null && !CanSeeVitals(user, prescription.PatientId))
        {
            prescription.OcrData.Vitals = null;
        }
        return prescription;
    }

    public bool CanSeeVitals(ClaimsPrincipal user, long patientId)
    {
        if (user.Identity?.IsAuthenticated != true) return false;
        if (_rolesWithAccess.Any(user.IsInRole)) return true;

        // A patient sees vitals on their own prescriptions only (PatientId claim = Patients.Id).
        return user.IsInRole("Patient")
            && long.TryParse(user.FindFirst("PatientId")?.Value, out var ownId)
            && ownId > 0
            && ownId == patientId;
    }
}
