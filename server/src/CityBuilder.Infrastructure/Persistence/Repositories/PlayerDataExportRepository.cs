using CityBuilder.Application.Players;
using CityBuilder.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;

namespace CityBuilder.Infrastructure.Persistence.Repositories;

/// <summary>
/// Read-only repository that builds a <see cref="PlayerDataExport"/> for owner-handled privacy requests (M1-12 Part B). Never selects
/// secret hashes, refresh token hashes, or recovery code hashes.
/// </summary>
/// <param name="db">The request's context.</param>
/// <exception cref="ArgumentNullException"><paramref name="db"/> is null.</exception>
public sealed class PlayerDataExportRepository(CityBuilderDbContext db) : IPlayerDataExportRepository
{
    /// <summary>The database context.</summary>
    private readonly CityBuilderDbContext _db = db ?? throw new ArgumentNullException(nameof(db));

    /// <inheritdoc />
    public async Task<PlayerDataExport?> ExportAsync(Guid playerId, CancellationToken cancellationToken)
    {
        var player = await _db.Players
            .AsNoTracking()
            .Where(p => p.Id == playerId)
            .Select(p => new { p.Id, p.CreatedAt, p.DeletionRequestedAt, p.DeletedAt })
            .SingleOrDefaultAsync(cancellationToken);

        if (player is null)
        {
            return null;
        }

        CityRow? city = await _db.Cities
            .AsNoTracking()
            .SingleOrDefaultAsync(c => c.PlayerId == playerId, cancellationToken);

        int receiptCount = await _db.CommandReceipts
            .AsNoTracking()
            .CountAsync(r => r.PlayerId == playerId, cancellationToken);

        List<ExportedLedgerEntry> ledger = city is null
            ? []
            : await _db.LedgerEntries
                .AsNoTracking()
                .Where(e => e.CityId == city.Id)
                .OrderBy(e => e.Id)
                .Select(e => new ExportedLedgerEntry(e.Id, e.ItemId, e.Delta, e.BalanceAfter, e.Reason, e.CreatedAt))
                .ToListAsync(cancellationToken);

        return new PlayerDataExport(
            player.Id,
            player.CreatedAt,
            player.DeletionRequestedAt,
            player.DeletedAt,
            city?.Id,
            city?.TownName,
            city?.Era ?? 0,
            city?.Purse ?? 0,
            receiptCount,
            ledger);
    }
}
