namespace CityBuilder.Application.Content;

/// <summary>Finds the catalog version of an active player's city without settling or locking it.</summary>
public interface ICityContentVersionReader
{
    /// <summary>Reads the version of the authenticated player's stored city.</summary>
    /// <param name="playerId">The acting player, derived from the access token.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The stored version.</returns>
    /// <exception cref="Persistence.CityNotFoundException">The player has no accessible city.</exception>
    Task<string> ReadAsync(Guid playerId, CancellationToken cancellationToken);
}
