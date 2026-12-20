namespace CityBuilder.Application.Players;

/// <summary>
/// Read-only export of one player's stored data for owner-handled privacy requests (M1-12 Part B, 152-FZ). Contains no secret hashes,
/// refresh token hashes, or recovery code hashes.
/// </summary>
/// <param name="PlayerId">The player's id.</param>
/// <param name="CreatedAtUtc">When the player account was created (UTC).</param>
/// <param name="DeletionRequestedAtUtc">When deletion was requested, if pending (UTC).</param>
/// <param name="DeletedAtUtc">When the account was purged, if already purged (UTC).</param>
/// <param name="CityId">The player's city id, or <see langword="null"/> if purged.</param>
/// <param name="TownName">The town's name, or <see langword="null"/>.</param>
/// <param name="Era">The city's current era, or 0 if purged.</param>
/// <param name="Purse">The city's coin balance, or 0 if purged.</param>
/// <param name="CommandReceiptCount">Number of stored command receipts for the player.</param>
/// <param name="LedgerEntries">All auditable ledger rows for the player's city.</param>
public sealed record PlayerDataExport(
    Guid PlayerId,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? DeletionRequestedAtUtc,
    DateTimeOffset? DeletedAtUtc,
    Guid? CityId,
    string? TownName,
    int Era,
    long Purse,
    int CommandReceiptCount,
    IReadOnlyList<ExportedLedgerEntry> LedgerEntries);

/// <summary>One ledger entry in a <see cref="PlayerDataExport"/>.</summary>
/// <param name="Id">The ledger entry id.</param>
/// <param name="ItemId">The resource/item id.</param>
/// <param name="Delta">The signed change.</param>
/// <param name="BalanceAfter">The balance after the entry.</param>
/// <param name="Reason">The ledger reason code.</param>
/// <param name="CreatedAtUtc">When the entry was recorded (UTC).</param>
public sealed record ExportedLedgerEntry(
    long Id,
    string ItemId,
    long Delta,
    long BalanceAfter,
    string Reason,
    DateTimeOffset CreatedAtUtc);

/// <summary>Read-only port for exporting one player's stored data (M1-12 Part B).</summary>
public interface IPlayerDataExportRepository
{
    /// <summary>Loads the exportable data for <paramref name="playerId"/> in a read-only query, or <see langword="null"/> if no such player exists.</summary>
    /// <param name="playerId">The player's id.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The player's data export, or <see langword="null"/>.</returns>
    Task<PlayerDataExport?> ExportAsync(Guid playerId, CancellationToken cancellationToken);
}
