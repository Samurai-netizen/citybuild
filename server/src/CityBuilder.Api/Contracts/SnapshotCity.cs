using System.Text.Json.Serialization;
namespace CityBuilder.Api.Contracts;

/// <summary>The <c>city</c> object of a <see cref="CitySnapshot"/>: the settled state of a player's city (<c>core-instructions/04-simulation-model.md</c>).</summary>
/// <param name="Clock">The city clock in seconds, JSON <c>clock</c>; the client's display clock is this plus the seconds since it received the snapshot,
/// times <c>rules.timeScale</c>.</param>
/// <param name="Era">The city's era number, JSON <c>era</c>.</param>
/// <param name="Purse">The coins, JSON <c>purse</c>: the currency, in no building (CR-0008).</param>
/// <param name="Chartered">Whether the town charter is granted, JSON <c>chartered</c>: a completed <c>grantCharter</c> node, the end of Era I (M1-02).</param>
/// <param name="OpenAreas">The map's areas the city may use, JSON <c>openAreas</c>: one capital letter each, by letter; the start area and every
/// area an <c>openLand</c> research opened. Empty for content without a map, where every tile is open (M1-03).</param>
/// <param name="Totals">Every item's city total, JSON <c>totals</c>: item id to quantity, by item id, 0 included; a good's total adds every store
/// and every load on the way, the currency's is the purse (CR-0008).</param>
/// <param name="Workers">The workers, JSON <c>workers</c>.</param>
/// <param name="Builders">The builder slots, JSON <c>builders</c>.</param>
/// <param name="Research">The research slot and the completed research, JSON <c>research</c>.</param>
/// <param name="Buildings">The placed buildings, JSON <c>buildings</c>, by ascending id.</param>
/// <param name="Roads">The road tiles, JSON <c>roads</c>, by column, then row (CR-0008).</param>
/// <param name="Trips">The manual trips under way, JSON <c>trips</c>, by id (CR-0008).</param>
/// <param name="Couriers">The couriers, JSON <c>couriers</c>, by station id, then slot (CR-0008).</param>
/// <param name="Routes">The courier stations' routes, JSON <c>routes</c>, by station id, then slot (CR-0008).</param>
/// <param name="DeliveryLines">The couriers' delivery queues, JSON <c>deliveryLines</c>, by station id, slot, then line id: each courier's
/// first line is the one it runs now (CR-0008 amendment 1).</param>
/// <param name="Chronicle">The Chronicle's open chapter and goal progress, JSON <c>chronicle</c> (M1-04).</param>
/// <param name="Decorations">The decorations the city owns and has not placed, JSON <c>decorations</c>: decoration id to count, by id (M1-04;
/// M1-06 places them).</param>
/// <param name="Orders">The order board and the caravan, JSON <c>orders</c> (M1-05).</param>
/// <param name="TownName">The town's name, JSON <c>townName</c> (M1-06): the player's, else the content's <c>townName.defaultName</c>;
/// <c>null</c> for content where no town can be named.</param>
/// <param name="PlacedDecorations">The decorations standing on the map, JSON <c>placedDecorations</c>, by column, then row (M1-06).</param>
/// <param name="Survey">Discovered tiles and pending survey work on discovery maps.</param>
/// <param name="Founding">Additional workforce, supply and Hall data for a founding catalog.</param>
public sealed record SnapshotCity(
    long Clock,
    int Era,
    long Purse,
    bool Chartered,
    IReadOnlyList<string> OpenAreas,
    IReadOnlyDictionary<string, long> Totals,
    SnapshotWorkers Workers,
    SnapshotBuilders Builders,
    SnapshotResearch Research,
    IReadOnlyList<SnapshotBuilding> Buildings,
    IReadOnlyList<SnapshotRoad> Roads,
    IReadOnlyList<SnapshotTrip> Trips,
    IReadOnlyList<SnapshotCourier> Couriers,
    IReadOnlyList<SnapshotRoute> Routes,
    IReadOnlyList<SnapshotDeliveryLine> DeliveryLines,
    SnapshotChronicle Chronicle,
    IReadOnlyDictionary<string, long> Decorations,
    SnapshotOrders Orders,
    string? TownName,
    IReadOnlyList<SnapshotPlacedDecoration> PlacedDecorations,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SnapshotSurvey? Survey = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SnapshotFounding? Founding = null);
