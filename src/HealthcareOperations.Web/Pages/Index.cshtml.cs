using HealthcareOperations.Web.Models;
using HealthcareOperations.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HealthcareOperations.Web.Pages;

/// <summary>
/// Presents a clinic-scoped operational overview.
/// </summary>
public sealed class IndexModel(ICareDataService dataService) : PageModel
{
    /// <summary>Gets the selected fictional clinic.</summary>
    public string ClinicId { get; private set; } = string.Empty;

    /// <summary>Gets the clinic choices.</summary>
    public IReadOnlyList<string> ClinicIds => dataService.ClinicIds;

    /// <summary>Gets the clinicians in the selected clinic.</summary>
    public IReadOnlyList<Doctor> Doctors { get; private set; } = [];

    /// <summary>Gets the patient workflow records in the selected clinic.</summary>
    public IReadOnlyList<Patient> Patients { get; private set; } = [];

    /// <summary>Gets the appointments in the selected clinic.</summary>
    public IReadOnlyList<Appointment> Appointments { get; private set; } = [];

    /// <summary>Loads the dashboard records from one Cosmos DB partition.</summary>
    public async Task OnGetAsync(string? clinicId, CancellationToken cancellationToken)
    {
        ClinicId = ClinicSelection.Resolve(clinicId, dataService.ClinicIds);
        var doctorsTask = dataService.GetDoctorsAsync(ClinicId, cancellationToken);
        var patientsTask = dataService.GetPatientsAsync(ClinicId, cancellationToken);
        var appointmentsTask = dataService.GetAppointmentsAsync(ClinicId, cancellationToken);
        await Task.WhenAll(doctorsTask, patientsTask, appointmentsTask);
        Doctors = await doctorsTask;
        Patients = await patientsTask;
        Appointments = await appointmentsTask;
    }
}
