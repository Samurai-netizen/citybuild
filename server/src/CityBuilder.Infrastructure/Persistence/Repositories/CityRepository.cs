using CityBuilder.Application.Cities;
using CityBuilder.Application.Content;
using CityBuilder.Application.Persistence;
using CityBuilder.Domain.Commands;
using CityBuilder.Domain.Ledger;
using CityBuilder.Infrastructure.Persistence.Mapping;
using CityBuilder.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;

namespace CityBuilder.Infrastructure.Persistence.Repositories;

/// <summary>
/// <see cref="ICityRepository"/> over <see cref="CityBuilderDbContext"/>: loads a city's rows tracked and maps them with
/// <see cref="CityMapping"/>; <see cref="Save"/> merges the mapped rows into the tracked ones, so EF writes only what changed. Scoped, one
/// per request, like the context. A load locks the city's row (<c>SELECT … FOR UPDATE</c>) for the rest of the request's transaction,
/// which <see cref="Application.Cities.CityTransactionRunner"/> begins. As <see cref="INewCityRepository"/> it inserts a new player's city, the
/// one write without that lock (ADR-0009).
/// </summary>
/// <param name="db">The request's context.</param>
/// <param name="timeProvider">The server clock; it stamps the wall times of the rows a save writes.</param>
/// <exception cref="ArgumentNullException">A parameter is null.</exception>
public sealed class CityRepository(CityBuilderDbContext db, TimeProvider timeProvider) : ICityRepository, INewCityRepository, ICityContentVersionReader
{
    /// <summary>The request's context; it tracks the loaded rows until the unit of work writes them.</summary>
    private readonly CityBuilderDbContext _db = db ?? throw new ArgumentNullException(nameof(db));
    /// <summary>The server clock for <c>created_at</c> and <c>updated_at</c>.</summary>
    private readonly TimeProvider _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));

    /// <inheritdoc />
    public async Task<CityAggregate> LoadForUpdateAsync(Guid playerId, CancellationToken cancellationToken)
    {
        if (_db.Database.CurrentTransaction is null)
        {
            // Outside a transaction the lock would end with the statement, and the write after it would be unguarded.
            throw new InvalidOperationException("A city is loaded for update only inside the request's transaction (ICityTransactionRunner).");
        }

        if (_db.Cities.Local.Count > 0)
        {
            throw new InvalidOperationException("This request has already loaded a city: a request locks only the acting player's city, once.");
        }

        CityRow city = await LockAsync(playerId, cancellationToken) ?? throw new CityNotFoundException($"Player {playerId} has no accessible city.");
        return CityMapping.ToAggregate(await CityRowsLoader.LoadAsync(_db, city, tracked: true, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<string> ReadAsync(Guid playerId, CancellationToken cancellationToken) =>
        await _db.Cities.AsNoTracking()
            .Where(city => city.PlayerId == playerId
                && _db.Players.Any(player => player.Id == city.PlayerId && player.DeletionRequestedAt == null && player.DeletedAt == null))
            .Select(city => city.ContentVersion)
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new CityNotFoundException($"Player {playerId} has no accessible city.");

    /// <summary>
    /// Locks the player's city row (<c>SELECT … FOR UPDATE</c>), waiting at most the transaction's lock timeout, and loads it tracked. The
    /// active account is then held for share until commit, so deletion cannot commit during city work.
    /// </summary>
    /// <param name="playerId">The acting player.</param>
    /// <param name="cancellationToken">Cancels the wait and the load.</param>
    /// <returns>The city row, or <see langword="null"/> for a missing city or inactive account.</returns>
    /// <exception cref="ConcurrencyConflictException">The lock wasn't granted within the lock timeout.</exception>
    private async Task<CityRow?> LockAsync(Guid playerId, CancellationToken cancellationToken)
    {
        try
        {
            // Not composed further (a SingleOrDefault would wrap it in a subquery): the statement is exactly the one of 06.
            List<CityRow> rows = await _db.Cities
                .FromSql($"SELECT * FROM cities WHERE player_id = {playerId} FOR UPDATE")
                .ToListAsync(cancellationToken);
            if (rows.SingleOrDefault() is not { } city)
            {
                return null;
            }

            // A separate READ COMMITTED statement sees deletion even if we waited for the city.
            // FOR SHARE conflicts with the deletion update and closes the gap between check and commit.
            List<Guid> active = await _db.Database.SqlQuery<Guid>(
                $"SELECT id FROM players WHERE id = {playerId} AND deletion_requested_at IS NULL AND deleted_at IS NULL FOR SHARE")
                .ToListAsync(cancellationToken);
            return active.Count == 1 ? city : null;
        }
        catch (Exception exception) when (PostgresErrors.IsLockTimeout(exception))
        {
            throw new ConcurrencyConflictException(
                $"The city or account of player {playerId} stayed locked by another request for longer than the lock timeout.", exception);
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// A loaded city's rows are updated in place: changed values are written, new rows inserted, a good a store no longer holds set to 0
    /// (never deleted), and a building, need, research, road or trip the state no longer has deleted (a delivered need, a removed road, an
    /// arrived trip). A city this context doesn't track is inserted with all its rows. Wall times come from one reading of the clock.
    /// </remarks>
    public void Save(CityAggregate city, IReadOnlyList<LedgerEntry> ledger, CommandReceipt? receipt)
    {
        ArgumentNullException.ThrowIfNull(city);
        ArgumentNullException.ThrowIfNull(ledger);

        DateTimeOffset now = _timeProvider.GetUtcNow();
        CityRows rows = CityMapping.ToRows(city);
        rows.City.StateVersion = checked(city.StateVersion + 1);
        rows.City.UpdatedAt = now;

        CityRow? tracked = _db.Cities.Local.FirstOrDefault(row => row.Id == city.CityId);
        if (tracked is null)
        {
            rows.City.CreatedAt = now;
            _db.Cities.Add(rows.City);
            _db.CityBuildings.AddRange(rows.Buildings);
            _db.CityStores.AddRange(rows.Stores);
            _db.CityProjectNeeds.AddRange(rows.ProjectNeeds);
            _db.CityResearch.AddRange(rows.Research);
            _db.CityResearchNeeds.AddRange(rows.ResearchNeeds);
            _db.CityRoads.AddRange(rows.Roads);
            _db.CityTrips.AddRange(rows.Trips);
            _db.CityCouriers.AddRange(rows.Couriers);
            _db.CityCourierLoads.AddRange(rows.CourierLoads);
            _db.CityRouteActions.AddRange(rows.RouteActions);
            _db.CityDeliveryLines.AddRange(rows.DeliveryLines);
            _db.CityGoals.AddRange(rows.Goals);
            _db.CityChronicleCounters.AddRange(rows.ChronicleCounters);
            _db.CityDecorations.AddRange(rows.Decorations);
            _db.CityOrders.AddRange(rows.Orders);
            _db.CityOrderGoods.AddRange(rows.OrderGoods);
            _db.CityPlacedDecorations.AddRange(rows.PlacedDecorations);
        }
        else
        {
            rows.City.CreatedAt = tracked.CreatedAt;
            _db.Entry(tracked).CurrentValues.SetValues(rows.City);
            Merge(_db.CityBuildings, city.CityId, rows.Buildings, row => row.CityId, row => row.BuildingId);
            MergeStores(city.CityId, rows.Stores);
            Merge(_db.CityProjectNeeds, city.CityId, rows.ProjectNeeds, row => row.CityId, row => (row.BuildingId, row.ItemId));
            Merge(_db.CityResearch, city.CityId, rows.Research, row => row.CityId, row => row.ResearchId);
            Merge(_db.CityResearchNeeds, city.CityId, rows.ResearchNeeds, row => row.CityId, row => row.ItemId);
            Merge(_db.CityRoads, city.CityId, rows.Roads, row => row.CityId, row => (row.X, row.Y));
            Merge(_db.CityTrips, city.CityId, rows.Trips, row => row.CityId, row => row.TripId);
            Merge(_db.CityCouriers, city.CityId, rows.Couriers, row => row.CityId, row => (row.StationId, row.Slot));
            Merge(_db.CityCourierLoads, city.CityId, rows.CourierLoads, row => row.CityId, row => (row.StationId, row.Slot, row.ItemId, row.FromBuildingId));
            Merge(_db.CityRouteActions, city.CityId, rows.RouteActions, row => row.CityId, row => (row.StationId, row.Slot, row.StopIndex, row.ActionIndex));
            Merge(_db.CityDeliveryLines, city.CityId, rows.DeliveryLines, row => row.CityId, row => row.LineId);
            Merge(_db.CityGoals, city.CityId, rows.Goals, row => row.CityId, row => row.GoalId);
            Merge(_db.CityChronicleCounters, city.CityId, rows.ChronicleCounters, row => row.CityId, row => row.ItemId);
            Merge(_db.CityDecorations, city.CityId, rows.Decorations, row => row.CityId, row => row.DecorationId);
            Merge(_db.CityOrders, city.CityId, rows.Orders, row => row.CityId, row => row.Slot);
            Merge(_db.CityOrderGoods, city.CityId, rows.OrderGoods, row => row.CityId, row => (row.Slot, row.ItemId));
            Merge(_db.CityPlacedDecorations, city.CityId, rows.PlacedDecorations, row => row.CityId, row => (row.X, row.Y));
        }

        _db.LedgerEntries.AddRange(ledger.Select(entry => LedgerMapping.ToRow(city.CityId, entry, now)));
        if (receipt is not null)
        {
            _db.CommandReceipts.Add(LedgerMapping.ToRow(city.PlayerId, receipt, now));
        }
    }

    /// <inheritdoc />
    /// <remarks>The insert of <see cref="Save"/> for a city this context doesn't track.</remarks>
    public void Add(CityAggregate city, IReadOnlyList<LedgerEntry> startingGrant)
    {
        ArgumentNullException.ThrowIfNull(city);
        if (city.StateVersion != 0 || _db.Cities.Local.Any(row => row.Id == city.CityId))
        {
            throw new InvalidOperationException($"City {city.CityId} is not new: it is loaded or staged already, or its state version isn't 0.");
        }

        Save(city, startingGrant, receipt: null);
    }

    /// <summary>
    /// Merges the city's store rows into the tracked ones: changed quantities are written, new goods inserted, and a tracked good missing
    /// from <paramref name="rows"/> (the engine dropped it at 0) is set to 0, never deleted (<c>06</c>, <c>city_stores</c>).
    /// </summary>
    /// <param name="cityId">The city.</param>
    /// <param name="rows">The store rows of the city as it is now.</param>
    private void MergeStores(Guid cityId, IReadOnlyList<CityStoreRow> rows)
    {
        var held = rows.Select(row => (row.BuildingId, row.ItemId)).ToHashSet();
        List<CityStoreRow> emptied = _db.CityStores.Local
            .Where(row => row.CityId == cityId && !held.Contains((row.BuildingId, row.ItemId)))
            .Select(row => new CityStoreRow { CityId = cityId, BuildingId = row.BuildingId, ItemId = row.ItemId, Quantity = 0 })
            .ToList();

        Merge(_db.CityStores, cityId, [.. rows, .. emptied], row => row.CityId, row => (row.BuildingId, row.ItemId));
    }

    /// <summary>
    /// Merges one child table's rows of the city into the tracked ones: a row with a tracked key gets the new values, a new key is inserted,
    /// and a tracked row whose key is missing from <paramref name="rows"/> is deleted (callers that must keep such rows handle them first).
    /// </summary>
    /// <typeparam name="TRow">The row class.</typeparam>
    /// <typeparam name="TKey">The key of a row inside its city.</typeparam>
    /// <param name="set">The table.</param>
    /// <param name="cityId">The city.</param>
    /// <param name="rows">The rows of the city as it is now.</param>
    /// <param name="cityOf">The city id of a row.</param>
    /// <param name="keyOf">The key of a row inside its city.</param>
    private void Merge<TRow, TKey>(
        DbSet<TRow> set, Guid cityId, IReadOnlyList<TRow> rows, Func<TRow, Guid> cityOf, Func<TRow, TKey> keyOf)
        where TRow : class
        where TKey : notnull
    {
        var tracked = set.Local.Where(row => cityOf(row) == cityId).ToDictionary(keyOf);
        var current = new HashSet<TKey>();
        foreach (TRow row in rows)
        {
            TKey key = keyOf(row);
            current.Add(key);
            if (tracked.TryGetValue(key, out TRow? existing))
            {
                _db.Entry(existing).CurrentValues.SetValues(row);
            }
            else
            {
                set.Add(row);
            }
        }

        foreach (KeyValuePair<TKey, TRow> stale in tracked.Where(pair => !current.Contains(pair.Key)))
        {
            set.Remove(stale.Value);
        }
    }
}
