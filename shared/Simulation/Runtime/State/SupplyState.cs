#nullable enable
using System;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Simulation.State
{
    /// <summary>The founding hall's delivered stock reserved for city upkeep.</summary>
    public sealed class SupplyState
    {
        /// <summary>Restores nonnegative pantry units, paid coverage and the active seconds used from founding grace.</summary>
        public SupplyState(long timberStock = 0, long breadStock = 0, long timberCoverage = 0, long breadCoverage = 0, long graceSecondsUsed = 0)
        {
            if (timberStock < 0 || breadStock < 0 || timberCoverage < 0 || breadCoverage < 0 || graceSecondsUsed < 0)
            {
                throw new ArgumentException("Supply stock, coverage and used grace must be nonnegative.");
            }

            TimberStock = timberStock;
            BreadStock = breadStock;
            TimberCoverage = timberCoverage;
            BreadCoverage = breadCoverage;
            GraceSecondsUsed = graceSecondsUsed;
        }

        /// <summary>Paid timber coverage left, in resident-seconds.</summary>
        public long TimberCoverage { get; private set; }

        /// <summary>Paid bread coverage left, in resident-seconds.</summary>
        public long BreadCoverage { get; private set; }

        /// <summary>Active seconds already used from the one-time founding allowance.</summary>
        public long GraceSecondsUsed { get; private set; }

        /// <summary>The number of delivered timber units awaiting consumption.</summary>
        public long TimberStock { get; private set; }

        /// <summary>The number of delivered bread units awaiting consumption.</summary>
        public long BreadStock { get; private set; }

        /// <summary>Returns the stored quantity of a good reserved for upkeep. An unrelated good has no pantry stock.</summary>
        public long StockOf(UpkeepDefinition rules, ItemId item) =>
            item == rules.Timber ? TimberStock : item == rules.Bread ? BreadStock : 0;

        /// <summary>Returns the paid coverage remaining for the specified supply good, in resident-seconds.</summary>
        internal long CoverageOf(UpkeepDefinition rules, ItemId item) => item == rules.Timber ? TimberCoverage : BreadCoverage;

        /// <summary>Records active seconds used from the one-time founding allowance.</summary>
        internal void UseGrace(long seconds) => GraceSecondsUsed = checked(GraceSecondsUsed + seconds);

        /// <summary>Opens whole units to pay for work and stores the resulting paid coverage.</summary>
        internal void Consume(UpkeepDefinition rules, ItemId item, long units, long coverage)
        {
            if (item == rules.Timber)
            {
                TimberStock = checked(TimberStock - units);
                TimberCoverage = coverage;
            }
            else
            {
                BreadStock = checked(BreadStock - units);
                BreadCoverage = coverage;
            }
        }

        /// <summary>Receives a known supply good up to the current hall capacity. The caller keeps goods that do not fit.</summary>
        internal long Receive(UpkeepDefinition rules, ItemId item, long capacity, long offered)
        {
            long stored = StockOf(rules, item);
            long accepted = Math.Min(offered, Math.Max(0, capacity - stored));
            if (item == rules.Timber)
            {
                TimberStock = checked(stored + accepted);
            }
            else
            {
                BreadStock = checked(stored + accepted);
            }

            return accepted;
        }
    }
}
