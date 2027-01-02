#nullable enable
using System;
using System.Numerics;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Settlement
{
    /// <summary>Accounts for founding grace and pantry consumption between settlement events.</summary>
    internal sealed class UpkeepSettlement
    {
        /// <summary>The settled city whose supplies and completed housing determine consumption.</summary>
        private readonly CityState _city;

        /// <summary>The catalog used for worker totals and current cottage levels.</summary>
        private readonly GameContent _content;

        /// <summary>The opt-in supply goods, coverage units and founding allowance.</summary>
        private readonly UpkeepDefinition _rules;

        /// <summary>The last accounted city-clock second.</summary>
        private long _accountedAt;

        /// <summary>Whether any eligible work runs over the next interval.</summary>
        private bool _working;

        /// <summary>Total residents counted once per active second for timber.</summary>
        private long _timberDemand;

        /// <summary>Residents of completed cottages above the self-fed allowance, counted once per active second for bread.</summary>
        private long _breadDemand;

        /// <summary>Captures the city clock and initial population before any completions in this advance.</summary>
        internal UpkeepSettlement(CityState city, GameContent content, UpkeepDefinition rules)
        {
            _city = city;
            _content = content;
            _rules = rules;
            _accountedAt = city.Clock;
            RefreshDemand();
        }

        /// <summary>Credits the interval up to this event with the work and population in effect before the event.</summary>
        internal void Accrue(long until, SettlementReportBuilder report)
        {
            long elapsed = until - _accountedAt;
            _accountedAt = until;
            if (!_working || elapsed == 0)
            {
                return;
            }

            long grace = Math.Min(elapsed, GraceRemaining);
            _city.Supplies.UseGrace(grace);
            long paidSeconds = elapsed - grace;
            if (paidSeconds > 0)
            {
                Consume(_rules.Timber, _timberDemand, _rules.TimberResidentSeconds, paidSeconds, report);
                Consume(_rules.Bread, _breadDemand, _rules.BreadResidentSeconds, paidSeconds, report);
            }
        }

        /// <summary>Whether any good with positive demand has neither paid coverage nor unopened stock after grace.</summary>
        internal bool HasShortage => GraceRemaining == 0
            && ((_timberDemand > 0 && _city.Supplies.TimberStock == 0 && _city.Supplies.TimberCoverage == 0)
                || (_breadDemand > 0 && _city.Supplies.BreadStock == 0 && _city.Supplies.BreadCoverage == 0));

        /// <summary>Records whether eligible work will run over the next interval.</summary>
        internal void StartInterval(bool working) => _working = working;

        /// <summary>The next second of grace expiry, supply depletion or an eligible consumption goal.</summary>
        internal long? NextDueAt()
        {
            if (!_working)
            {
                return null;
            }

            long grace = GraceRemaining;
            if (grace > 0)
            {
                return EventAt(grace);
            }

            long? timber = NextSupplyEventAt(_rules.Timber, _timberDemand, _rules.TimberResidentSeconds);
            long? bread = NextSupplyEventAt(_rules.Bread, _breadDemand, _rules.BreadResidentSeconds);
            return timber.HasValue && (!bread.HasValue || timber <= bread) ? timber : bread;
        }

        /// <summary>Active seconds still covered by the founding camp, floored at zero for a restored city.</summary>
        private long GraceRemaining => Math.Max(0, _rules.FoundingGraceSeconds - _city.Supplies.GraceSecondsUsed);

        /// <summary>Reads demand after a building completion. Idle or working changes alone do not change population.</summary>
        internal void RefreshDemand()
        {
            _timberDemand = CityQueries.WorkersProvided(_city, _content);
            _breadDemand = 0;
            BuildingTypeId? cottage = _content.Founding?.Cottage;
            foreach (Building building in _city.Buildings)
            {
                if (building.TypeId == cottage && building.IsBuilt)
                {
                    int residents = CityQueries.DefinitionOf(_content, building.TypeId).GetLevel(building.Level).WorkersProvided;
                    _breadDemand = checked(_breadDemand + Math.Max(0, residents - _rules.CottageSelfFedResidents));
                }
            }
        }

        /// <summary>Spends only the whole units needed by this interval, retaining any paid remainder and dropping uncovered demand.</summary>
        private void Consume(ItemId item, long demand, long coveragePerUnit, long elapsed, SettlementReportBuilder report)
        {
            if (demand == 0)
            {
                return;
            }

            SupplyState pantry = _city.Supplies;
            long stock = pantry.StockOf(_rules, item);
            long paid = pantry.CoverageOf(_rules, item);
            if (stock == 0 && paid == 0)
            {
                return;
            }

            // Products of valid clocks, stock and coverage units can exceed long even though every value stored in the city fits.
            BigInteger toCover = (BigInteger)elapsed * demand - paid;
            long units = toCover > 0 ? (long)BigInteger.Min(stock, IntegerMath.CeilDivWide(toCover, coveragePerUnit)) : 0;
            long left = (long)BigInteger.Max(0, (BigInteger)units * coveragePerUnit - toCover);
            pantry.Consume(_rules, item, units, left);
            if (units > 0)
            {
                report.AddUpkeepConsumed(item, units);
                if (_content.Chapters.Count > 0)
                {
                    _city.Chronicle.CountUpkeepConsumption(item, units);
                    report.NotePantryChange();
                }
            }
        }

        /// <summary>Finds the first threshold or depletion second for this good at its current demand.</summary>
        private long? NextSupplyEventAt(ItemId item, long demand, long coveragePerUnit)
        {
            if (demand == 0)
            {
                return null;
            }

            SupplyState pantry = _city.Supplies;
            long stock = pantry.StockOf(_rules, item);
            long paid = pantry.CoverageOf(_rules, item);
            BigInteger coverage = (BigInteger)stock * coveragePerUnit + paid;
            if (stock > 0 && ChronicleProgress.NextUpkeepThreshold(_city, _content, item) is long units && units <= stock)
            {
                // The goal is met on opening its last unit, at the first whole second beyond the previous coverage.
                coverage = (BigInteger)(units - 1) * coveragePerUnit + paid + 1;
            }

            return coverage > 0 ? EventAt(IntegerMath.CeilDivWide(coverage, demand)) : null;
        }

        /// <summary>Converts a duration to an event when it fits in the city clock.</summary>
        private long? EventAt(BigInteger seconds) =>
            seconds <= long.MaxValue - _accountedAt ? _accountedAt + (long)seconds : (long?)null;
    }
}
