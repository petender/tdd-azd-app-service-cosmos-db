using HealthcareOperations.Web.Models;

namespace HealthcareOperations.Web.Services;

/// <summary>
/// Provides bounded access to synthetic care coordination records.
/// </summary>
public interface ICareDataService
{
    /// <summary>Gets the known fictional clinic partitions.</summary>
    IReadOnlyList<string> ClinicIds { get; }

    /// <summary>Gets a bounded list of clinicians for a clinic.</summary>
    Task<IReadOnlyList<Doctor>> GetDoctorsAsync(string clinicId, CancellationToken cancellationToken = default);

    /// <summary>Gets a clinician by identifier and clinic partition.</summary>
    Task<Doctor?> GetDoctorAsync(string id, string clinicId, CancellationToken cancellationToken = default);

    /// <summary>Gets a bounded list of patient workflow records for a clinic.</summary>
    Task<IReadOnlyList<Patient>> GetPatientsAsync(string clinicId, CancellationToken cancellationToken = default);

    /// <summary>Gets a patient workflow record by identifier and clinic partition.</summary>
    Task<Patient?> GetPatientAsync(string id, string clinicId, CancellationToken cancellationToken = default);

    /// <summary>Gets a bounded list of appointments for a clinic.</summary>
    Task<IReadOnlyList<Appointment>> GetAppointmentsAsync(string clinicId, CancellationToken cancellationToken = default);

    /// <summary>Gets an appointment by identifier and clinic partition.</summary>
    Task<Appointment?> GetAppointmentAsync(string id, string clinicId, CancellationToken cancellationToken = default);

    /// <summary>Updates an appointment to an allowed workflow status.</summary>
    Task<bool> UpdateAppointmentStatusAsync(
        string id,
        string clinicId,
        string status,
        CancellationToken cancellationToken = default);
}