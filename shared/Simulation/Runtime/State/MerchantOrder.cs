#nullable enable
using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Simulation.State
{
    /// <summary>
    /// One order on the board, or the caravan (M1-05, <c>04</c> section 21): its number, the merchant who asks, the goods and amounts, the
    /// coins it pays, the second it appeared, and for some caravans a decoration. It never changes: fulfilling or dismissing it removes it.
    /// </summary>
    public sealed class MerchantOrder
    {
        /// <summary>Creates an order, for example when the generator makes one or a city is restored from the database.</summary>
        /// <param name="number">The order's number: the board's orders count from 1, the caravans count from 1 apart from them.</param>
        /// <param name="merchant">The merchant who asks.</param>
        /// <param name="goods">The goods and amounts, each good once, each amount at least 1, at least one good; any order.</param>
        /// <param name="price">The coins it pays, at least 0.</param>
        /// <param name="createdAt">The city-clock second it appeared, at least 0.</param>
        /// <param name="decoration">The decoration a caravan brings besides its coins; null for none (always null for a board order).</param>
        /// <exception cref="ArgumentException">The values break one of the rules above; the message says which.</exception>
        public MerchantOrder(long number, MerchantId merchant, IEnumerable<KeyValuePair<ItemId, long>> goods, long price, long createdAt, DecorationId? decoration = null)
        {
            if (number < 1 || price < 0 || createdAt < 0)
            {
                throw new ArgumentException("The number must be at least 1, and the price and the second not negative.");
            }

            var lines = new List<ItemQuantity>();
            foreach (KeyValuePair<ItemId, long> good in goods ?? throw new ArgumentNullException(nameof(goods)))
            {
                if (good.Value < 1)
                {
                    throw new ArgumentException(FormattableString.Invariant($"The amount of {good.Key} must be at least 1."), nameof(goods));
                }

                lines.Add(new ItemQuantity(good.Key, good.Value));
            }

            lines.Sort((left, right) => left.Item.CompareTo(right.Item));
            for (int index = 0; index < lines.Count; index++)
            {
                if (index > 0 && lines[index].Item == lines[index - 1].Item)
                {
                    throw new ArgumentException(FormattableString.Invariant($"{lines[index].Item} is listed twice."), nameof(goods));
                }
            }

            if (lines.Count == 0)
            {
                throw new ArgumentException("An order asks for at least one good.", nameof(goods));
            }

            Number = number;
            Merchant = merchant;
            Goods = lines.AsReadOnly();
            Price = price;
            CreatedAt = createdAt;
            Decoration = decoration;
        }

        /// <summary>The order's number (board orders and caravans count apart).</summary>
        public long Number { get; }

        /// <summary>The merchant who asks.</summary>
        public MerchantId Merchant { get; }

        /// <summary>The goods and amounts, sorted by item id.</summary>
        public IReadOnlyList<ItemQuantity> Goods { get; }

        /// <summary>The coins it pays.</summary>
        public long Price { get; }

        /// <summary>The city-clock second it appeared.</summary>
        public long CreatedAt { get; }

        /// <summary>The decoration a caravan brings besides its coins, or null.</summary>
        public DecorationId? Decoration { get; }

        /// <summary>Whether another order asks the same merchant, goods, amounts and price (the card a player sees; number and second aside).</summary>
        /// <param name="other">The other order.</param>
        /// <returns>True when the two cards are the same.</returns>
        public bool SameCardAs(MerchantOrder other)
        {
            if (other is null || other.Merchant != Merchant || other.Price != Price || other.Goods.Count != Goods.Count)
            {
                return false;
            }

            for (int index = 0; index < Goods.Count; index++)
            {
                if (other.Goods[index].Item != Goods[index].Item || other.Goods[index].Quantity != Goods[index].Quantity)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
