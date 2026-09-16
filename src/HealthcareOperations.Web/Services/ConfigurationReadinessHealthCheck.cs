using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HealthcareOperations.Web.Services;

/// <summary>
/// Reports that local startup is live but not ready until Cosmos DB is configured.
/// </summary>
public sealed class ConfigurationReadinessHealthCheck : IHealthCheck
{
    /// <inheritdoc />
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(HealthCheckResult.Unhealthy("Cosmos DB configuration is required."));
}