using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CityBuilder.Application.Commands;
using CityBuilder.Application.Content;
using CityBuilder.Domain.Commands;
using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Application.Cities;

/// <summary>Advances an eligible development city through a simulated offline interval. Only the standalone developer tool calls this use case.</summary>
/// <param name="transactions">Runs work with the city row locked.</param>
/// <param name="receipts">Reads committed results for duplicate commands.</param>
/// <param name="content">The same content the development API uses.</param>
/// <param name="timeProvider">The real UTC clock of the development server.</param>
/// <param name="presence">The grace interval used for ordinary elapsed time before the skip.</param>
public sealed class OfflineTimeSkip(ICityTransactionRunner transactions, ICommandReceiptRepository receipts, IContentProvider content,
    TimeProvider timeProvider, PresencePolicy presence)
{
    /// <summary>The receipt kind reserved for Telegram skips.</summary>
    private const string _commandType = "dev.telegram.offline-skip";

    /// <summary>The maximum duration of one skip, one day in simulated seconds.</summary>
    public const int MaximumSeconds = 86_400;

    /// <summary>Settles a city and returns the resulting simulation clock.</summary>
    /// <param name="playerId">The eligible development player resolved by the operator's configuration.</param>
    /// <param name="requestId">The stable reference for this Telegram message.</param>
    /// <param name="seconds">The number of offline simulation seconds.</param>
    /// <param name="cancellationToken">Cancels work before commit.</param>
    public Task<long> ExecuteAsync(Guid playerId, Guid requestId, int seconds, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(seconds, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(seconds, MaximumSeconds);
        if (requestId == Guid.Empty)
        {
            throw new ArgumentException("A skip requires a request id.", nameof(requestId));
        }

        return transactions.RunAsync(playerId, (transaction, token) => SkipAsync(transaction, requestId, seconds, token), cancellationToken);
    }

    /// <summary>Checks replay, advances real and offline time in order, and saves both advances and their receipt together.</summary>
    private async Task<long> SkipAsync(CityTransaction transaction, Guid requestId, int seconds, CancellationToken cancellationToken)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(seconds.ToString(CultureInfo.InvariantCulture)));
        CityAggregate city = transaction.City;
        CommandReceipt? previous = await receipts.FindAsync(city.PlayerId, requestId, cancellationToken);
        if (previous is not null)
        {
            if (previous.CommandType != _commandType || !previous.PayloadHash.SequenceEqual(hash))
            {
                throw new InvalidOperationException("This request id was used for a different command.");
            }

            return long.Parse(previous.ResponseJson, CultureInfo.InvariantCulture);
        }

        DateTimeOffset now = timeProvider.GetUtcNow();
        GameContent catalog = content.ForCity(city.ContentVersion);
        CitySettler normal = CitySettler.Begin(city, catalog, now, presence, markSeen: false);
        normal.Close();
        IReadOnlyList<LedgerEntry> realLedger = normal.LedgerEntries();
        CitySettler offline = CitySettler.BeginOfflineSkip(city, catalog, now, presence, seconds);
        offline.Close(requestId);
        long clock = city.State.Clock;
        var receipt = new CommandReceipt(requestId, _commandType, hash, clock.ToString(CultureInfo.InvariantCulture));
        await transaction.SaveAsync([.. realLedger, .. offline.LedgerEntries()], receipt, cancellationToken);
        return clock;
    }
}
