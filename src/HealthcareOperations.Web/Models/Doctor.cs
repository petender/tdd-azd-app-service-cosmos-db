namespace HealthcareOperations.Web.Models;

/// <summary>
/// Represents a fictional clinician available for demo care coordination.
/// </summary>
public sealed class Doctor : HealthcareDocument
{
    /// <summary>Gets or sets the fictional display name.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Gets or sets the clinical specialty.</summary>
    public string Specialty { get; set; } = string.Empty;

    /// <summary>Gets or sets the fictional care team.</summary>
    public string CareTeam { get; set; } = string.Empty;

    /// <summary>Gets or sets the current availability label.</summary>
    public string Availability { get; set; } = string.Empty;
}