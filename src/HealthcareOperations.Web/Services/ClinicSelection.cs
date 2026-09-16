namespace HealthcareOperations.Web.Services;

/// <summary>
/// Resolves a requested clinic against the configured synthetic partitions.
/// </summary>
public static class ClinicSelection
{
    /// <summary>Returns a known clinic identifier or the first configured clinic.</summary>
    public static string Resolve(string? requestedClinicId, IReadOnlyList<string> clinicIds) =>
        clinicIds.Contains(requestedClinicId, StringComparer.OrdinalIgnoreCase) ? requestedClinicId! : clinicIds.First();
}