#nullable enable
using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Rules
{
    /// <summary>
    /// The player's mutations of a city (<c>core-instructions/04-simulation-model.md</c>, section 8). Each runs at the city's clock, after the
    /// caller has settled the city to now; the caller then runs a zero-length advance (<see cref="Settlement.Simulator.Advance"/> with 0), so
    /// the returned state is canonical. Each checks in the order of section 8 and returns the first failure; a rejected mutation changes nothing.
    /// An applied one names the coins it paid and the inputs it refunded (<see cref="MutationResult.Spent"/>, <see cref="MutationResult.Refunded"/>).
    /// Only coins are paid at once; the goods of a cost become the project's needs, delivered by walkers (<c>04</c> section 16, CR-0008 D1).
    /// </summary>
    public static class CityRules
    {
        /// <summary>
        /// Changes the founding Hall to its permanent form without spending goods, moving it or changing its level. The player can choose it
        /// once after the Charter and after any outstanding Hall upgrade finishes.
        /// </summary>
        public static MutationResult TransformTownHall(CityState city, GameContent content)
        {
            if (city is null || content is null)
            {
                throw new ArgumentNullException(city is null ? nameof(city) : nameof(content));
            }

            if (content.Founding is not FoundingDefinition founding || !city.CharteredAt.HasValue
                || CityQueries.CompletedFoundingHall(city, founding) is not Building hall)
            {
                return MutationResult.Rejected(MutationErrorCode.TownHallTransformationUnavailable);
            }

            if (city.TownHallTransformed)
            {
                return MutationResult.Rejected(MutationErrorCode.TownHallAlreadyTransformed);
            }

            if (hall.Phase == BuildingPhase.Upgrading || hall.HasUpgradeWaiting || hall.HasUpgradeQueued)
            {
                return MutationResult.Rejected(MutationErrorCode.BuildingBusy);
            }

            city.TransformTownHall();
            return MutationResult.Ok;
        }

        /// <summary>
        /// Places a building: pays the coins of the type's cost and starts construction on the tile: from the clock for the type's build
        /// seconds when the cost has no goods, otherwise as a construction site that waits for them (<c>04</c> section 16). The building gets
        /// the next id, level 1, no workers and an empty store. Placing never needs workers. With every builder busy and room in the builder queue
        /// (CR-0013) it pays the same coins and places a queued construction instead, which starts when a builder frees up (<see cref="Settlement.Simulator"/>).
        /// In a crew catalog the site starts without a timer or crew and takes no builder slot.
        /// </summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="typeId">The building type.</param>
        /// <param name="x">The tile column.</param>
        /// <param name="y">The tile row.</param>
        /// <returns>
        /// Ok, or the first failed check: <see cref="MutationErrorCode.UnknownBuildingType"/>, <see cref="MutationErrorCode.BuildingLocked"/>
        /// (a later era, missing research, or a type other than the hall before founding completes), <see cref="MutationErrorCode.OutOfBounds"/>,
        /// the map's rules (M1-03: <see cref="MutationErrorCode.TerrainBlocked"/>, the site's <c>Needs…</c>, <see cref="MutationErrorCode.LandClosed"/>),
        /// <see cref="MutationErrorCode.TileOccupied"/> (a building, road, or decoration), <see cref="MutationErrorCode.BuildingLimit"/>
        /// (the type's <c>maxPerCity</c> or the finished hall's cottage limit), <see cref="MutationErrorCode.NoFreeBuilder"/> (every builder busy and
        /// the queue full), <see cref="MutationErrorCode.InsufficientResource"/> (the cost's coins).
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> or <paramref name="content"/> is null.</exception>
        public static MutationResult PlaceBuilding(CityState city, GameContent content, BuildingTypeId typeId, int x, int y)
        {
            RequireArguments(city, content);
            // The checks run in the order of 04 section 8, and the first failure is the answer: the order decides which error a request with several
            // problems gets, and a rejection changes nothing.
            if (!content.TryGetBuilding(typeId, out BuildingDefinition? definition))
            {
                return MutationResult.Rejected(MutationErrorCode.UnknownBuildingType);
            }

            if (!CityQueries.IsUnlocked(city, content, typeId)
                || (content.Founding is FoundingDefinition founding && typeId != founding.Hall && CityQueries.IsFoundingPending(city, content)))
            {
                return MutationResult.Rejected(MutationErrorCode.BuildingLocked);
            }

            if (x < 0 || y < 0 || x >= content.Rules.GridWidth || y >= content.Rules.GridHeight)
            {
                return MutationResult.Rejected(MutationErrorCode.OutOfBounds);
            }

            MutationErrorCode? siteError = CityQueries.SiteError(content, definition, x, y);
            if (siteError.HasValue)
            {
                return MutationResult.Rejected(siteError.Value);
            }

            if (!CityQueries.IsLandOpen(city, content, x, y))
            {
                return MutationResult.Rejected(MutationErrorCode.LandClosed);
            }

            if (IsTileTaken(city, x, y))
            {
                return MutationResult.Rejected(MutationErrorCode.TileOccupied);
            }

            if (AtBuildingLimit(city, content, definition))
            {
                return MutationResult.Rejected(MutationErrorCode.BuildingLimit);
            }

            bool queue = content.ConstructionCrews is null && !HasFreeBuilder(city, content);
            if (queue && !HasQueueRoom(city, content))
            {
                return MutationResult.Rejected(MutationErrorCode.NoFreeBuilder);
            }

            long coins = Costs.CoinsOf(content, definition.Cost);
            if (city.Purse < coins)
            {
                return MutationResult.Rejected(MutationErrorCode.InsufficientResource);
            }

            city.PayFromPurse(coins);
            IReadOnlyList<ItemQuantity> goods = Costs.GoodsOf(content, definition.Cost);
            if (content.ConstructionCrews is ConstructionCrewDefinition crews)
            {
                city.AddCrewConstruction(typeId, x, y, checked(definition.BuildSeconds * crews.WorkUnitsPerWorkerSecond), goods);
            }
            else if (queue)
            {
                city.AddQueuedConstruction(typeId, x, y);
            }
            else if (goods.Count == 0)
            {
                city.AddBuilding(typeId, x, y, checked(city.Clock + definition.BuildSeconds));
            }
            else
            {
                city.AddConstructionSite(typeId, x, y, goods);
            }

            return MutationResult.Applied(Costs.AsSpent(content, coins));
        }

        /// <summary>
        /// Orders the upgrade of a building to the next level: pays the coins of the next level's upgrade cost and takes a builder slot. Without
        /// goods in the cost the upgrade starts at once: a running cycle (frozen or not) ends without output, its inputs come back into the
        /// building's store (they fit: they were reserved, M0-C-3), and the upgrade runs from the clock for the next level's upgrade seconds. With goods the
        /// building keeps working with an upgrade waiting for them, which starts the same way when the last one arrives (CR-0008 D12). The
        /// workers stay assigned and do nothing while it upgrades. With every builder busy and room in the builder queue (CR-0013) it pays the
        /// same coins and queues the upgrade instead: the building keeps working, and the upgrade starts (or waits for its goods) when a builder
        /// frees up. With crew rules the upgrade bypasses the builder queue and waits for both goods and crew before interrupting work.
        /// </summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="buildingId">The building's id in the city.</param>
        /// <returns>
        /// Ok, or the first failed check: <see cref="MutationErrorCode.BuildingNotFound"/>, <see cref="MutationErrorCode.BuildingBusy"/>
        /// (constructing, queued, upgrading, or an upgrade already waiting for goods or queued), <see cref="MutationErrorCode.MaxLevel"/>,
        /// <see cref="MutationErrorCode.NoFreeBuilder"/> (every builder busy and the queue full), <see cref="MutationErrorCode.InsufficientResource"/> (the upgrade cost's coins).
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> or <paramref name="content"/> is null.</exception>
        public static MutationResult UpgradeBuilding(CityState city, GameContent content, int buildingId)
        {
            RequireArguments(city, content);
            if (!city.TryGetBuilding(buildingId, out Building? building))
            {
                return MutationResult.Rejected(MutationErrorCode.BuildingNotFound);
            }

            if ((building.Phase != BuildingPhase.Idle && building.Phase != BuildingPhase.Producing) || building.HasUpgradeWaiting || building.HasUpgradeQueued)
            {
                return MutationResult.Rejected(MutationErrorCode.BuildingBusy);
            }

            if (building.Level >= CityQueries.MaxLevel(city, content, building.TypeId))
            {
                return MutationResult.Rejected(MutationErrorCode.MaxLevel);
            }

            bool queue = content.ConstructionCrews is null && !HasFreeBuilder(city, content);
            if (queue && !HasQueueRoom(city, content))
            {
                return MutationResult.Rejected(MutationErrorCode.NoFreeBuilder);
            }

            BuildingLevelDefinition nextLevel = CityQueries.DefinitionOf(content, building.TypeId).GetLevel(building.Level + 1);
            long coins = Costs.CoinsOf(content, nextLevel.UpgradeCost);
            if (city.Purse < coins)
            {
                return MutationResult.Rejected(MutationErrorCode.InsufficientResource);
            }

            city.PayFromPurse(coins);
            IReadOnlyList<ItemQuantity> goods = Costs.GoodsOf(content, nextLevel.UpgradeCost);
            IReadOnlyList<ItemQuantity>? refunded = null;
            if (content.ConstructionCrews is ConstructionCrewDefinition crews)
            {
                building.WaitForUpgrade(goods, checked(nextLevel.UpgradeSeconds * crews.WorkUnitsPerWorkerSecond));
            }
            else if (queue)
            {
                building.QueueUpgrade(city.TakeQueuedOrder());
            }
            else if (goods.Count == 0)
            {
                refunded = ProjectRules.TryStartUpgrade(city, content, building, city.Clock);
            }
            else
            {
                building.WaitForUpgrade(goods);
            }

            return MutationResult.Applied(Costs.AsSpent(content, coins), refunded);
        }

        /// <summary>Supplies a waiting upgrade with eligible goods from the building's own store.</summary>
        public static MutationResult SupplyUpgradeFromLocalStock(CityState city, GameContent content, int buildingId)
        {
            RequireArguments(city, content);
            if (!city.TryGetBuilding(buildingId, out Building? building))
            {
                return MutationResult.Rejected(MutationErrorCode.BuildingNotFound);
            }

            if (!CityQueries.CanSupplyUpgradeFromLocalStock(building))
            {
                return MutationResult.Ok;
            }

            var spent = new List<ItemQuantity>();
            foreach (KeyValuePair<ItemId, long> need in building.Needs)
            {
                long quantity = Math.Min(need.Value, building.GetStock(need.Key));
                if (quantity > 0)
                {
                    spent.Add(new ItemQuantity(need.Key, quantity));
                }
            }

            foreach (ItemQuantity contribution in spent)
            {
                building.TakeFromStore(contribution.Item, contribution.Quantity);
                building.FillNeed(contribution.Item, contribution.Quantity);
            }

            IReadOnlyList<ItemQuantity>? refunded = ProjectRules.TryStartUpgrade(city, content, building, city.Clock);
            return MutationResult.Applied(spent.AsReadOnly(), refunded);
        }

        /// <summary>
        /// Sets a building's absolute worker count. On a running cycle or research, the progress so far is kept: the labor
        /// done with the old count is taken off, a new labor segment starts at the clock, and the cycle ends after
        /// <c>CeilDiv(laborRemaining, workers)</c> seconds, or is frozen (no end) with 0 workers (<c>04</c> section 3). On an idle or upgrading
        /// producer only the count changes. On a courier station each new worker is a courier at the station and each removed one the highest
        /// slot's courier, whose load goes back (<c>04</c> section 19, <see cref="CourierRules"/>).
        /// </summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="buildingId">The building's id in the city.</param>
        /// <param name="workers">The new worker count.</param>
        /// <returns>
        /// Ok, or the first failed check: <see cref="MutationErrorCode.BuildingNotFound"/>, <see cref="MutationErrorCode.InvalidArgument"/> (neither
        /// a building with worker slots), <see cref="MutationErrorCode.BuildingBusy"/> (constructing or queued), <see cref="MutationErrorCode.WorkerLimit"/>
        /// (outside the level's limits or below an opted-in survey minimum for a nonzero crew), <see cref="MutationErrorCode.InsufficientWorkers"/>
        /// (the increase exceeds the free workers), or <see cref="MutationErrorCode.CourierBusy"/> (the returned loads do not fit).
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> or <paramref name="content"/> is null.</exception>
        public static MutationResult AssignWorkers(CityState city, GameContent content, int buildingId, int workers) =>
            TransferWorkers(city, content, new[] { (buildingId, workers) });

        /// <summary>
        /// Sets the final worker counts on distinct buildings at the settled city clock. Checks every target, the net change
        /// against free residents, and all required courier load returns before applying any assignment (<c>04</c> sections 3 and 8).
        /// </summary>
        public static MutationResult TransferWorkers(CityState city, GameContent content, IReadOnlyList<(int BuildingId, int Workers)> assignments) =>
            TransferWorkers(city, content, assignments, Array.Empty<(int BuildingId, int Workers)>());

        /// <summary>Sets the final crew size of one construction project at the settled clock.</summary>
        public static MutationResult AssignConstructionWorkers(CityState city, GameContent content, int buildingId, int workers) =>
            TransferWorkers(city, content, Array.Empty<(int BuildingId, int Workers)>(), new[] { (buildingId, workers) });

        /// <summary>Transfers building staff and construction crews together from the shared workforce.</summary>
        public static MutationResult TransferWorkers(CityState city, GameContent content,
            IReadOnlyList<(int BuildingId, int Workers)> assignments, IReadOnlyList<(int BuildingId, int Workers)> crews)
        {
            RequireArguments(city, content);
            if (assignments is null)
            {
                throw new ArgumentNullException(nameof(assignments));
            }

            if (crews is null)
            {
                throw new ArgumentNullException(nameof(crews));
            }

            return WorkforceRules.Transfer(city, content, assignments, crews);
        }

        /// <summary>
        /// Pauses or resumes a producer or a courier station (<c>04</c> sections 4, 6, 8 and 19, CR-0008 D23 and D24). Only the flag changes: a
        /// running cycle finishes and a paused producer starts no new one; a paused station's couriers finish the stop they walk to and go home,
        /// keeping their routes and lines; a resumed one leaves again in the request's zero-length advance. Setting the value it already has is
        /// Ok and changes nothing. Allowed while upgrading (the flag stays through it), not while constructing.
        /// </summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="buildingId">The building's id in the city.</param>
        /// <param name="paused">True to pause, false to resume.</param>
        /// <returns>
        /// Ok, or the first failed check: <see cref="MutationErrorCode.BuildingNotFound"/>, <see cref="MutationErrorCode.InvalidArgument"/> (neither
        /// a producer nor a courier station), <see cref="MutationErrorCode.BuildingBusy"/> (constructing or queued).
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> or <paramref name="content"/> is null.</exception>
        public static MutationResult SetPaused(CityState city, GameContent content, int buildingId, bool paused)
        {
            RequireArguments(city, content);
            if (!city.TryGetBuilding(buildingId, out Building? building))
            {
                return MutationResult.Rejected(MutationErrorCode.BuildingNotFound);
            }

            BuildingKind kind = CityQueries.DefinitionOf(content, building.TypeId).Kind;
            if (kind != BuildingKind.Producer && kind != BuildingKind.CourierStation && kind != BuildingKind.SurveyStation)
            {
                return MutationResult.Rejected(MutationErrorCode.InvalidArgument);
            }

            if (!building.IsBuilt)
            {
                return MutationResult.Rejected(MutationErrorCode.BuildingBusy);
            }

            building.SetPaused(paused);
            return MutationResult.Ok;
        }

        /// <summary>Sets whether a finished Trading Post waits for full input stock before starting an ordinary sale.</summary>
        public static MutationResult SetStockpile(CityState city, GameContent content, int buildingId, bool stockpile)
        {
            RequireArguments(city, content);
            if (!city.TryGetBuilding(buildingId, out Building? building))
            {
                return MutationResult.Rejected(MutationErrorCode.BuildingNotFound);
            }

            if (content.Orders?.Building != building.TypeId)
            {
                return MutationResult.Rejected(MutationErrorCode.InvalidArgument);
            }

            if (!building.IsBuilt)
            {
                return MutationResult.Rejected(MutationErrorCode.BuildingBusy);
            }

            building.SetStockpile(stockpile);
            return MutationResult.Ok;
        }

        /// <summary>
        /// Funds a node at the science building. An empty working slot takes the node immediately. If preparation is enabled, a second funded
        /// node can receive goods while the active one occupies that slot. Work needs goods, and effects apply at completion (<c>04</c> sections 5 and 16).
        /// </summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="researchId">The research node.</param>
        /// <returns>
        /// Ok, or the first failed check: <see cref="MutationErrorCode.UnknownResearch"/>, <see cref="MutationErrorCode.ResearchCompleted"/>,
        /// <see cref="MutationErrorCode.ResearchInProgress"/>, <see cref="MutationErrorCode.ResearchLocked"/> (a prerequisite is missing, or the
        /// node is not of the city's era), <see cref="MutationErrorCode.NoScienceBuilding"/> (no completed science building),
        /// <see cref="MutationErrorCode.InsufficientResource"/> (the cost's coins).
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> or <paramref name="content"/> is null.</exception>
        public static MutationResult StartResearch(CityState city, GameContent content, ResearchId researchId)
        {
            RequireArguments(city, content);
            if (!content.TryGetResearch(researchId, out ResearchDefinition? node))
            {
                return MutationResult.Rejected(MutationErrorCode.UnknownResearch);
            }

            if (city.HasCompletedResearch(researchId))
            {
                return MutationResult.Rejected(MutationErrorCode.ResearchCompleted);
            }

            ResearchId? activeId = city.ActiveResearch?.Id;
            if (activeId.HasValue && (!content.Rules.AllowPreparedResearch || activeId == researchId || city.PreparedResearch is not null))
            {
                return MutationResult.Rejected(MutationErrorCode.ResearchInProgress);
            }

            if (node.Era != city.Era || !HasCompletedAll(city, node, activeId))
            {
                return MutationResult.Rejected(MutationErrorCode.ResearchLocked);
            }

            if (CityQueries.ScienceBuilding(city, content) is not { } science)
            {
                return MutationResult.Rejected(MutationErrorCode.NoScienceBuilding);
            }

            long coins = Costs.CoinsOf(content, node.Cost);
            if (city.Purse < coins)
            {
                return MutationResult.Rejected(MutationErrorCode.InsufficientResource);
            }

            city.PayFromPurse(coins);
            IReadOnlyList<ItemQuantity> goods = Costs.GoodsOf(content, node.Cost);
            if (activeId.HasValue)
            {
                city.PrepareResearch(researchId, goods);
            }
            else if (goods.Count == 0)
            {
                city.StartResearch(researchId, node.DurationSeconds, content.Rules.ResearchBaselineWorkers, science.AssignedWorkers);
            }
            else
            {
                city.StartResearchWaiting(researchId, goods);
            }

            return MutationResult.Applied(Costs.AsSpent(content, coins));
        }

        /// <summary>
        /// Demolishes a building or construction site (M1-06 and CR-0031; <c>22</c> → Ownership): the content's share of the coins paid for it comes back, the goods
        /// that go with it are lost (only when <paramref name="confirmLoss"/>), its workers are free, and nothing names it any more
        /// (<see cref="Demolition.Apply"/>). The refund is named as refunded currency; the lost goods as spent, with a running cycle's inputs
        /// refunded first, so the ledger shows every good that leaves.
        /// </summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="buildingId">The building's id in the city.</param>
        /// <param name="confirmLoss">Whether the player confirmed losing the goods (<see cref="Demolition.Preview"/>); unused when none would be lost.</param>
        /// <returns>
        /// Ok, or the first failed check: <see cref="MutationErrorCode.BuildingNotFound"/>, <see cref="MutationErrorCode.BuildingBusy"/>
        /// (upgrading, or an upgrade waiting or queued), <see cref="MutationErrorCode.NotDemolishable"/> (the Town
        /// Hall), <see cref="MutationErrorCode.InsufficientWorkers"/> (a house whose workers can't leave: fewer free workers than it gives),
        /// <see cref="MutationErrorCode.ResearchInProgress"/> (the science building while a research runs), <see cref="MutationErrorCode.CourierBusy"/>
        /// (a courier station whose couriers' loads don't all fit back), <see cref="MutationErrorCode.GoodsInside"/> (goods would be lost, not confirmed).
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> or <paramref name="content"/> is null.</exception>
        public static MutationResult DemolishBuilding(CityState city, GameContent content, int buildingId, bool confirmLoss)
        {
            RequireArguments(city, content);
            if (!city.TryGetBuilding(buildingId, out Building? building))
            {
                return MutationResult.Rejected(MutationErrorCode.BuildingNotFound);
            }

            if (building.Phase == BuildingPhase.Upgrading || building.HasUpgradeWaiting || building.HasUpgradeQueued)
            {
                return MutationResult.Rejected(MutationErrorCode.BuildingBusy);
            }

            BuildingDefinition definition = CityQueries.DefinitionOf(content, building.TypeId);
            if (!definition.Demolishable)
            {
                return MutationResult.Rejected(MutationErrorCode.NotDemolishable);
            }

            if (building.IsBuilt && definition.GetLevel(building.Level).WorkersProvided > CityQueries.FreeWorkers(city, content))
            {
                return MutationResult.Rejected(MutationErrorCode.InsufficientWorkers);
            }

            if (building.IsBuilt && definition.Kind == BuildingKind.Science
                && (city.ActiveResearch is not null || city.PreparedResearch is not null))
            {
                return MutationResult.Rejected(MutationErrorCode.ResearchInProgress);
            }

            if (definition.Kind == BuildingKind.CourierStation && !CourierRules.RemovedLoadsFitBack(city, content, building, 0))
            {
                return MutationResult.Rejected(MutationErrorCode.CourierBusy);
            }

            DemolitionPreview preview = Demolition.Preview(city, content, building);
            if (preview.Lost.Count > 0 && !confirmLoss)
            {
                return MutationResult.Rejected(MutationErrorCode.GoodsInside);
            }

            IReadOnlyList<ItemQuantity> refunded = Demolition.Apply(city, content, building, preview);
            return MutationResult.Applied(preview.Lost, refunded);
        }

        /// <summary>
        /// Moves a finished building to another free tile it may stand on, at once and for free (M1-06; <c>22</c> → Ownership): its level,
        /// store, workers, cycle, pause and projects stay. Walks under way keep their arrival; every walk started afterwards uses the new tile.
        /// </summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="buildingId">The building's id in the city.</param>
        /// <param name="x">The new tile's column.</param>
        /// <param name="y">The new tile's row.</param>
        /// <returns>
        /// Ok, or the first failed check: <see cref="MutationErrorCode.BuildingNotFound"/>, <see cref="MutationErrorCode.BuildingBusy"/>
        /// (constructing, queued or upgrading), <see cref="MutationErrorCode.OutOfBounds"/>, the map's rules as for placing
        /// (<see cref="MutationErrorCode.TerrainBlocked"/>, the site's <c>Needs…</c>, <see cref="MutationErrorCode.LandClosed"/>),
        /// <see cref="MutationErrorCode.TileOccupied"/> (a building, its own tile included, a road or a decoration).
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> or <paramref name="content"/> is null.</exception>
        public static MutationResult MoveBuilding(CityState city, GameContent content, int buildingId, int x, int y)
        {
            RequireArguments(city, content);
            if (!city.TryGetBuilding(buildingId, out Building? building))
            {
                return MutationResult.Rejected(MutationErrorCode.BuildingNotFound);
            }

            if (!building.IsBuilt || building.Phase == BuildingPhase.Upgrading)
            {
                return MutationResult.Rejected(MutationErrorCode.BuildingBusy);
            }

            if (x < 0 || y < 0 || x >= content.Rules.GridWidth || y >= content.Rules.GridHeight)
            {
                return MutationResult.Rejected(MutationErrorCode.OutOfBounds);
            }

            MutationErrorCode? siteError = CityQueries.SiteError(content, CityQueries.DefinitionOf(content, building.TypeId), x, y);
            if (siteError.HasValue)
            {
                return MutationResult.Rejected(siteError.Value);
            }

            if (!CityQueries.IsLandOpen(city, content, x, y))
            {
                return MutationResult.Rejected(MutationErrorCode.LandClosed);
            }

            if (IsTileTaken(city, x, y))
            {
                return MutationResult.Rejected(MutationErrorCode.TileOccupied);
            }

            building.MoveTo(x, y);
            return MutationResult.Ok;
        }

        /// <summary>
        /// Cancels a funded project. Cancelling an active project promotes an independent prepared one, or requires confirmation
        /// of both IDs when the prepared project needs the active one. Refunds the configured share of each project's coins, rounded
        /// down separately. Delivered goods have already been used.
        /// </summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="researchId">The funded project to cancel.</param>
        /// <param name="alsoCancelPrepared">The dependent prepared node to cancel along with the active one, when confirmed.</param>
        /// <returns>Ok, <see cref="MutationErrorCode.ResearchNotRunning"/> for mismatched IDs, or
        /// <see cref="MutationErrorCode.ResearchInProgress"/> when both projects require confirmation.</returns>
        public static MutationResult CancelResearch(CityState city, GameContent content, ResearchId researchId, ResearchId? alsoCancelPrepared = null)
        {
            RequireArguments(city, content);
            bool active = city.ActiveResearch?.Id == researchId;
            bool prepared = city.PreparedResearch?.Id == researchId;
            if ((!active && !prepared) || !content.TryGetResearch(researchId, out ResearchDefinition? node))
            {
                return MutationResult.Rejected(MutationErrorCode.ResearchNotRunning);
            }

            ResearchDefinition? dependent = active ? DependentPreparation(city, content, researchId) : null;
            if (alsoCancelPrepared.HasValue && dependent?.Id != alsoCancelPrepared)
            {
                return MutationResult.Rejected(MutationErrorCode.ResearchNotRunning);
            }

            if (dependent is not null && !alsoCancelPrepared.HasValue)
            {
                return MutationResult.Rejected(MutationErrorCode.ResearchInProgress);
            }

            long refund = checked(ResearchRefund(content, node) + (dependent is null ? 0 : ResearchRefund(content, dependent)));
            city.AddToPurse(refund);
            if (prepared || dependent is not null)
            {
                city.CancelPreparedResearch();
            }

            if (active)
            {
                city.CancelResearch();
                city.PromotePreparedResearch(content, city.Clock);
            }

            return refund > 0 ? MutationResult.Applied(Array.Empty<ItemQuantity>(), new[] { new ItemQuantity(content.Currency, refund) }) : MutationResult.Ok;
        }

        /// <summary>Finds the prepared project that would lose a prerequisite if the active project were cancelled.</summary>
        private static ResearchDefinition? DependentPreparation(CityState city, GameContent content, ResearchId activeId)
        {
            if (city.PreparedResearch is { } prepared && content.TryGetResearch(prepared.Id, out ResearchDefinition? node))
            {
                foreach (ResearchId prerequisite in node.Prerequisites)
                {
                    if (prerequisite == activeId)
                    {
                        return node;
                    }
                }
            }

            return null;
        }

        /// <summary>Computes a single project's coin refund so the configured share rounds down for each cancelled node.</summary>
        private static long ResearchRefund(GameContent content, ResearchDefinition node) =>
            IntegerMath.ApplyPermille(Costs.CoinsOf(content, node.Cost), content.Rules.CancelResearchRefundPermille);

        /// <summary>
        /// Names the town (M1-06; <c>22</c> → Ownership): keeps the name in the city and marks it named for the Chronicle's <c>townNamed</c>
        /// goal. The name must pass <see cref="TownNameRules.Check(GameContent, string)"/> (the server refuses a bad one before the lock);
        /// naming it again replaces the name. Costs nothing.
        /// </summary>
        /// <param name="city">The city.</param>
        /// <param name="content">The game content, for the town-name rules.</param>
        /// <param name="name">The new name, as given (nothing is trimmed).</param>
        /// <returns>Ok, or <see cref="MutationErrorCode.InvalidArgument"/> for a name the rules refuse.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> or <paramref name="content"/> is null.</exception>
        public static MutationResult NameTown(CityState city, GameContent content, string? name)
        {
            RequireArguments(city, content);
            if (TownNameRules.Check(content, name).HasValue)
            {
                return MutationResult.Rejected(MutationErrorCode.InvalidArgument);
            }

            city.Rename(name!);
            city.Chronicle.NameTown();
            return MutationResult.Ok;
        }

        /// <summary>Throws for a null city or content: a programmer error, unlike the business rules, which return a rejection.</summary>
        private static void RequireArguments(CityState city, GameContent content)
        {
            if (city is null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            if (content is null)
            {
                throw new ArgumentNullException(nameof(content));
            }
        }

        /// <summary>
        /// Whether a building (in any phase), a road or a placed decoration lies on the tile: one building per tile, and never on a road or a
        /// decoration (<c>04</c> section 8, placement; CR-0008, M1-06).
        /// </summary>
        private static bool IsTileTaken(CityState city, int x, int y) => CityQueries.TileAt(city, x, y) != TileContent.Ground;

        /// <summary>Checks the type limit and the completed hall's cottage limit, counting buildings in every phase.</summary>
        private static bool AtBuildingLimit(CityState city, GameContent content, BuildingDefinition definition)
        {
            int? limit = definition.MaxPerCity;
            if (content.Founding is FoundingDefinition founding && definition.Id == founding.Cottage
                && CityQueries.CompletedFoundingHall(city, founding) is Building hall)
            {
                int cottageLimit = founding.CottageLimits[hall.Level - 1];
                limit = Math.Min(limit ?? cottageLimit, cottageLimit);
            }

            return limit.HasValue && CityQueries.CountOfType(city, definition.Id) >= limit.Value;
        }

        /// <summary>Whether a builder slot is free for one more construction or upgrade (<see cref="CityQueries.BuildersBusy"/> below the content's slots).</summary>
        private static bool HasFreeBuilder(CityState city, GameContent content) => CityQueries.BuildersBusy(city) < CityQueries.BuilderSlots(city, content);

        /// <summary>Whether the builder queue has room for one more order (CR-0013): fewer queued orders than the content's queue length.</summary>
        private static bool HasQueueRoom(CityState city, GameContent content) => CityQueries.QueuedOrders(city) < content.Rules.BuilderQueueLength;

        /// <summary>Whether every prerequisite is complete or is the active project that will finish before handoff.</summary>
        private static bool HasCompletedAll(CityState city, ResearchDefinition node, ResearchId? activeId)
        {
            foreach (ResearchId prerequisite in node.Prerequisites)
            {
                if (prerequisite != activeId && !city.HasCompletedResearch(prerequisite))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
