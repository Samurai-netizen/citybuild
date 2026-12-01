namespace CityBuilder.Infrastructure.Persistence.Rows;

/// <summary>
/// A row of <c>city_decorations</c> (core-instructions/06-data-model.md, M1-04): how many of one decoration the city owns and has not placed
/// (a Chronicle reward; M1-06 places them).
/// </summary>
public sealed class CityDecorationRow
{
    /// <summary><c>city_id</c>: the city (<see cref="CityRow"/>); with <see cref="DecorationId"/> the primary key.</summary>
    public Guid CityId { get; set; }

    /// <summary><c>decoration_id</c>: the decoration's content id.</summary>
    public string DecorationId { get; set; } = string.Empty;

    /// <summary><c>count</c>: how many, 1 or more.</summary>
    public long Count { get; set; }
}
