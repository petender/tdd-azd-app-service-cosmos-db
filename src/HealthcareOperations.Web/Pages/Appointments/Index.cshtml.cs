using HealthcareOperations.Web.Models;
using HealthcareOperations.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HealthcareOperations.Web.Pages.Appointments;

/// <summary>Lists the fictional appointment workflow.</summary>
public sealed class IndexModel(ICareDataService dataService) : PageModel
{
    /// <summary>Gets the selected clinic.</summary>
    public string ClinicId { get; private set; } = string.Empty;

    /// <summary>Gets the appointments.</summary>
    public IReadOnlyList<Appointment> Appointments { get; private set; } = [];

    /// <summary>Gets patient records keyed by identifier.</summary>
    public IReadOnlyDictionary<string, Patient> Patients { get; private set; } = new Dictionary<string, Patient>();

    /// <summary>Loads the appointment workflow.</summary>
    public async Task OnGetAsync(string? clinicId, CancellationToken cancellationToken)
    {
        ClinicId = ClinicSelection.Resolve(clinicId, dataService.ClinicIds);
        var appointmentsTask = dataService.GetAppointmentsAsync(ClinicId, cancellationToken);
        var patientsTask = dataService.GetPatientsAsync(ClinicId, cancellationToken);
        await Task.WhenAll(appointmentsTask, patientsTask);
        Appointments = await appointmentsTask;
        Patients = (await patientsTask).ToDictionary(patient => patient.Id);
    }
}