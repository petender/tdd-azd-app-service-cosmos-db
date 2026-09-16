using HealthcareOperations.Web.Models;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text.Json;

namespace HealthcareOperations.Web.Services;

/// <summary>
/// Creates deterministic synthetic documents without replacing existing records.
/// </summary>
public sealed class SyntheticDataSeeder(
    CosmosClient cosmosClient,
    IOptions<CosmosDbOptions> options,
    IWebHostEnvironment environment,
    ILogger<SyntheticDataSeeder> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.SeedOnStartup)
        {
            return;
        }

        var container = cosmosClient.GetContainer(options.Value.DatabaseName, options.Value.ContainerName);
        for (var attempt = 1; attempt <= 5 && !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                var created = 0;
                created += await SeedFileAsync<Doctor>(container, "doctors.json", stoppingToken);
                created += await SeedFileAsync<Patient>(container, "patients.json", stoppingToken);
                created += await SeedFileAsync<Appointment>(container, "appointments.json", stoppingToken);
                logger.LogInformation("Synthetic seed initialization completed. CreatedCount={CreatedCount}", created);
                return;
            }
            catch (Exception exception) when (exception is CosmosException or IOException or JsonException)
            {
                logger.LogWarning(
                    "Synthetic seed initialization attempt failed. Attempt={Attempt} ErrorType={ErrorType}",
                    attempt,
                    exception.GetType().Name);
                if (attempt < 5)
                {
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)), stoppingToken);
                }
            }
        }
    }

    private async Task<int> SeedFileAsync<T>(Container container, string fileName, CancellationToken cancellationToken)
        where T : HealthcareDocument
    {
        var path = Path.Combine(environment.ContentRootPath, "SeedData", fileName);
        if (!File.Exists(path))
        {
            logger.LogWarning("Synthetic seed file is missing. FileName={FileName}", fileName);
            return 0;
        }

        await using var stream = File.OpenRead(path);
        var documents = await JsonSerializer.DeserializeAsync<List<T>>(stream, SerializerOptions, cancellationToken) ?? [];
        var created = 0;
        foreach (var document in documents.Where(document => document.IsSynthetic))
        {
            try
            {
                await container.CreateItemAsync(
                    document,
                    new PartitionKey(document.ClinicId),
                    cancellationToken: cancellationToken);
                created++;
            }
            catch (CosmosException exception) when (exception.StatusCode == HttpStatusCode.Conflict)
            {
                logger.LogDebug(
                    "Synthetic seed document already exists. ClinicId={ClinicId} DocumentType={DocumentType}",
                    document.ClinicId,
                    document.DocumentType);
            }
        }

        return created;
    }
}