#nullable enable

namespace CityBuilder.Simulation.Content
{
    /// <summary>Raises the worker limit at every construction site in a crew-based catalog. JSON: <c>constructionCrewLimitBonus</c>.</summary>
    public sealed class ConstructionCrewLimitBonusEffect : ResearchEffect
    {
        /// <summary>Stores the proposed crew limit bonus for content validation.</summary>
        internal ConstructionCrewLimitBonusEffect(long amount)
        {
            Amount = amount;
        }

        /// <summary>The positive number of additional builders allowed per construction site.</summary>
        public long Amount { get; }
    }
}
