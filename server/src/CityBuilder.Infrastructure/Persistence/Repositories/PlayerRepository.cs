using CityBuilder.Application.Players;
using CityBuilder.Domain.Players;
using CityBuilder.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;

namespace CityBuilder.Infrastructure.Persistence.Repositories;

/// <summary><see cref="IPlayerRepository"/> over <see cref="CityBuilderDbContext"/>, mapping <see cref="PlayerRow"/> explicitly. Scoped, like the context.</summary>
/// <param name="db">The request's context.</param>
/// <param name="timeProvider">The server clock; it stamps <c>created_at</c> of a new player.</param>
/// <exception cref="ArgumentNullException">A parameter is null.</exception>
public sealed class PlayerRepository(CityBuilderDbContext db, TimeProvider timeProvider) : IPlayerRepository
{
    /// <summary>The request's context.</summary>
    private readonly CityBuilderDbContext _db = db ?? throw new ArgumentNullException(nameof(db));
    /// <summary>The server clock for <c>created_at</c>.</summary>
    private readonly TimeProvider _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));

    /// <inheritdoc />
    public async Task<Player?> FindByDevNameAsync(string devName, CancellationToken cancellationToken)
    {
        // A read that changes nothing: not tracked (06, EF Core conventions).
        PlayerRow? row = await _db.Players.AsNoTracking().SingleOrDefaultAsync(player => player.DevName == devName, cancellationToken);
        return row is null ? null : new Player(row.Id, row.DevName, row.InstallSecretHash);
    }

    /// <inheritdoc />
    public async Task<Player?> FindByInstallSecretHashAsync(byte[] installSecretHash, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(installSecretHash);

        PlayerRow? row = await _db.Players.AsNoTracking()
            .SingleOrDefaultAsync(player => player.InstallSecretHash == installSecretHash, cancellationToken);
        return row is null ? null : Map(row);
    }

    /// <inheritdoc />
    public async Task<Player?> FindByIdAsync(Guid playerId, CancellationToken cancellationToken)
    {
        PlayerRow? row = await _db.Players.AsNoTracking()
            .SingleOrDefaultAsync(player => player.Id == playerId, cancellationToken);
        return row is null ? null : Map(row);
    }

    /// <inheritdoc />
    public async Task<Player?> FindByRecoveryCodeLookupAsync(byte[] recoveryCodeLookup, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(recoveryCodeLookup);

        PlayerRow? row = await _db.Players.AsNoTracking()
            .SingleOrDefaultAsync(player => player.RecoveryCodeLookup == recoveryCodeLookup, cancellationToken);
        return row is null ? null : Map(row);
    }

    /// <inheritdoc />
    public void Add(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);

        _db.Players.Add(new PlayerRow
        {
            Id = player.Id,
            DevName = player.DevName,
            InstallSecretHash = player.InstallSecretHash,
            RecoveryCodeLookup = player.RecoveryCodeLookup,
            RecoveryCodeHash = player.RecoveryCodeHash,
            RecoveryCodeSalt = player.RecoveryCodeSalt,
            DeletionRequestedAt = player.DeletionRequestedAt,
            DeletedAt = player.DeletedAt,
            CreatedAt = _timeProvider.GetUtcNow(),
        });
    }

    /// <inheritdoc />
    public Task SetRecoveryCodeAsync(Guid playerId, byte[] lookup, byte[] hash, byte[] salt, CancellationToken cancellationToken) =>
        _db.Players
            .Where(p => p.Id == playerId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(p => p.RecoveryCodeLookup, lookup)
                    .SetProperty(p => p.RecoveryCodeHash, hash)
                    .SetProperty(p => p.RecoveryCodeSalt, salt),
                cancellationToken);

    /// <inheritdoc />
    public Task TransferInstallSecretAndClearRecoveryAsync(Guid playerId, byte[] newInstallSecretHash, CancellationToken cancellationToken) =>
        _db.Players
            .Where(p => p.Id == playerId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(p => p.InstallSecretHash, newInstallSecretHash)
                    .SetProperty(p => p.RecoveryCodeLookup, (byte[]?)null)
                    .SetProperty(p => p.RecoveryCodeHash, (byte[]?)null)
                    .SetProperty(p => p.RecoveryCodeSalt, (byte[]?)null),
                cancellationToken);

    /// <inheritdoc />
    public Task RequestDeletionAsync(Guid playerId, DateTimeOffset requestedAt, CancellationToken cancellationToken) =>
        _db.Players
            .Where(p => p.Id == playerId && p.DeletionRequestedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(p => p.DeletionRequestedAt, requestedAt)
                    .SetProperty(p => p.RecoveryCodeLookup, (byte[]?)null)
                    .SetProperty(p => p.RecoveryCodeHash, (byte[]?)null)
                    .SetProperty(p => p.RecoveryCodeSalt, (byte[]?)null),
                cancellationToken);

    /// <inheritdoc />
    public async Task<int> PurgeExpiredDeletionsAsync(DateTimeOffset cutoff, DateTimeOffset purgedAt, CancellationToken cancellationToken)
    {
        List<Guid> playerIds = await _db.Players
            .AsNoTracking()
            .Where(p => p.DeletionRequestedAt != null && p.DeletionRequestedAt <= cutoff && p.DeletedAt == null)
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);

        if (playerIds.Count == 0)
        {
            return 0;
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        // Delete city (cascades to all city_* tables), receipts, events, and refresh tokens; ledger_entries stays intact and auditable.
        await _db.Cities.Where(c => playerIds.Contains(c.PlayerId)).ExecuteDeleteAsync(cancellationToken);
        await _db.CommandReceipts.Where(r => playerIds.Contains(r.PlayerId)).ExecuteDeleteAsync(cancellationToken);
        await _db.PlayerEvents.Where(e => playerIds.Contains(e.PlayerId)).ExecuteDeleteAsync(cancellationToken);
        await _db.RefreshTokens.Where(t => playerIds.Contains(t.PlayerId)).ExecuteDeleteAsync(cancellationToken);
        await _db.Players
            .Where(p => playerIds.Contains(p.Id))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(p => p.DevName, (string?)null)
                    .SetProperty(p => p.InstallSecretHash, (byte[]?)null)
                    .SetProperty(p => p.RecoveryCodeLookup, (byte[]?)null)
                    .SetProperty(p => p.RecoveryCodeHash, (byte[]?)null)
                    .SetProperty(p => p.RecoveryCodeSalt, (byte[]?)null)
                    .SetProperty(p => p.DeletedAt, purgedAt),
                cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return playerIds.Count;
    }

    /// <summary>Maps a persistence row to a <see cref="Player"/> domain entity.</summary>
    /// <param name="row">The database row.</param>
    /// <returns>The domain player.</returns>
    private static Player Map(PlayerRow row) =>
        new(row.Id, row.DevName, row.InstallSecretHash, row.RecoveryCodeLookup, row.RecoveryCodeHash, row.RecoveryCodeSalt,
            row.DeletionRequestedAt, row.DeletedAt);
}
