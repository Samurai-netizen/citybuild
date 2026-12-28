#nullable enable
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Settlement
{
    /// <summary>Applies discovery at its exact settlement second and preserves fractional tile progress between advances.</summary>
    internal sealed class SurveyTimerSource : IEventSource
    {
        /// <summary>The building supplying the crew, or null if the city has no survey office.</summary>
        private readonly Building? _building;

        /// <summary>The content used to validate the active frontier.</summary>
        private readonly GameContent _content;

        /// <summary>The worker-seconds each tile needs.</summary>
        private readonly int _tileWork;

        /// <summary>Smallest active crew.</summary>
        private readonly int _minimumWorkers;

        /// <summary>The last time up to which work was accrued.</summary>
        private long _accountedAt;

        /// <summary>Captures the crew and settings for one advance.</summary>
        public SurveyTimerSource(CityState city, GameContent content, SurveyDefinition survey)
        {
            _content = content;
            _tileWork = survey.TileWork;
            _minimumWorkers = survey.MinimumWorkers;
            _accountedAt = city.Clock;
            foreach (Building building in city.Buildings)
            {
                if (CityQueries.DefinitionOf(content, building.TypeId).Kind == BuildingKind.SurveyStation)
                {
                    _building = building;
                    break;
                }
            }
        }

        /// <inheritdoc />
        public long? NextDueAt(CityState city)
        {
            int workers = Workers(city);
            return workers == 0 ? (long?)null : checked(_accountedAt + IntegerMath.CeilDiv(_tileWork - city.Survey.WorkDone, workers));
        }

        /// <inheritdoc />
        public void CompleteDue(CityState city, GameContent content, long time, SettlementReportBuilder report) => Accrue(city, time);

        /// <summary>Advances the active tile to the next event or the end of settlement.</summary>
        public void Accrue(CityState city, long time)
        {
            long elapsed = time - _accountedAt;
            if (elapsed > 0)
            {
                int workers = Workers(city);
                if (workers > 0)
                {
                    city.Survey.AddWork(elapsed * workers, _tileWork);
                }
            }

            _accountedAt = time;
        }

        /// <summary>Counts the crew only while the office and the active tile are ready.</summary>
        private int Workers(CityState city) => _building != null && _building.IsBuilt && !_building.Paused
            && _building.AssignedWorkers >= _minimumWorkers && city.Survey.Queue.Count > 0
            && SurveyRules.CanWorkTile(city, _content, city.Survey.Queue[0]) ? _building.AssignedWorkers : 0;
    }
}
