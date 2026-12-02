#nullable enable
using System;
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// The daily caravan (M1-05, <c>29</c> → The caravan): its merchant, how many kinds it mixes, the factor on the tier's amounts, its markup,
    /// and the decorations every <see cref="DecorationEvery"/>-th caravan brings in turn.
    /// </summary>
    public sealed class CaravanDefinition
    {
        /// <summary>Creates the caravan from values the shape phase has read.</summary>
        internal CaravanDefinition(
            MerchantId merchant, ValueRange kinds, long amountFactor, int markupPermille, int decorationEvery, IReadOnlyList<DecorationId> decorations)
        {
            Merchant = merchant;
            Kinds = kinds;
            AmountFactor = amountFactor;
            MarkupPermille = markupPermille;
            DecorationEvery = decorationEvery;
            Decorations = decorations ?? throw new ArgumentNullException(nameof(decorations));
        }

        /// <summary>The caravan's merchant.</summary>
        public MerchantId Merchant { get; }

        /// <summary>How many merchants' kinds a caravan mixes.</summary>
        public ValueRange Kinds { get; }

        /// <summary>How many times the tier's amounts a caravan asks for.</summary>
        public long AmountFactor { get; }

        /// <summary>The caravan's markup, in permille of the reference price.</summary>
        public int MarkupPermille { get; }

        /// <summary>Every how many caravans one brings a decoration; 0 for never.</summary>
        public int DecorationEvery { get; }

        /// <summary>The decorations those caravans bring, in turn.</summary>
        public IReadOnlyList<DecorationId> Decorations { get; }

        /// <summary>The decoration caravan number <paramref name="number"/> brings (the 1st is number 1), or null for none.</summary>
        /// <param name="number">The caravan's number, at least 1.</param>
        /// <returns>The decoration, or null.</returns>
        public DecorationId? DecorationOf(long number)
        {
            if (DecorationEvery < 1 || Decorations.Count == 0 || number % DecorationEvery != 0)
            {
                return null;
            }

            return Decorations[(int)(((number / DecorationEvery) - 1) % Decorations.Count)];
        }
    }
}
