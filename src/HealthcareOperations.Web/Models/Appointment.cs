namespace HealthcareOperations.Web.Models;

/// <summary>
/// Represents a fictional care coordination appointment.
/// </summary>
public sealed class Appointment : HealthcareDocument
{
    /// <summary>Gets or sets the fictional patient identifier.</summary>
    public string PatientId { get; set; } = string.Empty;

    /// <summary>Gets or sets the fictional clinician identifier.</summary>
    public string DoctorId { get; set; } = string.Empty;

    /// <summary>Gets or sets the scheduled UTC time.</summary>
    public DateTimeOffset ScheduledAt { get; set; }

    /// <summary>Gets or sets the bounded appointment category.</summary>
    public string VisitType { get; set; } = string.Empty;

    /// <summary>Gets or sets the operational status.</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>Gets or sets the delivery channel.</summary>
    public string Channel { get; set; } = string.Empty;
}