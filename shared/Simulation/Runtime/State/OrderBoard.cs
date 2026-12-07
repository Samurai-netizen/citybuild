#nullable enable
using System;
using System.Collections.Generic;

namespace CityBuilder.Simulation.State
{
    /// <summary>
    /// A city's merchant orders and caravan (M1-05, <c>04</c> section 21): the seed its orders come from, the real second its clock started
    /// (for the caravan's day), whether the board is open (the first order building is finished), its slots, the next order number, the
    /// caravan in town and when the next one arrives. Only the engine changes it, through <see cref="Settlement.Simulator"/> and the order
    /// rules.
    /// </summary>
    public sealed class OrderBoard
    {
        /// <summary>The slots, in slot order; empty while the board is closed.</summary>
        private readonly List<OrderSlot> _slots;

        /// <summary>A closed board: what a new city starts with.</summary>
        /// <param name="seed">The seed of the city's orders (from the city's id, decision 1 of M1-05).</param>
        /// <param name="clockOriginUnixSec">The server's Unix second at which the city clock was 0.</param>
        public OrderBoard(long seed = 0, long clockOriginUnixSec = 0)
            : this(seed, clockOriginUnixSec, false, null, 1, null, null, 0)
        {
        }

        /// <summary>Restores a board with every value, for example from the database.</summary>
        /// <param name="seed">The seed of the city's orders.</param>
        /// <param name="clockOriginUnixSec">The server's Unix second at which the city clock was 0.</param>
        /// <param name="isOpen">Whether the board has opened; a closed board has no slots, caravan or caravan time, and its counters at their start.</param>
        /// <param name="slots">The slots in slot order; null for none.</param>
        /// <param name="nextOrderNumber">The number the next board order gets, above every order's on the board, at least 1.</param>
        /// <param name="caravan">The caravan in town, or null; its number at most <paramref name="caravansArrived"/>.</param>
        /// <param name="nextCaravanAt">The second the next caravan arrives; set exactly when the board is open.</param>
        /// <param name="caravansArrived">How many caravans have arrived, at least 0.</param>
        /// <exception cref="ArgumentException">The values don't form a valid board; the message says which rule they break.</exception>
        public OrderBoard(
            long seed,
            long clockOriginUnixSec,
            bool isOpen,
            IEnumerable<OrderSlot>? slots,
            long nextOrderNumber,
            MerchantOrder? caravan,
            long? nextCaravanAt,
            long caravansArrived)
        {
            _slots = new List<OrderSlot>(slots ?? Array.Empty<OrderSlot>());
            if (nextOrderNumber < 1 || caravansArrived < 0 || nextCaravanAt < 0)
            {
                throw new ArgumentException("The next order number must be at least 1, and the caravan count and second not negative.");
            }

            if (!isOpen && (_slots.Count > 0 || caravan is not null || nextCaravanAt.HasValue || caravansArrived > 0 || nextOrderNumber > 1))
            {
                throw new ArgumentException("A closed board has no slots, caravan or caravan time, and its counters at their start.");
            }

            if (isOpen && !nextCaravanAt.HasValue)
            {
                throw new ArgumentException("An open board knows when the next caravan arrives.", nameof(nextCaravanAt));
            }

            if (caravan is not null && caravan.Number > caravansArrived)
            {
                throw new ArgumentException("The caravan's number is above the caravans arrived.", nameof(caravan));
            }

            var numbers = new HashSet<long>();
            foreach (OrderSlot slot in _slots)
            {
                if (slot is null)
                {
                    throw new ArgumentNullException(nameof(slots));
                }

                if (slot.Order is not null && (slot.Order.Number >= nextOrderNumber || !numbers.Add(slot.Order.Number) || slot.Order.Decoration.HasValue))
                {
                    throw new ArgumentException("Board orders have distinct numbers below the next one and no decoration.", nameof(slots));
                }
            }

            Seed = seed;
            ClockOriginUnixSec = clockOriginUnixSec;
            IsOpen = isOpen;
            NextOrderNumber = nextOrderNumber;
            Caravan = caravan;
            NextCaravanAt = nextCaravanAt;
            CaravansArrived = caravansArrived;
            Slots = _slots.AsReadOnly();
        }

        /// <summary>The seed of the city's orders (<c>04</c> section 21).</summary>
        public long Seed { get; }

        /// <summary>The server's Unix second at which the city clock was 0: the caravan's day is the real UTC day (owner, M1-05).</summary>
        public long ClockOriginUnixSec { get; }

        /// <summary>Whether the board has opened: the city's first order building was finished.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>The slots, in slot order; empty while the board is closed.</summary>
        public IReadOnlyList<OrderSlot> Slots { get; }

        /// <summary>The number the next board order gets.</summary>
        public long NextOrderNumber { get; private set; }

        /// <summary>The caravan in town, or null (none yet, or the last one was fulfilled).</summary>
        public MerchantOrder? Caravan { get; private set; }

        /// <summary>The city-clock second the next caravan arrives, or null while the board is closed.</summary>
        public long? NextCaravanAt { get; private set; }

        /// <summary>How many caravans have arrived since the board opened.</summary>
        public long CaravansArrived { get; private set; }

        /// <summary>The earliest second something on the board is due (a slot's refill or the next caravan), or null when nothing is.</summary>
        public long? NextDueAt()
        {
            long? next = NextCaravanAt;
            for (int index = 0; index < _slots.Count; index++)
            {
                long? refill = _slots[index].RefillAt;
                if (refill.HasValue && (!next.HasValue || refill.Value < next.Value))
                {
                    next = refill;
                }
            }

            return next;
        }

        /// <summary>Opens the board with <paramref name="slots"/> empty slots due at <paramref name="time"/> and the first caravan due then too.</summary>
        internal void Open(int slots, long time)
        {
            IsOpen = true;
            for (int index = 0; index < slots; index++)
            {
                _slots.Add(new OrderSlot(time));
            }

            NextCaravanAt = time;
        }

        /// <summary>Puts a new board order into a slot and moves the next order number on.</summary>
        internal void Fill(int slot, MerchantOrder order)
        {
            _slots[slot] = new OrderSlot(order);
            NextOrderNumber = checked(order.Number + 1);
        }

        /// <summary>Empties a slot (an order fulfilled or dismissed, or none could be made): it refills at <paramref name="refillAt"/>.</summary>
        internal void Empty(int slot, long refillAt) => _slots[slot] = new OrderSlot(refillAt);

        /// <summary>A caravan arrives (it replaces the one in town, if any; <paramref name="caravan"/> null: none could be made) and the next is due at <paramref name="nextAt"/>.</summary>
        internal void ArriveCaravan(MerchantOrder? caravan, long nextAt)
        {
            CaravansArrived = checked(CaravansArrived + 1);
            Caravan = caravan;
            NextCaravanAt = nextAt;
        }

        /// <summary>The caravan leaves fulfilled; the next still arrives at its time.</summary>
        internal void ClearCaravan() => Caravan = null;
    }
}
