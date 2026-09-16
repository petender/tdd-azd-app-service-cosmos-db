using HealthcareOperations.Web.Models;
using HealthcareOperations.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HealthcareOperations.Web.Pages.Doctors;

/// <summary>Lists clinicians in one fictional clinic partition.</summary>
public sealed class IndexModel(ICareDataService dataService) : PageModel
{
    /// <summary>Gets the selected clinic.</summary>
    public string ClinicId { get; private set; } = string.Empty;

    /// <summary>Gets the clinicians.</summary>
    public IReadOnlyList<Doctor> Doctors { get; private set; } = [];

    /// <summary>Loads the clinician list.</summary>
    public async Task OnGetAsync(string? clinicId, CancellationToken cancellationToken)
    {
        ClinicId = ClinicSelection.Resolve(clinicId, dataService.ClinicIds);
        Doctors = await dataService.GetDoctorsAsync(ClinicId, cancellationToken);
    }
}