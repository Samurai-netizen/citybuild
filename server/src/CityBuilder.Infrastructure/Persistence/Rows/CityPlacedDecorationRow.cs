namespace CityBuilder.Infrastructure.Persistence.Rows;

/// <summary>
/// A row of <c>city_placed_decorations</c> (core-instructions/06-data-model.md, M1-06): one decoration standing on a tile of the city's map.
/// </summary>
public sealed class CityPlacedDecorationRow
{
    /// <summary><c>city_id</c>: the city (<see cref="CityRow"/>); with <see cref="X"/> and <see cref="Y"/> the primary key.</summary>
    public Guid CityId { get; set; }

    /// <summary><c>x</c>: the tile column, 0 or more.</summary>
    public short X { get; set; }

    /// <summary><c>y</c>: the tile row, 0 or more.</summary>
    public short Y { get; set; }

    /// <summary><c>decoration_id</c>: the decoration's content id.</summary>
    public string DecorationId { get; set; } = string.Empty;
}
