#nullable enable

namespace CityBuilder.Simulation.Content.Data
{
    /// <summary>The optional per-project construction crew rules before content validation.</summary>
    public sealed class ConstructionCrewData
    {
        /// <summary>Required. The number of builders assignable to one site before research.</summary>
        public int? BaseLimit { get; set; }

        /// <summary>Required. The number of exact work units for one second of work by the first builder.</summary>
        public long? WorkUnitsPerWorkerSecond { get; set; }

        /// <summary>Required. The numerator of the contribution multiplier for each additional builder.</summary>
        public int? ContributionNumerator { get; set; }

        /// <summary>Required. The denominator of the contribution multiplier for each additional builder.</summary>
        public int? ContributionDenominator { get; set; }

        /// <summary>Required. The share of the whole crew's speed retained during a shortage, in permille.</summary>
        public int? ShortageSpeedPermille { get; set; }
    }
}
