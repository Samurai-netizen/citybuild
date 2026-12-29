#nullable enable
using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Rules
{
    /// <summary>
    /// What a demolition gives back and loses (M1-06; <c>core-instructions/04-simulation-model.md</c> sections 8, 18 and 19): the content's share
    /// of the coins paid for the building, and the goods that go with it. Used by <see cref="CityRules.DemolishBuilding"/> and, for the
    /// confirmation, by the client. Immutable.
    /// </summary>
    public sealed class DemolitionPreview
    {
        /// <summary>Creates a preview from the computed values.</summary>
        internal DemolitionPreview(long refund, IReadOnlyList<ItemQuantity> lost, IReadOnlyList<ItemQuantity> cycleInputs)
        {
            Refund = refund;
            Lost = lost;
            CycleInputs = cycleInputs;
        }

        /// <summary>The coins that come back: the content's demolish share of the coins paid, rounded down; 0 or more.</summary>
        public long Refund { get; }

        /// <summary>
        /// The goods lost, in content item order, each at least 1: the store, a running cycle's inputs, the loads of trips from the building,
        /// what trips to it carry that won't fit back into their sources, and the courier loads taken from it. Empty when nothing is lost (then no confirmation is needed).
        /// </summary>
        public IReadOnlyList<ItemQuantity> Lost { get; }

        /// <summary>A running cycle's inputs (refunded, then lost with the store, so the ledger names both); empty when no cycle runs.</summary>
        internal IReadOnlyList<ItemQuantity> CycleInputs { get; }
    }

    /// <summary>
    /// The demolition of a building or construction site: its preview and its effect on the city. The checks are <see cref="CityRules.DemolishBuilding"/>'s.
    /// </summary>
    public static class Demolition
    {
        /// <summary>
        /// What demolishing <paramref name="building"/> would give back and lose now; changes nothing. The coins paid are its type's cost's
        /// coins and each upgrade cost's coins up to its level (decision 2 of the M1-06 build log).
        /// </summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="building">A building of the city.</param>
        /// <returns>The refund and the goods lost.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static DemolitionPreview Preview(CityState city, GameContent content, Building building)
        {
            if (city is null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            if (content is null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (building is null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            BuildingDefinition definition = CityQueries.DefinitionOf(content, building.TypeId);
            long paid = Costs.CoinsOf(content, definition.Cost);
            for (int level = 2; level <= building.Level; level++)
            {
                paid = checked(paid + Costs.CoinsOf(content, definition.GetLevel(level).UpgradeCost));
            }

            IReadOnlyList<ItemQuantity> inputs = building.Phase == BuildingPhase.Producing
                ? CityQueries.RecipeOf(content, building.TypeId, building.Level).Inputs
                : Array.Empty<ItemQuantity>();
            Dictionary<ItemId, long> unreturned = Unreturned(city, content, building.Id);
            var lost = new List<ItemQuantity>();
            foreach (ItemDefinition item in content.Items)
            {
                unreturned.TryGetValue(item.Id, out long rest);
                long quantity = checked(LostOf(city, building, item.Id, inputs) + rest);
                if (quantity > 0)
                {
                    lost.Add(new ItemQuantity(item.Id, quantity));
                }
            }

            return new DemolitionPreview(IntegerMath.ApplyPermille(paid, content.Rules.DemolishRefundPermille), lost.AsReadOnly(), inputs);
        }

        /// <summary>
        /// Removes the building and everything that names it (the checks passed): trips from it end (their load lost), trips to it end, putting
        /// their load back into the source at once as far as it fits (the rest lost); courier loads taken from it are lost; delivery lines naming it go
        /// and route stops at it go (a route left with fewer than two stops or with one building twice in a row is cleared); a courier whose
        /// work changed stops working (section 19); a station's own couriers give their loads back and go with its routes and lines. Then the
        /// refund goes into the purse. Returns the items refunded (the coins, then a running cycle's inputs).
        /// </summary>
        internal static IReadOnlyList<ItemQuantity> Apply(CityState city, GameContent content, Building building, DemolitionPreview preview)
        {
            int id = building.Id;
            EndTrips(city, content, id);
            DropLoadsFrom(city, id);
            RemoveStation(city, content, id);
            RemoveLines(city, content, id);
            TrimRoutes(city, content, id);
            StopBlockedAt(city, content, id);
            if (CityQueries.DefinitionOf(content, building.TypeId).Kind == BuildingKind.SurveyStation)
            {
                city.Survey.SetQueue(System.Array.Empty<SurveyTile>());
            }

            city.RemoveBuilding(id);
            city.AddToPurse(preview.Refund);

            var refunded = new List<ItemQuantity>();
            if (preview.Refund > 0)
            {
                refunded.Add(new ItemQuantity(content.Currency, preview.Refund));
            }

            refunded.AddRange(preview.CycleInputs);
            return refunded.AsReadOnly();
        }

        /// <summary>How much of <paramref name="item"/> goes with the building: its store, the cycle's inputs, trips from it, courier loads from it.</summary>
        private static long LostOf(CityState city, Building building, ItemId item, IReadOnlyList<ItemQuantity> inputs)
        {
            long quantity = building.GetStock(item);
            for (int index = 0; index < inputs.Count; index++)
            {
                if (inputs[index].Item == item)
                {
                    quantity = checked(quantity + inputs[index].Quantity);
                }
            }

            IReadOnlyList<Trip> trips = city.Trips;
            for (int index = 0; index < trips.Count; index++)
            {
                if (trips[index].SourceId == building.Id && trips[index].Item == item)
                {
                    quantity = checked(quantity + trips[index].Quantity);
                }
            }

            IReadOnlyList<Courier> couriers = city.Couriers;
            for (int index = 0; index < couriers.Count; index++)
            {
                IReadOnlyList<CourierLoad> loads = couriers[index].Loads;
                for (int part = 0; part < loads.Count; part++)
                {
                    if (couriers[index].StationId != building.Id && loads[part].FromId == building.Id && loads[part].Item == item)
                    {
                        quantity = checked(quantity + loads[part].Quantity);
                    }
                }
            }

            return quantity;
        }

        /// <summary>
        /// Per good, what the trips to the building carry that won't fit back into their sources: the trips put back in id order, each into
        /// the room the earlier ones left (<see cref="EndTrips"/> does the same).
        /// </summary>
        private static Dictionary<ItemId, long> Unreturned(CityState city, GameContent content, int id)
        {
            var rest = new Dictionary<ItemId, long>();
            var room = new Dictionary<(int Source, ItemId Item), long>();
            IReadOnlyList<Trip> trips = city.Trips;
            for (int index = 0; index < trips.Count; index++)
            {
                Trip trip = trips[index];
                if (trip.TargetId != id || trip.SourceId == id || trip.Quantity == 0)
                {
                    continue;
                }

                (int, ItemId) key = (trip.SourceId, trip.Item);
                if (!room.TryGetValue(key, out long left))
                {
                    left = CityQueries.Room(city, content, city.Buildings[city.IndexOfBuilding(trip.SourceId)], trip.Item);
                }

                long back = Math.Min(trip.Quantity, left);
                room[key] = left - back;
                if (back < trip.Quantity)
                {
                    rest.TryGetValue(trip.Item, out long sum);
                    rest[trip.Item] = checked(sum + trip.Quantity - back);
                }
            }

            return rest;
        }

        /// <summary>
        /// Trips from the building end (their load is lost); trips to it end too, putting their load back into the source as far as it fits
        /// (the rest is lost, <see cref="Unreturned"/>), so no trip names the building.
        /// </summary>
        private static void EndTrips(CityState city, GameContent content, int id)
        {
            IReadOnlyList<Trip> trips = city.Trips;
            int index = 0;
            while (index < trips.Count)
            {
                Trip trip = trips[index];
                if (trip.SourceId == id)
                {
                    city.RemoveTripAt(index);
                    continue;
                }

                if (trip.TargetId == id)
                {
                    // The sending ends: what the worker holds goes back at once, as far as the source has room (never above it, M0-C-3).
                    if (trip.Quantity > 0)
                    {
                        HeldLoads.PutBack(city, content, trip);
                    }

                    city.RemoveTripAt(index);
                    continue;
                }

                index++;
            }
        }

        /// <summary>Every courier of another station drops what it carries from the building: those goods are lost with it.</summary>
        private static void DropLoadsFrom(CityState city, int id)
        {
            IReadOnlyList<Courier> couriers = city.Couriers;
            for (int index = 0; index < couriers.Count; index++)
            {
                Courier courier = couriers[index];
                if (courier.StationId == id || !HasLoadFrom(courier, id))
                {
                    continue;
                }

                foreach (CourierLoad part in courier.TakeAllLoads())
                {
                    if (part.FromId != id)
                    {
                        courier.Load(part.Item, part.FromId, part.Quantity);
                    }
                }
            }
        }

        /// <summary>Whether the courier carries goods taken from building <paramref name="id"/>.</summary>
        private static bool HasLoadFrom(Courier courier, int id)
        {
            IReadOnlyList<CourierLoad> loads = courier.Loads;
            for (int part = 0; part < loads.Count; part++)
            {
                if (loads[part].FromId == id)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A demolished station's couriers give their loads back (they fit: checked) and go, with their routes and lines.</summary>
        private static void RemoveStation(CityState city, GameContent content, int id)
        {
            IReadOnlyList<Courier> couriers = city.Couriers;
            int index = 0;
            while (index < couriers.Count)
            {
                Courier courier = couriers[index];
                if (courier.StationId != id)
                {
                    index++;
                    continue;
                }

                HeldLoads.PutBack(city, content, courier);
                city.RemoveLinesOf(id, courier.Slot);
                city.ClearRoute(id, courier.Slot);
                city.RemoveCourierAt(index);
            }

            // Routes of slots without a courier stay with their slots (CR-0008-T1 decision 48); with the station they go too.
            IReadOnlyList<Route> routes = city.Routes;
            for (int route = routes.Count - 1; route >= 0; route--)
            {
                if (routes[route].StationId == id)
                {
                    city.ClearRoute(id, routes[route].Slot);
                }
            }
        }

        /// <summary>
        /// Delivery lines from or to the building go. A courier whose first line went stops working when it walked (or waited) for it, else
        /// gives back what that line loaded, as <see cref="CourierRules.CancelDelivery"/> does.
        /// </summary>
        private static void RemoveLines(CityState city, GameContent content, int id)
        {
            IReadOnlyList<Courier> couriers = city.Couriers;
            for (int index = 0; index < couriers.Count; index++)
            {
                Courier courier = couriers[index];
                bool firstGoes = city.TryGetFirstLine(courier.StationId, courier.Slot, out DeliveryLine? first) && Names(first, id);
                IReadOnlyList<DeliveryLine> lines = city.DeliveryLines;
                for (int line = lines.Count - 1; line >= 0; line--)
                {
                    if (lines[line].StationId == courier.StationId && lines[line].Slot == courier.Slot && Names(lines[line], id))
                    {
                        city.RemoveLineAt(line);
                    }
                }

                if (firstGoes && (courier.State == CourierState.Walking || (courier.State == CourierState.Blocked && courier.ToStop >= 1)))
                {
                    CourierRules.StopWorking(city, content, courier);
                }
                else if (firstGoes)
                {
                    CourierRules.GiveLoadBack(city, content, courier);
                }
            }
        }

        /// <summary>Whether a delivery line takes from or brings to building <paramref name="id"/>.</summary>
        private static bool Names(DeliveryLine line, int id) => line.SourceId == id || line.TargetId == id;

        /// <summary>
        /// Route stops at the building go; a route left with fewer than two stops, or with one building at two neighbouring stops, is cleared.
        /// Either way the slot's courier stops working, as when its route is replaced (<c>04</c> section 8, SetRoute).
        /// </summary>
        private static void TrimRoutes(CityState city, GameContent content, int id)
        {
            IReadOnlyList<Route> routes = city.Routes;
            for (int index = routes.Count - 1; index >= 0; index--)
            {
                Route route = routes[index];
                var kept = new List<RouteStop>(route.Stops.Count);
                foreach (RouteStop stop in route.Stops)
                {
                    if (stop.BuildingId != id)
                    {
                        kept.Add(stop);
                    }
                }

                if (kept.Count == route.Stops.Count)
                {
                    continue;
                }

                if (kept.Count < 2 || Route.HasRepeatedNeighbour(kept))
                {
                    city.ClearRoute(route.StationId, route.Slot);
                }
                else
                {
                    city.SetRoute(new Route(route.StationId, route.Slot, kept));
                }

                int courier = city.FindCourier(route.StationId, route.Slot);
                if (courier >= 0)
                {
                    CourierRules.StopWorking(city, content, city.Couriers[courier]);
                }
            }
        }

        /// <summary>A courier still waiting at the building for a walk (on its way home, M1-03) stops working: it is at its station.</summary>
        private static void StopBlockedAt(CityState city, GameContent content, int id)
        {
            IReadOnlyList<Courier> couriers = city.Couriers;
            for (int index = 0; index < couriers.Count; index++)
            {
                if (couriers[index].State == CourierState.Blocked && couriers[index].WaitsAt == id)
                {
                    CourierRules.StopWorking(city, content, couriers[index]);
                }
            }
        }
    }
}
