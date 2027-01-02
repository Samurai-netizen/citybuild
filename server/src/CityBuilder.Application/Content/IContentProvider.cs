using CityBuilder.Simulation.Content;

namespace CityBuilder.Application.Content;

/// <summary>
/// The game catalogs, loaded and validated once before the server accepts any request.
/// </summary>
public interface IContentProvider
{
    /// <summary>The validated content selected for new cities.</summary>
    GameContent Content { get; }

    /// <summary>All configured catalogs that could validate a proposed command.</summary>
    IReadOnlyList<GameContent> Catalogs => [Content];

    /// <summary>Resolves the catalog for a saved city, using the default for a single-catalog provider.</summary>
    /// <param name="version">The content version stored in the city.</param>
    /// <returns>The catalog to use for settlement and projections.</returns>
    GameContent ForCity(string version) => Content;
}
