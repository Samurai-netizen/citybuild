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
                ResearchId completed = city.CompleteResearch();
                report.AddCompletedResearch(completed, time);
                if (content.Founding is not null && !city.CharteredAt.HasValue && CityQueries.GrantsCharter(content, completed))
                {
                    city.RecordCharter(time);
                    if (content.CharterChapter is not null)
                    {
                        city.Chronicle.RecordCharter(city.Survey, content.Map);
                    }
                }

                city.PromotePreparedResearch(content, time);
            }
            else if (research.LegacyUntil == time)
            {
                Building? science = CityQueries.ScienceBuilding(city, content);
                research.EndLegacyTimer(time, content.Rules.ResearchBaselineWorkers, science?.AssignedWorkers ?? 0);
            }
        }
    }
}
