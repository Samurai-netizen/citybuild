#nullable enable
using System;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Settlement
{
    /// <summary>
    /// The research slot's timer (<c>core-instructions/04-simulation-model.md</c>, section 5). On completion the node joins the completed list;
    /// its effects are derived from that list, so they apply from this moment, to cycles that start afterwards.
    /// </summary>
    internal sealed class ResearchTimerSource : IEventSource
    {
        /// <inheritdoc/>
        public long? NextDueAt(CityState city)
        {
            ActiveResearch? research = city.ActiveResearch;
            if (research?.LegacyUntil is long cutoff)
            {
                return Math.Min(cutoff, research.EndsAt ?? cutoff);
            }

            return research?.EndsAt;
        }

        /// <inheritdoc/>
        public void CompleteDue(CityState city, GameContent content, long time, SettlementReportBuilder report)
        {
            if (city.ActiveResearch is not { } research)
            {
                return;
            }

            if (research.EndsAt == time)
            {
                report.AddCompletedResearch(city.CompleteResearch());
            }
            else if (research.LegacyUntil == time)
            {
                Building? science = CityQueries.ScienceBuilding(city, content);
                int baseline = science is null ? 0 : CityQueries.DefinitionOf(content, science.TypeId).GetLevel(1).MaxWorkers;
                research.EndLegacyTimer(time, baseline, science?.AssignedWorkers ?? 0);
            }
        }
    }
}
