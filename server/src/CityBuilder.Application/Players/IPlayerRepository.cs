using CityBuilder.Domain.Players;

namespace CityBuilder.Application.Players;

/// <summary>
/// The port to the stored players (<c>core-instructions/06-data-model.md</c>, <c>players</c>). The dev login (M0-25) finds a player by
/// name or adds a new one; <see cref="Persistence.IUnitOfWork.SaveChangesAsync"/> writes the addition.
/// </summary>
public interface IPlayerRepository
{
    /// <summary>Finds the player with the dev login name.</summary>
    /// <param name="devName">The name, compared exactly.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The player, or <see langword="null"/> when no player has that name.</returns>
    Task<Player?> FindByDevNameAsync(string devName, CancellationToken cancellationToken);

    /// <summary>Finds the guest player bound to the given install secret SHA-256 hash.</summary>
    /// <param name="installSecretHash">The 32-byte SHA-256 hash of the install secret.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The player, or <see langword="null"/> when no player has that hash.</returns>
    Task<Player?> FindByInstallSecretHashAsync(byte[] installSecretHash, CancellationToken cancellationToken);

    /// <summary>Finds the player with the given id.</summary>
    /// <param name="playerId">The player's id.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The player, or <see langword="null"/> when no player has that id.</returns>
    Task<Player?> FindByIdAsync(Guid playerId, CancellationToken cancellationToken);

    /// <summary>Finds the player with the given recovery code lookup digest.</summary>
    /// <param name="recoveryCodeLookup">The 32-byte lookup digest.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The player, or <see langword="null"/> when no player matches.</returns>
    Task<Player?> FindByRecoveryCodeLookupAsync(byte[] recoveryCodeLookup, CancellationToken cancellationToken);

    /// <summary>Stages a new player for the next <see cref="Persistence.IUnitOfWork.SaveChangesAsync"/>.</summary>
    /// <param name="player">The new player; its id and name must not be stored yet.</param>
    void Add(Player player);

    /// <summary>Replaces the player's stored recovery code lookup, salted hash, and salt.</summary>
    /// <param name="playerId">The player's id.</param>
    /// <param name="lookup">The 32-byte lookup digest.</param>
    /// <param name="hash">The 32-byte salted SHA-256 hash.</param>
    /// <param name="salt">The 16-byte random salt.</param>
    /// <param name="cancellationToken">Cancels the update.</param>
    /// <returns>A task that completes when updated.</returns>
    Task SetRecoveryCodeAsync(Guid playerId, byte[] lookup, byte[] hash, byte[] salt, CancellationToken cancellationToken);

    /// <summary>Rebinds the player to <paramref name="newInstallSecretHash"/> and clears their single-use recovery code.</summary>
    /// <param name="playerId">The player's id.</param>
    /// <param name="newInstallSecretHash">The new install secret's 32-byte SHA-256 hash.</param>
    /// <param name="cancellationToken">Cancels the update.</param>
    /// <returns>A task that completes when updated.</returns>
    Task TransferInstallSecretAndClearRecoveryAsync(Guid playerId, byte[] newInstallSecretHash, CancellationToken cancellationToken);

    /// <summary>Stamps <c>deletion_requested_at</c> on the player and clears any active recovery code.</summary>
    /// <param name="playerId">The player's id.</param>
    /// <param name="requestedAt">The server time of the request (UTC).</param>
    /// <param name="cancellationToken">Cancels the update.</param>
    /// <returns>A task that completes when updated.</returns>
    Task RequestDeletionAsync(Guid playerId, DateTimeOffset requestedAt, CancellationToken cancellationToken);

    /// <summary>
    /// Permanently purges every account whose <c>deletion_requested_at</c> is at or before <paramref name="cutoff"/>: removes cities,
    /// receipts, events, and tokens and anonymizes the <c>players</c> row while keeping <c>ledger_entries</c> intact and auditable.
    /// </summary>
    /// <param name="cutoff">Requests at or before this UTC instant are purged.</param>
    /// <param name="purgedAt">The server time stamped into <c>deleted_at</c>.</param>
    /// <param name="cancellationToken">Cancels the purge.</param>
    /// <returns>The number of purged accounts.</returns>
    Task<int> PurgeExpiredDeletionsAsync(DateTimeOffset cutoff, DateTimeOffset purgedAt, CancellationToken cancellationToken);
}
