#nullable enable
using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Settlement
{
    /// <summary>
    /// Computes what happens to a city while time passes (<c>core-instructions/04-simulation-model.md</c>, sections 2, 3, 5, 6, 7 and 11): a
    /// deterministic event simulation from the city clock to the clock plus the elapsed seconds. The server runs it to settle a city on every
    /// request; the client runs the same code for display only.
    /// </summary>
    public static class Simulator
    {
        /// <summary>
        /// Advances the city by <paramref name="elapsedSeconds"/> (<c>04</c> section 7). At the clock and at every event time up to the target,
        /// in this order: the research that is due completes, then the buildings that are due complete in ascending id order, then the trips
        /// that arrive deliver their goods in ascending trip id order (<c>04</c> sections 16 and 18), then the couriers that arrive do their
        /// stops' actions and walk on in ascending (station, slot) (section 19), then the order board opens, refills its slots and receives
        /// its caravan (section 21), then idle producers start cycles in ascending id order, each on
        /// its own store, and couriers at their stations leave for their routes; then the Chronicle completes the goals the second meets and
        /// opens the next chapter when one is done (section 20). There is no offline cap (<c>04</c> section 2): production
        /// stops on its own when stores fill or inputs run out, and couriers stop when their stamina does. Timers run for the whole window, and
        /// the clock always moves by the full elapsed time. A zero-length
        /// advance only starts the cycles that can start at the clock; the caller ends every city request with one, after its mutation if any.
        /// </summary>
        /// <param name="city">The city; it changes in place.</param>
        /// <param name="content">The game content the city was built with.</param>
        /// <param name="elapsedSeconds">The seconds to advance. 0 is a zero-length advance; a value below 0 counts as 0.</param>
        /// <param name="absentFrom">
        /// The city-clock second the player is absent from (<c>04</c> section 2), which the server derives from its own presence record; null
        /// when the player is present for the whole window (the client's display prediction always passes null). Couriers spend stamina only
        /// on walks, for the part of each walk at or after it.
        /// </param>
        /// <returns>What happened during the window.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> or <paramref name="content"/> is null.</exception>
        /// <exception cref="InvalidOperationException">
        /// A timer or a trip of the city is due before its clock, or the city names a building type the content doesn't know. Nothing has
        /// changed when something is due before the clock.
        /// </exception>
        public static SettlementReport Advance(CityState city, GameContent content, long elapsedSeconds, long? absentFrom = null)
        {
            if (city is null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            if (content is null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            long start = city.Clock;
            long elapsed = Math.Max(elapsedSeconds, 0);
            long target = checked(start + elapsed);

            // What this advance keeps up to date instead of scanning every building at every event time (04 section 12). Making it changes
            // nothing in the city. The order of the sources is the order at the same second (04 section 6): research completion, then
            // building completions by id, then trip arrivals by trip id, then courier arrivals by (station, slot), then the order board (M1-05,
            // 04 section 21: it reads the buildings finished at this second); the mailbox deliveries of 04 section 13 will go before the buildings.
            BuildingTimerQueue timers = BuildingTimerQueue.Of(city);
            var walks = new WalkTimes(city, content);
            var couriers = new CourierArrivalSource(city, content, timers, walks, absentFrom);
            var trips = new TripArrivalSource(city, timers, walks);
            SurveyTimerSource? survey = content.Map?.Survey is SurveyDefinition surveyRules && city.Survey.Queue.Count > 0
                ? new SurveyTimerSource(city, content, surveyRules) : null;
            IEventSource[] sources = survey is null
                ? new IEventSource[] { new ResearchTimerSource(), new BuildingTimerSource(timers, walks), trips, couriers, new OrderBoardSource() }
                : new IEventSource[] { survey, new ResearchTimerSource(), new BuildingTimerSource(timers, walks), trips, couriers, new OrderBoardSource() };
            long? firstDueAt = NextDueAt(sources, city);
            if (firstDueAt < start)
            {
                throw new InvalidOperationException(
                    FormattableString.Invariant($"A timer of the city is due at {firstDueAt}, before its clock {start}: the city is not valid."));
            }

            var report = new SettlementReportBuilder();
            UpkeepSettlement? upkeep = content.Upkeep is UpkeepDefinition rules ? new UpkeepSettlement(city, content, rules) : null;
            Building? science = upkeep is not null && city.ActiveResearch is not null ? CityQueries.ScienceBuilding(city, content) : null;
            int researchShortageSpeed = science is null ? IntegerMath.PermilleScale
                : CityQueries.DefinitionOf(content, science.TypeId).ShortageSpeedPermille;
            long time = start;

            // The Chronicle (04 section 20) checks everything in the first pass and afterwards only what a pass changed (ChronicleTriggers).
            ChronicleTriggers triggers = ChronicleTriggers.All;
            int produced = 0;
            int built = 0;
            int researched = 0;
            int pantryChanges = 0;
            int discoveries = city.Survey.Discovered.Count;

            // Each pass completes what is due, then starts, so the order of 04 section 6 holds at the clock too: a canonical city has nothing
            // due there, but a restored one may. Every event a source completes is gone afterwards, and every new timer ends at least 1 second
            // later (durations and labor are at least 1, content rule 1), so each pass moves on in time and the loop ends.
            while (true)
            {
                upkeep?.Accrue(time, report);
                for (int index = 0; index < sources.Length; index++)
                {
                    sources[index].CompleteDue(city, content, time, report);
                }

                bool buildingsChanged = report.BuildingChanges != built;
                if (buildingsChanged)
                {
                    upkeep?.RefreshDemand();
                }

                bool underShortage = upkeep?.HasShortage == true;
                if (upkeep is not null)
                {
                    couriers.ContinueWalks(city, time, underShortage);
                    city.ActiveResearch?.ChangeSpeed(time, underShortage ? researchShortageSpeed : IntegerMath.PermilleScale);
                    survey?.SetShortage(underShortage);
                }
                StartEligible(city, content, time, report, timers, underShortage);
                trips.StartBlocked(city, content, time);
                couriers.StartWalks(city, content, time);
                triggers |= (report.ProducedChanges != produced ? ChronicleTriggers.Produced : ChronicleTriggers.None)
                    | (buildingsChanged ? ChronicleTriggers.Buildings : ChronicleTriggers.None)
                    | (report.ResearchChanges != researched ? ChronicleTriggers.Research : ChronicleTriggers.None)
                    | (report.PantryChanges != pantryChanges ? ChronicleTriggers.Pantry : ChronicleTriggers.None)
                    | (city.Survey.Discovered.Count != discoveries ? ChronicleTriggers.Survey : ChronicleTriggers.None);
                if (triggers != ChronicleTriggers.None)
                {
                    ChronicleProgress.Update(city, content, time, report, triggers);
                    (produced, built, researched) = (report.ProducedChanges, report.BuildingChanges, report.ResearchChanges);
                    (pantryChanges, discoveries) = (report.PantryChanges, city.Survey.Discovered.Count);
                    triggers = ChronicleTriggers.None;
                }

                long? next = NextDueAt(sources, city);
                if (upkeep is not null)
                {
                    bool working = timers.Count > 0 || city.ActiveResearch?.EndsAt is not null || survey?.NextDueAt(city) is not null;
                    upkeep.StartInterval(working);
                    long? pantryEvent = upkeep.NextDueAt();
                    if (pantryEvent.HasValue && (!next.HasValue || pantryEvent < next))
                    {
                        next = pantryEvent;
                    }
                }

                if (!next.HasValue || next.Value > target)
                {
                    break;
                }

                time = next.Value;
            }

            upkeep?.Accrue(target, report);
            survey?.Accrue(city, target);
            city.AdvanceClockTo(target);
            return report.Build(elapsed);
        }

        /// <summary>
        /// First the builder queue (CR-0013, <c>04</c> section 6): while a builder is free, the queued order made first starts
        /// (<see cref="StartQueuedOrders"/>). Then held goods go back where room has appeared (<see cref="HeldLoads.PutBackWhereRoom"/>, M0-C-3). Then the start rule (<c>04</c> section 6), one pass in ascending id order: an idle producer, not paused (CR-0008 D23), with at least 1 worker, every input in its own
        /// store and room there for every output that is not the currency (<c>stock + quantity ≤</c> the effective limit; an idle building
        /// reserves nothing) takes its inputs from its store and starts a cycle with the labor of now (research reductions included). A start
        /// touches only its own store, so a start never helps or hinders another building, and one pass starts everything that can start
        /// (CR-0001's repeated passes were for the city-wide stock; decision 34 of CR-0008-T1). The pass also applies the next
        /// interval's supply rates to active projects and cycles. Any cycle with a positive rate has an entry in the timer queue.
        /// </summary>
        private static void StartEligible(
            CityState city, GameContent content, long time, SettlementReportBuilder report, BuildingTimerQueue timers, bool underShortage)
        {
            // Queued orders first: a builder freed by a completion or a research at this second takes the next order at once (CR-0013).
            StartQueuedOrders(city, content, time, report, timers);

            // Held goods next, so goods back in a store can feed a cycle that starts in this pass (M0-C-3).
            HeldLoads.PutBackWhereRoom(city, content);
            ConstructionCrewDefinition? crewRules = content.Upkeep is null ? null : content.ConstructionCrews;
            IReadOnlyList<Building> buildings = city.Buildings;
            for (int index = 0; index < buildings.Count; index++)
            {
                Building building = buildings[index];
                if (crewRules is not null && building.ConstructionUnderShortage != underShortage
                    && building.PhaseEndsAt.HasValue && building.ConstructionWorkRemaining > 0
                    && (building.Phase == BuildingPhase.Constructing || building.Phase == BuildingPhase.Upgrading))
                {
                    building.ChangeConstructionSupply(crewRules, time, underShortage);
                    // The project's crew and goods are in place and the validated shortage rate is positive.
                    timers.Set(index, building.PhaseEndsAt!.Value);
                }

                if (building.Phase == BuildingPhase.Producing)
                {
                    if (underShortage || building.CycleSpeedPermille != IntegerMath.PermilleScale)
                    {
                        int speed = underShortage ? CityQueries.DefinitionOf(content, building.TypeId).ShortageSpeedPermille
                            : IntegerMath.PermilleScale;
                        if (speed != building.CycleSpeedPermille)
                        {
                            building.ChangeCycleSpeed(speed, time);
                            if (building.PhaseEndsAt is long end)
                            {
                                timers.Set(index, end);
                            }
                            else
                            {
                                timers.Remove(index);
                            }
                        }
                    }

                    continue;
                }

                if (building.Phase != BuildingPhase.Idle || building.Paused || building.AssignedWorkers < 1)
                {
                    continue;
                }

                BuildingDefinition definition = CityQueries.DefinitionOf(content, building.TypeId);
                int startSpeed = underShortage ? definition.ShortageSpeedPermille : IntegerMath.PermilleScale;
                RecipeDefinition? recipe = definition.GetLevel(building.Level).Recipe;
                if (startSpeed == 0 || recipe is null
                    || CityQueries.TryFindStockpilingInput(city, content, building, recipe, out _)
                    || CityQueries.TryFindMissingInput(building, recipe, out _)
                    || CityQueries.TryFindFullOutput(city, content, building, recipe, out _))
                {
                    continue;
                }

                // The outputs are reserved by the Producing phase itself: reservations are derived, never stored.
                building.TakeFromStore(recipe.Inputs);
                report.AddConsumed(recipe.Inputs);
                building.StartCycle(time, CityQueries.EffectiveLabor(city, content, building.TypeId, building.Level), startSpeed);
                // The start rule requires workers and positive speed, so the new cycle has an end.
                timers.Add(index, building.PhaseEndsAt!.Value);
            }
        }

        /// <summary>
        /// Starts queued orders while a builder is free, lowest queued order first (the order they were made in, CR-0013). A construction
        /// becomes a construction site when its cost has goods, otherwise it constructs from <paramref name="time"/>; an upgrade waits for the
        /// goods of its cost, or starts (a running cycle ends and its inputs are refunded, as in <see cref="ProjectRules.TryStartUpgrade"/>). The
        /// coins were paid when the order was queued. A started timer joins the advance's queue, in place of a running cycle's.
        /// </summary>
        private static void StartQueuedOrders(CityState city, GameContent content, long time, SettlementReportBuilder report, BuildingTimerQueue timers)
        {
            int next = IndexOfFirstQueued(city.Buildings);
            if (next < 0)
            {
                return;
            }

            // The slots are counted only when something is queued: most passes of an advance have nothing to start.
            int slots = CityQueries.BuilderSlots(city, content);
            for (; next >= 0 && CityQueries.BuildersBusy(city) < slots; next = IndexOfFirstQueued(city.Buildings))
            {

                Building building = city.Buildings[next];
                if (building.Phase == BuildingPhase.Queued)
                {
                    BuildingDefinition definition = CityQueries.DefinitionOf(content, building.TypeId);
                    building.StartQueuedConstruction(Costs.GoodsOf(content, definition.Cost), time, checked(time + definition.BuildSeconds));
                }
                else
                {
                    building.LeaveUpgradeQueue();
                    IReadOnlyList<ItemQuantity> goods = Costs.GoodsOf(content, CityQueries.DefinitionOf(content, building.TypeId).GetLevel(building.Level + 1).UpgradeCost);
                    if (goods.Count > 0)
                    {
                        building.WaitForUpgrade(goods);
                    }
                    else
                    {
                        IReadOnlyList<ItemQuantity>? refunded = ProjectRules.TryStartUpgrade(city, content, building, time);
                        if (refunded is not null)
                        {
                            report.AddRefunded(refunded);
                        }
                    }
                }

                if (building.PhaseEndsAt.HasValue)
                {
                    timers.Set(next, building.PhaseEndsAt.Value);
                }
            }
        }

        /// <summary>The index of the building with the lowest queued order, or −1 when nothing is queued (CR-0013).</summary>
        private static int IndexOfFirstQueued(IReadOnlyList<Building> buildings)
        {
            int first = -1;
            for (int index = 0; index < buildings.Count; index++)
            {
                int order = buildings[index].QueuedOrder;
                if (order > 0 && (first < 0 || order < buildings[first].QueuedOrder))
                {
                    first = index;
                }
            }

            return first;
        }

        /// <summary>The earliest time any event source has something due, or null when no source has anything left.</summary>
        private static long? NextDueAt(IEventSource[] sources, CityState city)
        {
            long? next = null;
            for (int index = 0; index < sources.Length; index++)
            {
                long? dueAt = sources[index].NextDueAt(city);
                if (dueAt.HasValue && (!next.HasValue || dueAt.Value < next.Value))
                {
                    next = dueAt;
                }
            }

            return next;
        }
    }
}
