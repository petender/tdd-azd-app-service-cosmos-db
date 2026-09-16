using System.Text.Json.Serialization;

namespace HealthcareOperations.Web.Models;

/// <summary>
/// Defines the shared identity and partition fields for synthetic healthcare documents.
/// </summary>
public abstract class HealthcareDocument
{
    /// <summary>Gets or sets the stable synthetic document identifier.</summary>
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    /// <summary>Gets or sets the fictional clinic partition identifier.</summary>
    [JsonPropertyName("clinicId")]
    public string ClinicId { get; set; } = string.Empty;

    /// <summary>Gets or sets the document discriminator used by bounded queries.</summary>
    [JsonPropertyName("documentType")]
    public string DocumentType { get; set; } = string.Empty;

    /// <summary>Gets or sets whether the document is synthetic demo data.</summary>
    [JsonPropertyName("isSynthetic")]
    public bool IsSynthetic { get; set; } = true;
}