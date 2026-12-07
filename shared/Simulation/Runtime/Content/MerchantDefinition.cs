#nullable enable
using System;
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// One merchant of the order board (M1-05, <c>29</c> → Merchant orders): an id, a display name and the goods of its kind. The mixer (the
    /// quartermaster) and the caravan's merchant have no goods of their own.
    /// </summary>
    public sealed class MerchantDefinition
    {
        /// <summary>Creates a merchant from values the shape phase has read.</summary>
        internal MerchantDefinition(MerchantId id, string name, IReadOnlyList<ItemId> items)
        {
            Id = id;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Items = items ?? throw new ArgumentNullException(nameof(items));
        }

        /// <summary>The merchant's id.</summary>
        public MerchantId Id { get; }

        /// <summary>The display name, for example <c>Hob the Woodmonger</c>.</summary>
        public string Name { get; }

        /// <summary>The goods of the merchant's kind, in file order; empty for the mixer and the caravan's merchant.</summary>
        public IReadOnlyList<ItemId> Items { get; }
    }
}
