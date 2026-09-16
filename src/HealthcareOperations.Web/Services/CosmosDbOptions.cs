namespace HealthcareOperations.Web.Services;

/// <summary>
/// Defines the non-secret Cosmos DB runtime settings supplied by infrastructure.
/// </summary>
public sealed class CosmosDbOptions
{
    /// <summary>Gets the configuration section name.</summary>
    public const string SectionName = "CosmosDb";

    /// <summary>Gets or sets the Cosmos DB account endpoint.</summary>
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>Gets or sets the database name.</summary>
    public string DatabaseName { get; set; } = "healthcare";

    /// <summary>Gets or sets the container name.</summary>
    public string ContainerName { get; set; } = "healthcare";

    /// <summary>Gets or sets whether deterministic seed initialization runs at startup.</summary>
    public bool SeedOnStartup { get; set; }
}