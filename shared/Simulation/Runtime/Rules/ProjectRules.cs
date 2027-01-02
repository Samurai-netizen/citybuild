#nullable enable
using System.Collections.Generic;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Rules
{
    /// <summary>
    /// How an upgrade starts once its goods and any required crew are ready (<c>core-instructions/04-simulation-model.md</c>, sections 8 and 16): an upgrade at once or when
    /// its last good arrives, used by <see cref="CityRules.UpgradeBuilding"/> and by deliveries.
    /// </summary>
    internal static class ProjectRules
    {
        /// <summary>
        /// Starts a ready upgrade at <paramref name="time"/> (<c>04</c> section 8). Refunds the interrupted cycle's inputs into the store
        /// where they were reserved and stops the building's couriers. Returns the refunded inputs, or null when no cycle was interrupted.
        /// </summary>
        public static IReadOnlyList<ItemQuantity>? TryStartUpgrade(CityState city, GameContent content, Building building, long time)
        {
            bool usesCrew = building.ConstructionWorkRemaining > 0;
            if (building.Needs.Count > 0 || (usesCrew && building.ConstructionWorkers == 0))
            {
                return null;
            }

            IReadOnlyList<ItemQuantity>? refunded = null;
            if (building.Phase == BuildingPhase.Producing)
            {
                // Leaving the Producing phase releases the reservation, which is derived from the phase and never stored.
                refunded = CityQueries.RecipeOf(content, building.TypeId, building.Level).Inputs;
                building.AddToStore(refunded);
            }

            BuildingDefinition definition = CityQueries.DefinitionOf(content, building.TypeId);
            long? endsAt = usesCrew ? (long?)null : checked(time + definition.GetLevel(building.Level + 1).UpgradeSeconds);
            building.StartUpgrade(time, endsAt);
            if (usesCrew)
            {
                // Only catalogs with crew rules create a project with an exact work budget.
                building.ScheduleConstruction(content.ConstructionCrews!, time);
            }

            if (definition.Kind == BuildingKind.CourierStation)
            {
                CourierRules.StopCouriersOf(city, content, building.Id);
            }

            return refunded;
        }
    }
}
