namespace CityBuilder.Infrastructure.Persistence.Rows;

/// <summary>
/// A row of <c>city_chronicle_counters</c> (core-instructions/06-data-model.md, M1-04): how much of one item the city has made since the
/// Chronicle began, and how much it had made when the open chapter opened (core-instructions/04-simulation-model.md, section 20).
/// </summary>
public sealed class CityChronicleCounterRow
{
    /// <summary><c>city_id</c>: the city (<see cref="CityRow"/>); with <see cref="ItemId"/> the primary key.</summary>
    public Guid CityId { get; set; }

    /// <summary><c>item_id</c>: the item's content id.</summary>
    public string ItemId { get; set; } = string.Empty;

    /// <summary><c>produced</c>: what the city's cycles have made of the item, above 0; it never goes down.</summary>
    public long Produced { get; set; }

    /// <summary><c>baseline</c>: <see cref="Produced"/> as it was when the open chapter opened, 0 to <see cref="Produced"/>.</summary>
    public long Baseline { get; set; }
}
