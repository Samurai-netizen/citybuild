#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Core
{
    /// <summary>
    /// The city's order board and caravan as one server snapshot sent them (<c>05</c> Snapshot → <c>city.orders</c>, M1-05). It lives beside
    /// the engine's city, not in it, as the Chronicle does: the answer never carries the seed the cards come from, so display prediction could
    /// not foresee a card; the board's cards are always the server's. Immutable; the slots are copied.
    /// </summary>
    public sealed class OrdersSnapshot
    {
        /// <summary>Creates the board.</summary>
        /// <param name="isOpen">Whether the board has opened (the first Trading Post was finished).</param>
        /// <param name="slots">The slots in slot order; empty while the board is closed.</param>
        /// <param name="caravan">The caravan in town, or null.</param>
        /// <param name="nextCaravanAt">The city second the next caravan arrives; null while the board is closed.</param>
        /// <param name="caravansArrived">How many caravans have arrived.</param>
        /// <exception cref="ArgumentNullException"><paramref name="slots"/> or one of them is null.</exception>
        /// <exception cref="ArgumentException">A closed board with slots, a caravan or a caravan second; a negative count.</exception>
        public OrdersSnapshot(bool isOpen, IReadOnlyList<OrderSlot> slots, MerchantOrder? caravan, long? nextCaravanAt, long caravansArrived)
        {
            if (slots == null)
            {
                throw new ArgumentNullException(nameof(slots));
            }

            if (caravansArrived < 0)
            {
                throw new ArgumentException("The caravans arrived are 0 or more.", nameof(caravansArrived));
            }

            if (!isOpen && (slots.Count > 0 || caravan != null || nextCaravanAt != null))
            {
                throw new ArgumentException("A closed board has no slots, no caravan and no caravan second.", nameof(isOpen));
            }

            var copy = new OrderSlot[slots.Count];
            for (int index = 0; index < copy.Length; index++)
            {
                copy[index] = slots[index] ?? throw new ArgumentNullException(nameof(slots), "A slot must not be null.");
            }

            IsOpen = isOpen;
            Slots = copy;
            Caravan = caravan;
            NextCaravanAt = nextCaravanAt;
            CaravansArrived = caravansArrived;
        }

        /// <summary>Whether the board has opened.</summary>
        public bool IsOpen { get; }

        /// <summary>The slots in slot order: a slot's index is the one a command names.</summary>
        public IReadOnlyList<OrderSlot> Slots { get; }

        /// <summary>The caravan in town, or null.</summary>
        public MerchantOrder? Caravan { get; }

        /// <summary>The city second the next caravan arrives; null while the board is closed.</summary>
        public long? NextCaravanAt { get; }

        /// <summary>How many caravans have arrived.</summary>
        public long CaravansArrived { get; }
    }
}
