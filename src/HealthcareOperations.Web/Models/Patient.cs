namespace HealthcareOperations.Web.Models;

/// <summary>
/// Represents a fictional, non-PHI patient workflow record.
/// </summary>
public sealed class Patient : HealthcareDocument
{
    /// <summary>Gets or sets the visibly fictional display alias.</summary>
    public string DisplayAlias { get; set; } = string.Empty;

    /// <summary>Gets or sets the broad age band.</summary>
    public string AgeBand { get; set; } = string.Empty;

    /// <summary>Gets or sets the assigned clinician identifier.</summary>
    public string DoctorId { get; set; } = string.Empty;

    /// <summary>Gets or sets the care pathway.</summary>
    public string CarePathway { get; set; } = string.Empty;

    /// <summary>Gets or sets the coordination status.</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>Gets or sets the next review date.</summary>
    public DateOnly NextReviewDate { get; set; }
}