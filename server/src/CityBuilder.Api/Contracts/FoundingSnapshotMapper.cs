using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Api.Contracts;

/// <summary>Projects the founding-specific snapshot from the same settled city and rules as the legacy fields.</summary>
public static partial class CitySnapshotMapper
{
    /// <summary>Builds the optional founding section for the city's saved catalog.</summary>
    private static SnapshotFounding? ToFounding(CityState state, GameContent content)
    {
        if (content.Founding is not { } founding)
        {
            return null;
        }

        Building? hall = state.Buildings.SingleOrDefault(building => building.TypeId == founding.Hall);
        int hallLevel = hall is { IsBuilt: true } ? hall.Level : 0;
        long grace = content.Upkeep is { } upkeep ? Math.Max(0, upkeep.FoundingGraceSeconds - state.Supplies.GraceSecondsUsed) : 0;
        var labor = new long[Enum.GetValues<BuildingKind>().Length];
        var work = new List<SnapshotFoundingWork>(state.Buildings.Count);
        long crews = 0;
        foreach (Building building in state.Buildings.OrderBy(building => building.Id))
        {
            if (!content.TryGetBuilding(building.TypeId, out BuildingDefinition? definition))
            {
                throw new InvalidOperationException($"Building {building.Id} has type {building.TypeId}, which the content does not know.");
            }

            labor[(int)definition.Kind] += building.AssignedWorkers;
            crews += building.ConstructionWorkers;
            work.Add(ToFoundingWork(building, definition, content.ConstructionCrews));
        }

        long research = labor[(int)BuildingKind.Science];
        long couriers = labor[(int)BuildingKind.CourierStation];
        long survey = labor[(int)BuildingKind.SurveyStation];
        return new SnapshotFounding(
            hall is null ? null : new SnapshotFoundingHall(hall.Id, state.TownHallTransformed ? "Permanent" : "Camp",
                CityQueries.TownHallTransformationError(state, content) is null),
            CityQueries.CountOfType(state, founding.Cottage),
            hallLevel == 0 ? 0 : founding.CottageLimits[hallLevel - 1],
            CityQueries.ConstructionCrewLimit(state, content),
            content.ConstructionCrews?.WorkUnitsPerWorkerSecond ?? 0,
            new SnapshotFoundingLabor(labor.Sum() - research - couriers - survey, research, survey, couriers, crews,
                state.Trips.Count, CityQueries.FreeWorkers(state, content)),
            work, grace, ToPantry(state, content, hallLevel, grace));
    }

    /// <summary>Projects exact project speed and waiting reasons without advancing the current segment.</summary>
    private static SnapshotFoundingWork ToFoundingWork(Building building, BuildingDefinition definition, ConstructionCrewDefinition? crews) =>
        new(building.Id, building.ConstructionWorkers, building.ConstructionWorkRemaining, building.ConstructionSegmentStartedAt,
            building.PhaseEndsAt.HasValue && building.ConstructionWorkRemaining > 0 && !building.HasUpgradeWaiting
                ? crews?.WorkUnitsPerSecond(building.ConstructionWorkers, building.ConstructionUnderShortage) ?? 0 : 0,
            building.CycleSpeedPermille, building.LaborRemainingFraction, definition.ShortageSpeedPermille,
            building.ConstructionWorkRemaining == 0 ? null
                : building.Needs.Count > 0 ? "MissingGoods" : building.ConstructionWorkers == 0 ? "NoCrew" : null);

    /// <summary>Projects the pantry with the same demand and shortage calculations used at settlement.</summary>
    private static SortedDictionary<string, SnapshotPantryGood> ToPantry(CityState state, GameContent content, int hallLevel, long grace)
    {
        var pantry = new SortedDictionary<string, SnapshotPantryGood>(StringComparer.Ordinal);
        if (content.Upkeep is { } upkeep)
        {
            long capacity = hallLevel == 0 ? 0 : upkeep.HallCapacities[hallLevel - 1];
            pantry.Add(upkeep.Timber.Value, ToPantryGood(state, upkeep.Timber, state.Supplies.TimberStock,
                state.Supplies.TimberCoverage, CityQueries.WorkersProvided(state, content), capacity, grace));
            pantry.Add(upkeep.Bread.Value, ToPantryGood(state, upkeep.Bread, state.Supplies.BreadStock,
                state.Supplies.BreadCoverage, CityQueries.BreadDemand(state, content, upkeep), capacity, grace));
        }

        return pantry;
    }

    /// <summary>Maps one supply role's stock and cumulative movements.</summary>
    private static SnapshotPantryGood ToPantryGood(CityState state, ItemId item, long stock, long coverage, long residents, long capacity, long grace) =>
        new(stock, capacity, coverage, residents, CityQueries.IsSupplyShortage(grace, residents, stock, coverage),
            state.Chronicle.SuppliesDelivered.GetValueOrDefault(item), state.Chronicle.UpkeepConsumed.GetValueOrDefault(item));
}
