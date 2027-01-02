#nullable enable
using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Settlement
{
    /// <summary>
    /// The delivery rule (<c>core-instructions/04-simulation-model.md</c>, sections 6 and 16): what a walker that arrives with goods hands to a
    /// building. Used by trip arrivals and (part F) couriers' puts, inside an advance.
    /// </summary>
    internal static class Deliveries
    {
        /// <summary>
        /// Delivers up to <paramref name="quantity"/> of a good to the building at <paramref name="buildingIndex"/> at <paramref name="time"/>:
        /// first to the building's own waiting project (a construction site, an upgrade waiting for goods), then to active and prepared research waiting there
        /// when it is the science building, each at most what it still needs and used up at once (<c>delivered</c>); the rest moves into
        /// the hall pantry for upkeep goods or the ordinary store for other goods, up to its room (<c>moved</c>). A project whose needs become empty starts at <paramref name="time"/>: the construction timer runs for the
        /// build seconds, the upgrade starts (a running cycle ends and its inputs are refunded into the store), an active research timer runs. Returns
        /// what is left, which the walker keeps or brings back. Crew projects also need assigned residents to start.
        /// </summary>
        public static long Deliver(
            CityState city, GameContent content, int buildingIndex, ItemId item, long quantity, long time, SettlementReportBuilder report, BuildingTimerQueue timers)
        {
            Building building = city.Buildings[buildingIndex];
            long left = quantity;

            // The building's own project first (BL-20261102-07 decision 37), then the research waiting at the science building.
            long taken = building.FillNeed(item, left);
            if (taken > 0)
            {
                report.AddDelivered(item, taken);
                left = checked(left - taken);
                if (building.Needs.Count == 0)
                {
                    StartBuildingProject(city, content, building, buildingIndex, time, report, timers);
                }
            }

            if (left > 0 && CityQueries.ResearchNeedAt(city, content, building, item) > 0)
            {
                taken = DeliverResearch(city, content, building, item, left, time);
                report.AddDelivered(item, taken);
                left = checked(left - taken);
            }

            long moved;
            if (left > 0 && content.Upkeep is UpkeepDefinition upkeep && CityQueries.TryGetSupplyLimit(content, building, item, out long capacity))
            {
                moved = city.Supplies.Receive(upkeep, item, capacity, left);
                if (moved > 0 && content.Chapters.Count > 0)
                {
                    city.Chronicle.CountSupplyDelivery(item, moved);
                    report.NotePantryChange();
                }
            }
            else
            {
                moved = Math.Min(left, CityQueries.Room(city, content, building, item));
                if (moved > 0)
                {
                    building.AddToStore(item, moved);
                }
            }

            if (moved > 0)
            {
                report.AddMoved(item, moved);
                left = checked(left - moved);
            }

            return left;
        }

        /// <summary>Fills active research first, then prepared research. Only the active one can begin work.</summary>
        private static long DeliverResearch(CityState city, GameContent content, Building building, ItemId item, long quantity, long time)
        {
            long activeTaken = 0;
            if (city.ActiveResearch is { IsWaiting: true } research)
            {
                activeTaken = research.FillNeed(item, quantity);
                if (!research.IsWaiting)
                {
                    if (!content.TryGetResearch(research.Id, out ResearchDefinition? node))
                    {
                        throw new InvalidOperationException("The city names an unknown active research.");
                    }

                    research.Begin(time, node.DurationSeconds, content.Rules.ResearchBaselineWorkers, building.AssignedWorkers);
                }
            }

            long preparedTaken = city.PreparedResearch?.FillNeed(item, checked(quantity - activeTaken)) ?? 0;
            return checked(activeTaken + preparedTaken);
        }

        /// <summary>
        /// Starts the project whose last good just arrived (<c>04</c> section 16): a construction site's build timer, or the waiting upgrade
        /// (<c>04</c> section 8, starting an upgrade), and puts its timer into the advance's queue in place of a running cycle's.
        /// </summary>
        private static void StartBuildingProject(
            CityState city, GameContent content, Building building, int buildingIndex, long time, SettlementReportBuilder report, BuildingTimerQueue timers)
        {
            if (building.Phase == BuildingPhase.Constructing)
            {
                if (building.ConstructionWorkRemaining > 0)
                {
                    // The project's work budget is set only when the catalog defines crew rules.
                    building.ScheduleConstruction(content.ConstructionCrews!, time);
                }
                else
                {
                    building.StartConstructionTimer(time, checked(time + CityQueries.DefinitionOf(content, building.TypeId).BuildSeconds));
                }
            }
            else
            {
                IReadOnlyList<ItemQuantity>? refunded = ProjectRules.TryStartUpgrade(city, content, building, time);
                if (refunded is not null)
                {
                    report.AddRefunded(refunded);
                }
            }

            if (building.PhaseEndsAt.HasValue)
            {
                timers.Set(buildingIndex, building.PhaseEndsAt.Value);
            }
        }
    }
}
