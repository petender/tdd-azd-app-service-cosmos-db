using HealthcareOperations.Web.Models;
using HealthcareOperations.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HealthcareOperations.Web.Pages.Appointments;

/// <summary>Displays and updates one fictional appointment workflow record.</summary>
public sealed class DetailsModel(ICareDataService dataService) : PageModel
{
    /// <summary>Gets the allowed workflow statuses.</summary>
    public static IReadOnlyList<string> AllowedStatuses { get; } = ["Scheduled", "Checked in", "Completed", "Cancelled"];

    /// <summary>Gets the selected appointment.</summary>
    public Appointment Appointment { get; private set; } = new();

    /// <summary>Gets the related patient record.</summary>
    public Patient Patient { get; private set; } = new();

    /// <summary>Gets the related clinician record.</summary>
    public Doctor Doctor { get; private set; } = new();

    /// <summary>Gets or sets the submitted workflow status.</summary>
    [BindProperty]
    public string Status { get; set; } = string.Empty;

    /// <summary>Loads the selected appointment and related display records.</summary>
    public Task<IActionResult> OnGetAsync(string id, string clinicId, CancellationToken cancellationToken) =>
        LoadAsync(id, clinicId, cancellationToken);

    /// <summary>Updates the appointment status when the submitted value is allowed.</summary>
    public async Task<IActionResult> OnPostAsync(string id, string clinicId, CancellationToken cancellationToken)
    {
        if (!AllowedStatuses.Contains(Status, StringComparer.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(Status), "Select an allowed workflow status.");
            return await LoadAsync(id, clinicId, cancellationToken);
        }

        if (!await dataService.UpdateAppointmentStatusAsync(id, clinicId, Status, cancellationToken)) return NotFound();
        TempData["StatusMessage"] = "Appointment workflow updated.";
        return RedirectToPage(new { id, clinicId });
    }

    private async Task<IActionResult> LoadAsync(string id, string clinicId, CancellationToken cancellationToken)
    {
        var appointment = await dataService.GetAppointmentAsync(id, clinicId, cancellationToken);
        if (appointment is null) return NotFound();
        Appointment = appointment;
        Patient = await dataService.GetPatientAsync(appointment.PatientId, clinicId, cancellationToken) ?? new Patient();
        Doctor = await dataService.GetDoctorAsync(appointment.DoctorId, clinicId, cancellationToken) ?? new Doctor();
        Status = appointment.Status;
        return Page();
    }
}