#nullable enable
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content
{
    /// <summary>The opening residents, mandatory first building and cottage limits for catalogs with a founding camp.</summary>
    public sealed class FoundingDefinition
    {
        /// <summary>Stores the values the content reader has parsed for the founding rules to validate.</summary>
        internal FoundingDefinition(int founders, BuildingTypeId hall, BuildingTypeId cottage, IEnumerable<int> cottageLimits)
        {
            Founders = founders;
            Hall = hall;
            Cottage = cottage;
            CottageLimits = ReadOnlyLists.From(cottageLimits);
        }

        /// <summary>The number of residents present as soon as the city is created.</summary>
        public int Founders { get; }

        /// <summary>The type of the unique founding building.</summary>
        public BuildingTypeId Hall { get; }

        /// <summary>The housing type whose citywide limit depends on the hall level.</summary>
        public BuildingTypeId Cottage { get; }

        /// <summary>The positive, nondecreasing cottage limits in ascending hall level order.</summary>
        public IReadOnlyList<int> CottageLimits { get; }
    }
}
