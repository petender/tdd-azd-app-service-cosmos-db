using HealthcareOperations.Web.Models;
using HealthcareOperations.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HealthcareOperations.Web.Pages.Patients;

/// <summary>Lists fictional care coordination records.</summary>
public sealed class IndexModel(ICareDataService dataService) : PageModel
{
    /// <summary>Gets the selected clinic.</summary>
    public string ClinicId { get; private set; } = string.Empty;

    /// <summary>Gets the care roster.</summary>
    public IReadOnlyList<Patient> Patients { get; private set; } = [];

    /// <summary>Loads the care roster.</summary>
    public async Task OnGetAsync(string? clinicId, CancellationToken cancellationToken)
    {
        ClinicId = ClinicSelection.Resolve(clinicId, dataService.ClinicIds);
        Patients = await dataService.GetPatientsAsync(ClinicId, cancellationToken);
    }
}