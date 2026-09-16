using HealthcareOperations.Web.Models;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Options;
using System.Net;

namespace HealthcareOperations.Web.Services;

/// <summary>
/// Reads and updates synthetic healthcare documents in Azure Cosmos DB for NoSQL.
/// </summary>
public sealed class CosmosCareDataService(
    CosmosClient cosmosClient,
    IOptions<CosmosDbOptions> options,
    ILogger<CosmosCareDataService> logger) : ICareDataService
{
    private const int MaximumResults = 50;
    private readonly Container _container = cosmosClient.GetContainer(options.Value.DatabaseName, options.Value.ContainerName);

    /// <inheritdoc />
    public IReadOnlyList<string> ClinicIds { get; } = ["clinic-north", "clinic-harbor", "clinic-garden"];

    /// <inheritdoc />
    public Task<IReadOnlyList<Doctor>> GetDoctorsAsync(string clinicId, CancellationToken cancellationToken = default) =>
        QueryAsync<Doctor>("doctor", clinicId, cancellationToken);

    /// <inheritdoc />
    public Task<Doctor?> GetDoctorAsync(string id, string clinicId, CancellationToken cancellationToken = default) =>
        ReadAsync<Doctor>(id, clinicId, cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<Patient>> GetPatientsAsync(string clinicId, CancellationToken cancellationToken = default) =>
        QueryAsync<Patient>("patient", clinicId, cancellationToken);

    /// <inheritdoc />
    public Task<Patient?> GetPatientAsync(string id, string clinicId, CancellationToken cancellationToken = default) =>
        ReadAsync<Patient>(id, clinicId, cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<Appointment>> GetAppointmentsAsync(string clinicId, CancellationToken cancellationToken = default) =>
        QueryAsync<Appointment>("appointment", clinicId, cancellationToken);

    /// <inheritdoc />
    public Task<Appointment?> GetAppointmentAsync(string id, string clinicId, CancellationToken cancellationToken = default) =>
        ReadAsync<Appointment>(id, clinicId, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> UpdateAppointmentStatusAsync(
        string id,
        string clinicId,
        string status,
        CancellationToken cancellationToken = default)
    {
        var allowedStatuses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Scheduled", "Checked in", "Completed", "Cancelled"
        };
        if (!allowedStatuses.Contains(status))
        {
            return false;
        }

        var appointment = await ReadAsync<Appointment>(id, clinicId, cancellationToken);
        if (appointment is null)
        {
            return false;
        }

        appointment.Status = status;
        var response = await _container.ReplaceItemAsync(
            appointment,
            appointment.Id,
            new PartitionKey(appointment.ClinicId),
            cancellationToken: cancellationToken);
        logger.LogInformation(
            "Updated synthetic appointment workflow status. ClinicId={ClinicId} RequestCharge={RequestCharge}",
            clinicId,
            response.RequestCharge);
        return true;
    }

    private async Task<T?> ReadAsync<T>(string id, string clinicId, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _container.ReadItemAsync<T>(
                id,
                new PartitionKey(clinicId),
                cancellationToken: cancellationToken);
            logger.LogDebug(
                "Completed synthetic point read. ClinicId={ClinicId} RequestCharge={RequestCharge}",
                clinicId,
                response.RequestCharge);
            return response.Resource;
        }
        catch (CosmosException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return default;
        }
    }

    private async Task<IReadOnlyList<T>> QueryAsync<T>(
        string documentType,
        string clinicId,
        CancellationToken cancellationToken)
    {
        var query = new QueryDefinition(
                "SELECT TOP @maximumResults * FROM c WHERE c.clinicId = @clinicId AND c.documentType = @documentType")
            .WithParameter("@maximumResults", MaximumResults)
            .WithParameter("@clinicId", clinicId)
            .WithParameter("@documentType", documentType);
        var requestOptions = new QueryRequestOptions
        {
            PartitionKey = new PartitionKey(clinicId),
            MaxItemCount = 25
        };
        using var iterator = _container.GetItemQueryIterator<T>(query, requestOptions: requestOptions);
        var results = new List<T>();
        double requestCharge = 0;
        while (iterator.HasMoreResults && results.Count < MaximumResults)
        {
            var response = await iterator.ReadNextAsync(cancellationToken);
            results.AddRange(response);
            requestCharge += response.RequestCharge;
        }

        logger.LogInformation(
            "Completed bounded synthetic record query. ClinicId={ClinicId} DocumentType={DocumentType} Count={Count} RequestCharge={RequestCharge}",
            clinicId,
            documentType,
            results.Count,
            requestCharge);
        return results;
    }
}