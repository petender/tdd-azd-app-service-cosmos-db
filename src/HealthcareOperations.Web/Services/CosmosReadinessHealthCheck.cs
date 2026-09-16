using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace HealthcareOperations.Web.Services;

/// <summary>
/// Verifies that the configured container is reachable with the current identity.
/// </summary>
public sealed class CosmosReadinessHealthCheck(
    CosmosClient cosmosClient,
    IOptions<CosmosDbOptions> options) : IHealthCheck
{
    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var container = cosmosClient.GetContainer(options.Value.DatabaseName, options.Value.ContainerName);
            await container.ReadContainerAsync(cancellationToken: cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception exception) when (exception is CosmosException or OperationCanceledException)
        {
            return HealthCheckResult.Unhealthy("The configured data store is unavailable.");
        }
    }
}