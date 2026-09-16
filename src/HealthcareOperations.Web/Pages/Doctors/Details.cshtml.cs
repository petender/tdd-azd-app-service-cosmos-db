using HealthcareOperations.Web.Models;
using HealthcareOperations.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HealthcareOperations.Web.Pages.Doctors;

/// <summary>Displays one fictional clinician.</summary>
public sealed class DetailsModel(ICareDataService dataService) : PageModel
{
    /// <summary>Gets the selected clinician.</summary>
    public Doctor Doctor { get; private set; } = new();

    /// <summary>Loads the selected clinician.</summary>
    public async Task<IActionResult> OnGetAsync(string id, string clinicId, CancellationToken cancellationToken)
    {
        var doctor = await dataService.GetDoctorAsync(id, clinicId, cancellationToken);
        if (doctor is null) return NotFound();
        Doctor = doctor;
        return Page();
    }
}