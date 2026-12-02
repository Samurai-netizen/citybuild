#nullable enable
using System;

namespace CityBuilder.Simulation.State
{
    /// <summary>
    /// One slot of the order board (M1-05, <c>04</c> section 21): it holds an order, or it is empty and refills at a second. An order never
    /// expires (G44); a slot is emptied only by fulfilling or dismissing its order.
    /// </summary>
    public sealed class OrderSlot
    {
        /// <summary>A slot holding an order.</summary>
        /// <param name="order">The order.</param>
        public OrderSlot(MerchantOrder order)
        {
            Order = order ?? throw new ArgumentNullException(nameof(order));
        }

        /// <summary>An empty slot that refills at <paramref name="refillAt"/>.</summary>
        /// <param name="refillAt">The city-clock second a new order appears in it, at least 0.</param>
        /// <exception cref="ArgumentException"><paramref name="refillAt"/> is negative.</exception>
        public OrderSlot(long refillAt)
        {
            if (refillAt < 0)
            {
                throw new ArgumentException("The refill second must not be negative.", nameof(refillAt));
            }

            RefillAt = refillAt;
        }

        /// <summary>The order in the slot, or null when it is empty.</summary>
        public MerchantOrder? Order { get; }

        /// <summary>The second an empty slot refills, or null when it holds an order.</summary>
        public long? RefillAt { get; }
    }
}
