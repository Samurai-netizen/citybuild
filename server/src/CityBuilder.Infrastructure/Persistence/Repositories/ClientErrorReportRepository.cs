using CityBuilder.Application.Operations;
using CityBuilder.Domain.Operations;
using CityBuilder.Infrastructure.Persistence.Rows;

namespace CityBuilder.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core repository persisting bounded, personal-data-free client error reports to <c>client_error_reports</c> (M1-13 part C).
/// </summary>
/// <param name="db">The request's database context.</param>
public sealed class ClientErrorReportRepository(CityBuilderDbContext db) : IClientErrorReportRepository
{
    /// <inheritdoc />
    public async Task AddAsync(ClientErrorReport report, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(report);

        db.ClientErrorReports.Add(new ClientErrorReportRow
        {
            ClientVersion = report.ClientVersion,
            Platform = report.Platform,
            ErrorType = report.ErrorType,
            Message = report.Message,
            StackTrace = report.StackTrace,
            Context = report.Context,
            ReceivedAt = report.ReceivedAt,
        });

        await db.SaveChangesAsync(cancellationToken);
    }
}
