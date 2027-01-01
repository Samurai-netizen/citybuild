#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Core
{
    /// <summary>
    /// One authoritative server snapshot in the engine's terms (<c>core-instructions/05-api-contract.md</c>, "Snapshot"): what
    /// <see cref="ClientCityStore"/> holds. It is immutable because its <see cref="CityState"/> never leaves this object: a reader gets a
    /// <see cref="CopyCity">copy</see>, so nothing can run the engine on the server's answer by accident. The network layer builds it from the
    /// DTO (Core cannot name the DTOs: <c>03</c>).
    /// </summary>
    public sealed class CitySnapshot
    {
        /// <summary>The city as the server sent it; only copies leave this object.</summary>
        private readonly CityState _city;

        /// <summary>Creates a snapshot.</summary>
        /// <param name="stateVersion">The city's stored version after the request.</param>
        /// <param name="contentVersion">The version of the content the server settled the city with.</param>
        /// <param name="city">The city at the snapshot's clock. The snapshot takes it over: the caller must not keep using it.</param>
        /// <param name="settlement">What the settlement of the request that gave this snapshot did, or null when it is not known (a snapshot made without an answer).</param>
        /// <param name="chronicle">The city's Chronicle as the server sent it (M1-04), or null for an answer without one.</param>
        /// <param name="orders">The city's order board as the server sent it (M1-05), or null for an answer without one.</param>
        /// <exception cref="ArgumentNullException"><paramref name="contentVersion"/> or <paramref name="city"/> is null.</exception>
        public CitySnapshot(long stateVersion, string contentVersion, CityState city, SettlementSummary? settlement = null, ChronicleSnapshot? chronicle = null,
            OrdersSnapshot? orders = null)
        {
            Settlement = settlement;
            Chronicle = chronicle;
            Orders = orders;
            StateVersion = stateVersion;
            ContentVersion = contentVersion ?? throw new ArgumentNullException(nameof(contentVersion));
            _city = city ?? throw new ArgumentNullException(nameof(city));
        }

        /// <summary>The city's stored version after the request; it rises only when a request changed the city.</summary>
        public long StateVersion { get; }

        /// <summary>The version of the content the server settled the city with.</summary>
        public string ContentVersion { get; }

        /// <summary>What the settlement of the request that gave this snapshot did (<c>05</c>, <c>settlement</c>); null when the snapshot was made without one.</summary>
        public SettlementSummary? Settlement { get; }

        /// <summary>The city's Chronicle as the server sent it (M1-04); null for an answer without one (an older server).</summary>
        public ChronicleSnapshot? Chronicle { get; }

        /// <summary>The city's order board as the server sent it (M1-05); null for an answer without one (an older server).</summary>
        public OrdersSnapshot? Orders { get; }

        /// <summary>The city clock of the snapshot, in seconds.</summary>
        public long Clock => _city.Clock;

        /// <summary>
        /// Whether this snapshot is newer than <paramref name="other"/>: a higher version, or the same version with a later clock. The same
        /// version at the same clock is the same city, for example a replayed command's stored answer, so it is not newer.
        /// </summary>
        /// <param name="other">The snapshot to compare with.</param>
        /// <returns>True when this snapshot should replace <paramref name="other"/>.</returns>
        public bool IsNewerThan(CitySnapshot other)
        {
            return StateVersion != other.StateVersion ? StateVersion > other.StateVersion : Clock > other.Clock;
        }

        /// <summary>A new city with every value of this snapshot's, which the caller may read or advance freely.</summary>
        /// <returns>The copy; it shares nothing that can change with the snapshot.</returns>
        public CityState CopyCity()
        {
            var buildings = new List<Building>(_city.Buildings.Count);
            foreach (Building building in _city.Buildings)
            {
                buildings.Add(new Building(
                    building.Id,
                    building.TypeId,
                    building.X,
                    building.Y,
                    building.Level,
                    building.AssignedWorkers,
                    building.Phase,
                    building.PhaseStartedAt,
                    building.PhaseEndsAt,
                    building.TargetLevel,
                    building.CycleLabor,
                    building.LaborRemaining,
                    building.SegmentStartedAt,
                    new List<KeyValuePair<ItemId, long>>(building.Store),
                    new List<KeyValuePair<ItemId, long>>(building.Needs),
                    building.Paused,
                    building.QueuedOrder,
                    building.Stockpile));
            }

            // The research changes in place when a delivery fills its needs or starts its timer (CR-0008), so it is copied too; so are trips,
            // which change at each end of a leg (CR-0008 D21). Delivery lines never change: they only leave the city.
            // Couriers walk, load and unload in place (CR-0008-T1 part G), so each is copied; routes never change in an advance.
            // The owned decorations are copied by the city's constructor (M1-04); the Chronicle and the order board are not the engine's on the client
            // (ChronicleSnapshot, OrdersSnapshot).
            ActiveResearch? research = _city.ActiveResearch;
            ActiveResearch? researchCopy = research == null
                ? null
                : new ActiveResearch(research.Id, research.StartedAt, research.EndsAt, new List<KeyValuePair<ItemId, long>>(research.Needs), research.Work);
            var couriers = new List<Courier>(_city.Couriers.Count);
            foreach (Courier courier in _city.Couriers)
            {
                couriers.Add(new Courier(
                    courier.StationId, courier.Slot, courier.State, courier.ToStop, courier.DepartedAt, courier.ArrivesAt, courier.Stamina, courier.Loads,
                    courier.WaitsAt));
            }

            var trips = new List<Trip>(_city.Trips.Count);
            foreach (Trip trip in _city.Trips)
            {
                trips.Add(new Trip(trip.Id, trip.SourceId, trip.TargetId, trip.Item, trip.Quantity, trip.DepartedAt, trip.ArrivesAt, trip.Remaining, trip.Leg));
            }

            return new CityState(
                _city.Clock, _city.Era, _city.NextBuildingId, _city.Purse, buildings, _city.CompletedResearch, researchCopy, _city.Roads, trips,
                _city.NextTripId, couriers, _city.Routes, _city.DeliveryLines, _city.NextLineId, _city.NextQueuedOrder, null,
                _city.OwnedDecorations, null, _city.PlacedDecorations, _city.TownName,
                new SurveyState(_city.Survey.Discovered, _city.Survey.Queue, _city.Survey.WorkDone));
        }
    }
}
