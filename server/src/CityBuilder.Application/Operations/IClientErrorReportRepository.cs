using CityBuilder.Domain.Operations;

namespace CityBuilder.Application.Operations;

/// <summary>
/// Write-only persistence port for bounded, anonymous client error reports (M1-13 part C).
/// Reports are stored without player identifiers and pruned after the 30-day retention window.
/// </summary>
public interface IClientErrorReportRepository
{
    /// <summary>Persists one validated client error report.</summary>
    /// <param name="report">The bounded, personal-data-free report to store.</param>
    /// <param name="cancellationToken">Cancels the database write.</param>
    /// <returns>A task that completes when the row is committed.</returns>
    Task AddAsync(ClientErrorReport report, CancellationToken cancellationToken);
}
