using HealthcareOperations.Web.Models;

namespace HealthcareOperations.Web.Services;

/// <summary>
/// Keeps local startup usable while clearly reporting missing Azure configuration.
/// </summary>
public sealed class UnavailableCareDataService : ICareDataService
{
    /// <inheritdoc />
    public IReadOnlyList<string> ClinicIds { get; } = ["clinic-north"];

    /// <inheritdoc />
    public Task<IReadOnlyList<Doctor>> GetDoctorsAsync(string clinicId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Doctor>>([]);

    /// <inheritdoc />
    public Task<Doctor?> GetDoctorAsync(string id, string clinicId, CancellationToken cancellationToken = default) =>
        Task.FromResult<Doctor?>(null);

    /// <inheritdoc />
    public Task<IReadOnlyList<Patient>> GetPatientsAsync(string clinicId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Patient>>([]);

    /// <inheritdoc />
    public Task<Patient?> GetPatientAsync(string id, string clinicId, CancellationToken cancellationToken = default) =>
        Task.FromResult<Patient?>(null);

    /// <inheritdoc />
    public Task<IReadOnlyList<Appointment>> GetAppointmentsAsync(string clinicId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Appointment>>([]);

    /// <inheritdoc />
    public Task<Appointment?> GetAppointmentAsync(string id, string clinicId, CancellationToken cancellationToken = default) =>
        Task.FromResult<Appointment?>(null);

    /// <inheritdoc />
    public Task<bool> UpdateAppointmentStatusAsync(
        string id,
        string clinicId,
        string status,
        CancellationToken cancellationToken = default) => Task.FromResult(false);
}