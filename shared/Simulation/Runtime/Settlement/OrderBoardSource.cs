#nullable enable
using System.Collections.Generic;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Settlement
{
    /// <summary>
    /// The order board's events inside <see cref="Simulator.Advance"/> (M1-05, <c>04</c> section 21): the board opens at the second the
    /// city's first order building is finished (every slot due then, and the first caravan); an empty slot refills at its second, in slot
    /// order; a caravan arrives at its second, replacing the one in town, and the next is due at the next caravan day's start. It runs after
    /// the building timers, so a construction that finishes at a second opens the board at that same second.
    /// </summary>
    internal sealed class OrderBoardSource : IEventSource
    {
        /// <summary>The report's building changes when a closed board last looked for a finished order building; −1 before the first look.</summary>
        private int _seenBuildingChanges = -1;

        /// <inheritdoc />
        public long? NextDueAt(CityState city) => city.Orders.IsOpen ? city.Orders.NextDueAt() : null;

        /// <inheritdoc />
        public void CompleteDue(CityState city, GameContent content, long time, SettlementReportBuilder report)
        {
            OrdersDefinition? orders = content.Orders;
            OrderBoard board = city.Orders;
            if (orders is null)
            {
                return;
            }

            if (!board.IsOpen)
            {
                // Only a completed construction can finish an order building: look again only when one has completed since the last look.
                if (report.BuildingChanges == _seenBuildingChanges)
                {
                    return;
                }

                _seenBuildingChanges = report.BuildingChanges;
                if (!HasFinishedOrderBuilding(city, orders))
                {
                    return;
                }

                board.Open(orders.Slots, time);
            }

            for (int slot = 0; slot < board.Slots.Count; slot++)
            {
                if (board.Slots[slot].RefillAt == time)
                {
                    MerchantOrder? order = OrderGenerator.BoardOrder(city, content, board.NextOrderNumber, time);
                    if (order is null)
                    {
                        // Nothing to ask for now: the slot tries again after the tier's wait.
                        board.Empty(slot, checked(time + orders.TierFor(city.Chronicle.OpenChapter).RefillSeconds));
                    }
                    else
                    {
                        board.Fill(slot, order);
                    }
                }
            }

            if (board.NextCaravanAt == time)
            {
                MerchantOrder? caravan = OrderGenerator.Caravan(city, content, checked(board.CaravansArrived + 1), time);
                board.ArriveCaravan(caravan, OrderGenerator.NextDayStart(board, orders, time));
            }
        }

        /// <summary>Whether the city has a finished building of the order building's type.</summary>
        private static bool HasFinishedOrderBuilding(CityState city, OrdersDefinition orders)
        {
            IReadOnlyList<Building> buildings = city.Buildings;
            for (int index = 0; index < buildings.Count; index++)
            {
                if (buildings[index].TypeId == orders.Building && buildings[index].IsBuilt)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
