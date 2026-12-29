using CityBuilder.Application.Commands;
using CityBuilder.Application.Content;

namespace CityBuilder.Application.Cities;

/// <summary>Advances an eligible development city through a simulated offline interval.</summary>
public sealed class OfflineTimeSkip
{
    /// <summary>Creates the development settlement use case.</summary>
    public OfflineTimeSkip(ICityTransactionRunner transactions, ICommandReceiptRepository receipts, IContentProvider content,
        TimeProvider timeProvider, PresencePolicy presence)
    {
        ArgumentNullException.ThrowIfNull(transactions);
        ArgumentNullException.ThrowIfNull(receipts);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(presence);
    }

    /// <summary>Settles a city and returns the resulting simulation clock.</summary>
    public Task<long> ExecuteAsync(Guid playerId, Guid requestId, int seconds, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
