#nullable enable
using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Rules
{
    /// <summary>Validates final staffing against the shared pool before changing jobs or returning courier loads.</summary>
    internal static class WorkforceRules
    {
        /// <summary>Prepares each building once, then applies the assignments only if the total and all load returns fit.</summary>
        internal static MutationResult Transfer(CityState city, GameContent content, IReadOnlyList<(int BuildingId, int Workers)> assignments,
            IReadOnlyList<(int BuildingId, int Workers)> crews)
        {
            var prepared = new (Building Building, BuildingKind Kind, BuildingLevelDefinition Level, int Workers)[assignments.Count];
            HashSet<int>? seen = prepared.Length > 1 ? new HashSet<int>() : null;
            long increase = 0;
            for (int index = 0; index < prepared.Length; index++)
            {
                (int buildingId, int workers) = assignments[index];
                if (seen?.Add(buildingId) == false)
                {
                    return MutationResult.Rejected(MutationErrorCode.InvalidArgument);
                }

                if (!city.TryGetBuilding(buildingId, out Building? building))
                {
                    return MutationResult.Rejected(MutationErrorCode.BuildingNotFound);
                }

                BuildingDefinition definition = CityQueries.DefinitionOf(content, building.TypeId);
                BuildingLevelDefinition level = definition.GetLevel(building.Level);
                MutationErrorCode? error = CheckTarget(content, building, definition.Kind, level, workers);
                if (error.HasValue)
                {
                    return MutationResult.Rejected(error.Value);
                }

                increase = checked(increase + ((long)workers - building.AssignedWorkers));
                prepared[index] = (building, definition.Kind, level, workers);
            }

            ConstructionCrewDefinition? crewRules = content.ConstructionCrews;
            if (crews.Count > 0 && crewRules is null)
            {
                return MutationResult.Rejected(MutationErrorCode.InvalidArgument);
            }

            var projects = crews.Count == 0 ? Array.Empty<Building>() : new Building[crews.Count];
            int limit = projects.Length == 0 ? 0 : CityQueries.ConstructionCrewLimit(city, content);
            seen = projects.Length > 1 ? new HashSet<int>() : null;
            for (int index = 0; index < projects.Length; index++)
            {
                (int buildingId, int workers) = crews[index];
                if (seen?.Add(buildingId) == false)
                {
                    return MutationResult.Rejected(MutationErrorCode.InvalidArgument);
                }

                if (!city.TryGetBuilding(buildingId, out Building? project))
                {
                    return MutationResult.Rejected(MutationErrorCode.BuildingNotFound);
                }

                if (project.ConstructionWorkRemaining == 0)
                {
                    return MutationResult.Rejected(MutationErrorCode.BuildingBusy);
                }

                if (workers < 0 || workers > limit)
                {
                    return MutationResult.Rejected(MutationErrorCode.WorkerLimit);
                }

                increase = checked(increase + ((long)workers - project.ConstructionWorkers));
                projects[index] = project;
            }

            if (increase > CityQueries.FreeWorkers(city, content))
            {
                return MutationResult.Rejected(MutationErrorCode.InsufficientWorkers);
            }

            Dictionary<(int FromId, ItemId Item), long>? roomLeft = null;
            foreach (var (building, kind, _, workers) in prepared)
            {
                if (kind == BuildingKind.CourierStation && !CourierRules.RemovedLoadsFitBack(city, content, building, workers, ref roomLeft))
                {
                    return MutationResult.Rejected(MutationErrorCode.CourierBusy);
                }
            }

            foreach (var (building, kind, level, workers) in prepared)
            {
                Apply(city, content, building, kind, level, workers);
            }

            ItemTotals? refunded = null;
            for (int index = 0; index < projects.Length; index++)
            {
                Building project = projects[index];
                // A prepared project requires crew rules, as checked before validating its headcount.
                project.AssignConstructionWorkers(crewRules!, crews[index].Workers, city.Clock);
                if (project.HasUpgradeWaiting && ProjectRules.TryStartUpgrade(city, content, project, city.Clock) is { } inputs)
                {
                    refunded ??= new ItemTotals();
                    foreach (ItemQuantity input in inputs)
                    {
                        refunded.Set(input.Item, checked(refunded.Get(input.Item) + input.Quantity));
                    }
                }
            }

            return refunded is null ? MutationResult.Ok : MutationResult.Applied(Array.Empty<ItemQuantity>(), refunded.ToQuantities());
        }

        /// <summary>Checks whether the building's current level and phase admit the requested headcount.</summary>
        private static MutationErrorCode? CheckTarget(GameContent content, Building building, BuildingKind kind,
            BuildingLevelDefinition level, int workers)
        {
            if (level.MaxWorkers == 0)
            {
                return MutationErrorCode.InvalidArgument;
            }

            if (!building.IsBuilt)
            {
                return MutationErrorCode.BuildingBusy;
            }

            int minimum = content.Founding != null && kind == BuildingKind.SurveyStation
                ? content.Map?.Survey?.MinimumWorkers ?? 0 : 0;
            return workers < 0 || workers > level.MaxWorkers || (workers > 0 && workers < minimum)
                ? MutationErrorCode.WorkerLimit : (MutationErrorCode?)null;
        }

        /// <summary>Changes one validated headcount and updates its labor segment or courier slots at the city clock.</summary>
        private static void Apply(CityState city, GameContent content, Building building, BuildingKind kind,
            BuildingLevelDefinition level, int workers)
        {
            int before = building.AssignedWorkers;
            building.AssignWorkers(workers, city.Clock);
            if (kind == BuildingKind.CourierStation)
            {
                CourierRules.StaffStation(city, content, level, building, before);
            }
            else if (kind == BuildingKind.Science && content.Rules.ResearchBaselineWorkers > 0)
            {
                city.ActiveResearch?.AssignWorkers(city.Clock, workers);
            }
        }
    }
}
