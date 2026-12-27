#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Display
{
    /// <summary>Projects the outstanding deliveries to a building by origin and item, without changing simulation state.</summary>
    public static class DeliveryDisplay
    {
        /// <summary>Counts resident shuttles, saved courier jobs and cargo committed to a courier's next route stop.</summary>
        public static IReadOnlyDictionary<(int SourceId, ItemId Item), long> Incoming(CityState city, GameContent content, int targetId)
        {
            var totals = new Dictionary<(int SourceId, ItemId Item), long>();
            foreach (Trip trip in city.Trips)
            {
                if (trip.TargetId == targetId)
                {
                    long outbound = trip.Leg == TripLeg.ToTarget ? trip.Quantity : 0;
                    Add(totals, trip.SourceId, trip.Item, checked(outbound + trip.Remaining));
                }
            }

            foreach (Courier courier in city.Couriers)
            {
                bool onLeg = courier.State == CourierState.Walking || courier.State == CourierState.Blocked;
                if (city.TryGetRoute(courier.StationId, courier.Slot, out Route? route))
                {
                    if (onLeg && courier.ToStop > 0 && route!.Stops[courier.ToStop - 1].BuildingId == targetId)
                    {
                        AddRouteCargo(totals, content, courier, route.Stops[courier.ToStop - 1]);
                    }

                    continue;
                }

                bool first = true;
                foreach (DeliveryLine line in city.DeliveryLines)
                {
                    if (line.StationId != courier.StationId || line.Slot != courier.Slot)
                    {
                        continue;
                    }

                    if (line.TargetId == targetId)
                    {
                        long outstanding = first && onLeg
                            ? courier.ToStop switch
                            {
                                2 => courier.CarriedOf(line.Item),
                                DeliveryLine.ReturnLoadStop => 0,
                                _ => line.Quantity,
                            }
                            : line.Quantity;
                        Add(totals, line.SourceId, line.Item, outstanding);
                    }

                    first = false;
                }
            }

            return totals;
        }

        /// <summary>Projects the next stop's unload actions against current cargo, retaining the actual origins in unload order.</summary>
        private static void AddRouteCargo(Dictionary<(int, ItemId), long> totals, GameContent content, Courier courier, RouteStop stop)
        {
            var planned = new Dictionary<ItemId, long>();
            foreach (RouteAction action in stop.Actions)
            {
                if (action.Kind == RouteActionKind.Put)
                {
                    planned.TryGetValue(action.Item, out long alreadyPlanned);
                    long available = courier.CarriedOf(action.Item) - alreadyPlanned;
                    long quantity = Math.Min(AmountRules.Of(content, action.Amount, available), available);
                    planned[action.Item] = checked(alreadyPlanned + quantity);
                }
            }

            foreach (CourierLoad load in courier.Loads)
            {
                if (planned.TryGetValue(load.Item, out long left) && left > 0)
                {
                    long quantity = Math.Min(left, load.Quantity);
                    Add(totals, load.FromId, load.Item, quantity);
                    planned[load.Item] = left - quantity;
                }
            }
        }

        /// <summary>Adds a positive outstanding amount to its origin and item total.</summary>
        private static void Add(Dictionary<(int, ItemId), long> totals, int sourceId, ItemId item, long quantity)
        {
            if (quantity > 0)
            {
                var key = (sourceId, item);
                totals.TryGetValue(key, out long previous);
                totals[key] = checked(previous + quantity);
            }
        }
    }
}
