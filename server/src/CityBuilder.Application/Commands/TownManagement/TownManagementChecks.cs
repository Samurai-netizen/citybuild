using CityBuilder.Simulation.Content;

namespace CityBuilder.Application.Commands.TownManagement;

/// <summary>The content check the tile-naming town-management commands share (M1-06, OD-13): a tile past the map no city has.</summary>
internal static class TownManagementChecks
{
    /// <summary>What is wrong with a tile past the content's map, or <see langword="null"/> for a tile on it.</summary>
    /// <param name="content">The content the server runs.</param>
    /// <param name="x">The tile's column, 0 or more.</param>
    /// <param name="y">The tile's row, 0 or more.</param>
    /// <returns><see langword="null"/>, or the message.</returns>
    public static string? OffMap(GameContent content, int x, int y)
    {
        ArgumentNullException.ThrowIfNull(content);
        return x < content.Rules.GridWidth && y < content.Rules.GridHeight
            ? null
            : $"x and y must be on the map: it is {content.Rules.GridWidth} × {content.Rules.GridHeight} tiles.";
    }
}
