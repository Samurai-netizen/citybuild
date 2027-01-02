using System.Text.Json;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;

namespace CityBuilder.Infrastructure.Persistence.Mapping;

/// <summary>Maps the founding state that belongs to a city as a whole.</summary>
internal static class FoundingStateMapping
{
    /// <summary>The persisted object uses camel-case field names.</summary>
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    /// <summary>The optional founding data stored inside the city row.</summary>
    /// <param name="Supplies">Pantry stock and coverage, if changed from the initial state.</param>
    /// <param name="Prepared">The paid research waiting for the active slot.</param>
    /// <param name="CharteredAt">The Charter completion second.</param>
    /// <param name="TownHallTransformed">Whether the player chose to transform the Hall.</param>
    /// <param name="SuppliesDelivered">Cumulative deliveries to the city pantry, by item.</param>
    /// <param name="UpkeepConsumed">Cumulative city upkeep, by item.</param>
    /// <param name="CharterBaseline">The counters when the epilogue opened.</param>
    internal sealed record Data(
        Pantry? Supplies,
        Project? Prepared,
        long? CharteredAt,
        bool TownHallTransformed,
        Dictionary<string, long>? SuppliesDelivered,
        Dictionary<string, long>? UpkeepConsumed,
        Baseline? CharterBaseline);

    /// <summary>The pantry's stored quantities and their remaining coverage.</summary>
    /// <param name="TimberStock">Available timber units.</param>
    /// <param name="BreadStock">Available bread units.</param>
    /// <param name="TimberCoverage">Remaining coverage paid with a timber unit.</param>
    /// <param name="BreadCoverage">Remaining coverage paid with a bread unit.</param>
    /// <param name="GraceSecondsUsed">Time already spent using the founding grace period.</param>
    internal sealed record Pantry(long TimberStock, long BreadStock, long TimberCoverage, long BreadCoverage, long GraceSecondsUsed)
    {
        /// <summary>Restores the pantry, validating all quantities.</summary>
        public SupplyState ToSupplyState() => new(TimberStock, BreadStock, TimberCoverage, BreadCoverage, GraceSecondsUsed);
    }

    /// <summary>The financed project distinct from active research.</summary>
    /// <param name="Id">The identifier of the paid node.</param>
    /// <param name="Needs">Undelivered items and quantities.</param>
    internal sealed record Project(string Id, Dictionary<string, long>? Needs)
    {
        /// <summary>Restores the prepared slot with its remaining goods.</summary>
        public PreparedResearch ToPreparedResearch() => new(new ResearchId(Id), Amounts(Needs));
    }

    /// <summary>The epilogue's counting baseline.</summary>
    /// <param name="OrdersFulfilled">Total orders already fulfilled when the epilogue opened.</param>
    /// <param name="UpkeepConsumed">Upkeep units already consumed, by item.</param>
    /// <param name="TilesDiscovered">Tiles already discovered, by area.</param>
    internal sealed record Baseline(long OrdersFulfilled, Dictionary<string, long>? UpkeepConsumed, Dictionary<char, int> TilesDiscovered)
    {
        /// <summary>Restores the Charter baseline with validated counts.</summary>
        public CharterGoalBaseline ToCharterBaseline() => new(OrdersFulfilled, Amounts(UpkeepConsumed), TilesDiscovered);
    }

    /// <summary>Writes only cities with founding state, preserving SQL null for legacy cities.</summary>
    public static string? Write(CityState city)
    {
        SupplyState supplies = city.Supplies;
        Pantry? pantry = supplies is { TimberStock: 0, BreadStock: 0, TimberCoverage: 0, BreadCoverage: 0, GraceSecondsUsed: 0 }
            ? null
            : new Pantry(supplies.TimberStock, supplies.BreadStock, supplies.TimberCoverage, supplies.BreadCoverage, supplies.GraceSecondsUsed);
        Project? prepared = city.PreparedResearch is { } project ? new Project(project.Id.Value, Keys(project.Needs)) : null;
        ChronicleState chronicle = city.Chronicle;
        Baseline? baseline = chronicle.CharterBaseline is { } charter
            ? new Baseline(charter.OrdersFulfilled, Keys(charter.UpkeepConsumed), charter.TilesDiscovered.ToDictionary())
            : null;
        if (pantry is null && prepared is null && city.CharteredAt is null && !city.TownHallTransformed
            && chronicle.SuppliesDelivered.Count == 0 && chronicle.UpkeepConsumed.Count == 0 && baseline is null)
        {
            return null;
        }

        return JsonSerializer.Serialize(new Data(pantry, prepared, city.CharteredAt, city.TownHallTransformed,
            Keys(chronicle.SuppliesDelivered), Keys(chronicle.UpkeepConsumed), baseline), _json);
    }

    /// <summary>Reads the optional founding data from the city row.</summary>
    public static Data? Read(string? value) => value is null
        ? null
        : JsonSerializer.Deserialize<Data>(value, _json) ?? throw new ArgumentException("Expected a founding state object.", nameof(value));

    /// <summary>Restores item identifiers from the stored keys.</summary>
    public static IEnumerable<KeyValuePair<ItemId, long>> Amounts(Dictionary<string, long>? amounts) =>
        amounts?.Select(amount => new KeyValuePair<ItemId, long>(new ItemId(amount.Key), amount.Value)) ?? [];

    /// <summary>Writes item identifiers as string keys, omitting empty dictionaries.</summary>
    private static Dictionary<string, long>? Keys(IReadOnlyDictionary<ItemId, long> amounts) =>
        amounts.Count == 0 ? null : amounts.ToDictionary(amount => amount.Key.Value, amount => amount.Value, StringComparer.Ordinal);
}
