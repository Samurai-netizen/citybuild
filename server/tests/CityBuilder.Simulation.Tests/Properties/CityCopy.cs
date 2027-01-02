using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Tests.Properties;

/// <summary>
/// An independent copy of a city, made through the public restore constructors of <see cref="CityState"/> and <see cref="Building"/> (as
/// the server will restore a city from the database): every stored value, new building objects, nothing shared that the engine changes.
/// </summary>
internal static class CityCopy
{
    /// <summary>
    /// A copy of the city: every stored value (the purse, each building's store and needs, the research's needs, the trips and the next trip
    /// id, the couriers and routes, the delivery lines and the next line id, the Chronicle, the owned decorations), with new building, research, trip, courier and Chronicle objects. Roads,
    /// routes and lines never change, so the copy shares them.
    /// </summary>
    public static CityState Of(CityState city) => new(
        city.Clock,
        city.Era,
        city.NextBuildingId,
        city.Purse,
        city.Buildings.Select(Of),
        city.CompletedResearch,
        city.ActiveResearch is null
            ? null
            : new ActiveResearch(city.ActiveResearch.Id, city.ActiveResearch.StartedAt, city.ActiveResearch.EndsAt, city.ActiveResearch.Needs.ToArray()),
        city.Roads,
        city.Trips.Select(Of),
        city.NextTripId,
        city.Couriers.Select(Of),
        city.Routes,
        city.DeliveryLines,
        city.NextLineId,
        city.NextQueuedOrder,
        Of(city.Chronicle),
        city.OwnedDecorations.ToArray(),
        placedDecorations: city.PlacedDecorations,
        townName: city.TownName,
        charteredAt: city.CharteredAt,
        townHallTransformed: city.TownHallTransformed);

    /// <summary>A copy of the Chronicle (M1-04): every stored value, with new goal records (a claim changes one).</summary>
    public static ChronicleState Of(ChronicleState chronicle) => new(
        chronicle.OpenChapter,
        chronicle.Goals.Select(goal => new GoalRecord(goal.Id, goal.CompletedAt, goal.ClaimedAt)),
        chronicle.Produced.ToArray(),
        chronicle.Baseline.ToArray(),
        chronicle.OrdersFulfilled,
        chronicle.CaravansFulfilled,
        chronicle.TownNamed,
        chronicle.SuppliesDelivered,
        chronicle.UpkeepConsumed,
        chronicle.CharterBaseline);

    /// <summary>A copy of the trip: every stored value (a trip changes at the end of each leg).</summary>
    public static Trip Of(Trip trip) => new(
        trip.Id, trip.SourceId, trip.TargetId, trip.Item, trip.Quantity, trip.DepartedAt, trip.ArrivesAt, trip.Remaining, trip.Leg);

    /// <summary>A copy of the courier: every stored value (its load parts are values and are shared).</summary>
    public static Courier Of(Courier courier) => new(
        courier.StationId,
        courier.Slot,
        courier.State,
        courier.ToStop,
        courier.DepartedAt,
        courier.ArrivesAt,
        courier.Stamina,
        courier.Loads,
        courier.WaitsAt,
        courier.WalkFromId);

    /// <summary>A copy of the building: every stored value.</summary>
    public static Building Of(Building building) => new(
        building.Id,
        building.TypeId,
        building.X,
        building.Y,
        building.Level,
        building.AssignedWorkers,
        building.Phase,
        building.PhaseStartedAt,
        building.PhaseEndsAt,
        building.TargetLevel,
        building.CycleLabor,
        building.LaborRemaining,
        building.SegmentStartedAt,
        building.Store.ToArray(),
        building.Needs.ToArray(),
        building.Paused,
        building.QueuedOrder);
}
