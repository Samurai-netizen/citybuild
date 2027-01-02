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

        /// <summary>The office's speed in a shortage, in permille.</summary>
        private readonly int _shortageSpeedPermille = IntegerMath.PermilleScale;

        /// <summary>The office's speed over the active interval, in permille.</summary>
        private int _speedPermille = IntegerMath.PermilleScale;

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
                BuildingDefinition definition = CityQueries.DefinitionOf(content, building.TypeId);
                if (definition.Kind == BuildingKind.SurveyStation)
                {
                    _building = building;
                    _shortageSpeedPermille = definition.ShortageSpeedPermille;
                    break;
                }
            }
        }

        /// <inheritdoc />
        public long? NextDueAt(CityState city)
        {
            long rate = WorkRate(city);
            return rate == 0 ? (long?)null : checked(_accountedAt + IntegerMath.CeilDiv(city.Survey.RemainingMilli(_tileWork), rate));
        }

        /// <inheritdoc />
        public void CompleteDue(CityState city, GameContent content, long time, SettlementReportBuilder report) => Accrue(city, time);

        /// <summary>Advances the active tile to the next event or the end of settlement.</summary>
        public void Accrue(CityState city, long time)
        {
            long elapsed = time - _accountedAt;
            if (elapsed > 0)
            {
                long rate = WorkRate(city);
                if (rate > 0)
                {
                    city.Survey.AddWork(checked(elapsed * rate), _tileWork);
                }
            }

            _accountedAt = time;
        }

        /// <summary>Sets the next interval's speed after crediting the previous interval and applying deliveries.</summary>
        public void SetShortage(bool underShortage) =>
            _speedPermille = underShortage ? _shortageSpeedPermille : IntegerMath.PermilleScale;

        /// <summary>Thousandths of a worker-second earned per second while the office and the active tile are ready.</summary>
        private long WorkRate(CityState city) => _speedPermille > 0 && _building != null && _building.IsBuilt && !_building.Paused
            && _building.AssignedWorkers >= _minimumWorkers && city.Survey.Queue.Count > 0
            && SurveyRules.CanWorkTile(city, _content, city.Survey.Queue[0]) ? (long)_building.AssignedWorkers * _speedPermille : 0;
    }
}
