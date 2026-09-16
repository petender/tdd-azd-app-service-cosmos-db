using HealthcareOperations.Web.Models;
using HealthcareOperations.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HealthcareOperations.Web.Pages.Patients;

/// <summary>Displays one fictional care coordination record.</summary>
public sealed class DetailsModel(ICareDataService dataService) : PageModel
{
    /// <summary>Gets the selected record.</summary>
    public Patient Patient { get; private set; } = new();

    /// <summary>Gets the assigned clinician when available.</summary>
    public Doctor? Doctor { get; private set; }

    /// <summary>Loads the selected record and clinician.</summary>
    public async Task<IActionResult> OnGetAsync(string id, string clinicId, CancellationToken cancellationToken)
    {
        var patient = await dataService.GetPatientAsync(id, clinicId, cancellationToken);
        if (patient is null) return NotFound();
        Patient = patient;
        Doctor = await dataService.GetDoctorAsync(patient.DoctorId, clinicId, cancellationToken);
        return Page();
    }
}