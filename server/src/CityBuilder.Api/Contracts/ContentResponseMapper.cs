using CityBuilder.Simulation.Content;

namespace CityBuilder.Api.Contracts;

/// <summary>
/// Maps the validated <see cref="GameContent"/> to the <see cref="ContentResponse"/> of <c>GET /api/v1/content</c>. It only renames and
/// reshapes: every number comes from the content, and the lists keep the engine's order (eras by number, the rest by id in ordinal order),
/// so the same content always gives the same response text. The wire names of the closed sets (building kinds, effect types, sites, terrain letters) are written
/// here on purpose, so renaming an engine enum member can't change the contract unnoticed.
/// </summary>
public static class ContentResponseMapper
{
    /// <summary>Maps the content to its response.</summary>
    /// <param name="content">The game content the server runs on.</param>
    /// <param name="timeScale">The server's time scale, <c>rules.timeScale</c>; 1 outside Development.</param>
    /// <returns>The response.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="content"/> is null.</exception>
    /// <exception cref="InvalidOperationException">The content holds a building kind or an effect type this mapper doesn't know (an engine
    /// change that forgot the contract).</exception>
    public static ContentResponse ToResponse(GameContent content, int timeScale)
    {
        ArgumentNullException.ThrowIfNull(content);

        return new ContentResponse(
            content.ContentVersion,
            ToRules(content.Rules, timeScale),
            new ContentStartingCity(content.StartingCity.Era, content.StartingCity.Purse),
            content.Eras.Select(era => new ContentEra(era.Number, era.Id.Value, era.Name)).ToArray(),
            content.Items.Select(item => new ContentItem(item.Id.Value, item.Name, item.Era, item.IsCurrency, item.IsTradable)).ToArray(),
            content.Buildings.Select(ToBuilding).ToArray(),
            content.Research.Select(ToResearch).ToArray(),
            content.RoadLevels.Select(level => new ContentRoadLevel(level.Level, level.Name, level.TileMillis, ToAmounts(level.Cost))).ToArray(),
            content.AmountPresets.Select(preset => new ContentAmountPreset(preset.Id.Value, preset.Name, preset.Percent)).ToArray(),
            content.Map is null ? null : ToMap(content.Map),
            content.Bridge is null ? null : new ContentBridge(content.Bridge.Name, content.Bridge.TileMillis, ToAmounts(content.Bridge.Cost)),
            content.Decorations.Select(decoration => new ContentDecoration(decoration.Id.Value, decoration.Name)).ToArray(),
            content.Chapters.Select(chapter => new ContentChapter(
                chapter.Number,
                chapter.Name,
                chapter.Goals.Select(goal => new ContentGoal(
                    goal.Id.Value, goal.Advisor, ToCondition(goal.Condition), goal.Coins, goal.Decoration?.Value)).ToArray())).ToArray(),
            content.Orders is null ? null : ToOrders(content.Orders),
            content.TownName is null
                ? null
                : new ContentTownName(content.TownName.MinLength, content.TownName.MaxLength, content.TownName.Deny.ToArray(), content.TownName.DefaultName));
    }

    /// <summary>The merchant orders in their content-file form (M1-05): lists in the content's order, item maps by item id.</summary>
    /// <param name="orders">The content's orders.</param>
    /// <returns>The <c>orders</c> object.</returns>
    private static ContentOrders ToOrders(OrdersDefinition orders) =>
        new(
            orders.Building.Value,
            orders.Slots,
            orders.DaySeconds,
            orders.DayStartSecond,
            orders.ShapeBudget,
            orders.SmallOrderSharePermille,
            orders.StorageReserve,
            ToAmounts(orders.Prices),
            orders.Merchants.Select(merchant => new ContentMerchant(merchant.Id.Value, merchant.Name, merchant.Items.Select(item => item.Value).ToArray())).ToArray(),
            orders.Mixer.Value,
            orders.Tiers.Select(tier => new ContentOrderTier(
                tier.FromChapter,
                tier.Merchants.Select(merchant => merchant.Value).ToArray(),
                ToRange(tier.Kinds),
                new SortedDictionary<string, ContentRange>(
                    tier.Amounts.ToDictionary(amount => amount.Item.Value, amount => ToRange(amount.Range), StringComparer.Ordinal), StringComparer.Ordinal),
                ToRange(tier.MarkupPermille),
                tier.RefillSeconds)).ToArray(),
            new ContentCaravan(
                orders.Caravan.Merchant.Value,
                ToRange(orders.Caravan.Kinds),
                orders.Caravan.AmountFactor,
                orders.Caravan.MarkupPermille,
                orders.Caravan.DecorationEvery,
                orders.Caravan.Decorations.Select(decoration => decoration.Value).ToArray()));

    /// <summary>A range in its content-file form.</summary>
    /// <param name="range">The range.</param>
    /// <returns>The <c>{ min, max }</c> object.</returns>
    private static ContentRange ToRange(ValueRange range) => new(range.Min, range.Max);

    /// <summary>
    /// A goal's condition in its content-file form (M1-04): the kind's wire name and only the fields the kind uses, so the client's factory
    /// reads it back as the server did.
    /// </summary>
    /// <param name="condition">The condition.</param>
    /// <returns>The wire condition.</returns>
    /// <exception cref="InvalidOperationException">A kind this mapper doesn't know (an engine change forgot the contract).</exception>
    private static ContentGoalCondition ToCondition(GoalCondition condition) => condition.Kind switch
    {
        GoalConditionKind.TownNamed => new("townNamed", null, null, null, null, null, null),
        GoalConditionKind.BuildingCount => new("buildingCount", condition.Building?.Value, condition.MinLevel, condition.Count, null, null, null),
        GoalConditionKind.Produced => new("produced", null, null, condition.Count, condition.Item!.Value.Value, null, null, Scope: ScopeText(condition.Scope, GoalCounterScope.Chapter)),
        GoalConditionKind.ResearchDone => new("researchDone", null, null, null, null, condition.Research!.Value.Value, null),
        GoalConditionKind.RoadTiles => new("roadTiles", null, null, condition.Count, null, null, condition.Bridges ? "bridge" : "road"),
        GoalConditionKind.RoutesSet => new("routesSet", null, null, condition.Count, null, null, null),
        GoalConditionKind.OrdersFulfilled => new("ordersFulfilled", null, null, condition.Count, null, null, null, Scope: ScopeText(condition.Scope)),
        GoalConditionKind.CaravansFulfilled => new("caravansFulfilled", null, null, condition.Count, null, null, null),
        GoalConditionKind.EveryTypeAtLevel => new("everyTypeAtLevel", null, condition.MinLevel, null, null, null, null),
        GoalConditionKind.SuppliesDelivered => new("suppliesDelivered", null, null, condition.Count, condition.Item!.Value.Value, null, null),
        GoalConditionKind.UpkeepConsumed => new("upkeepConsumed", null, null, condition.Count, condition.Item!.Value.Value, null, null,
            Scope: ScopeText(condition.Scope)),
        GoalConditionKind.TilesDiscovered => new("tilesDiscovered", null, null, condition.Count, null, null, null,
            Area: condition.Area?.ToString(), Scope: ScopeText(condition.Scope)),
        _ => throw new InvalidOperationException($"Goal condition kind {condition.Kind} has no wire shape; add it to the contract."),
    };

    /// <summary>Writes the wire name for a non-default counter window.</summary>
    private static string? ScopeText(GoalCounterScope scope, GoalCounterScope defaultScope = GoalCounterScope.City) =>
        scope == defaultScope ? null : scope switch
        {
            GoalCounterScope.Chapter => "chapter",
            GoalCounterScope.City => "city",
            GoalCounterScope.Charter => "charter",
            _ => throw new InvalidOperationException($"Unknown goal counter scope {scope}."),
        };

    /// <summary>Maps the rules, adding the server's time scale.</summary>
    /// <param name="rules">The content's rules.</param>
    /// <param name="timeScale">The server's time scale.</param>
    /// <returns>The <c>rules</c> object.</returns>
    private static ContentRules ToRules(GameRules rules, int timeScale) => new(
        rules.GridWidth,
        rules.GridHeight,
        rules.BuilderSlots,
        rules.BuilderQueueLength,
        rules.ResearchSlots,
        rules.MinCycleSeconds,
        rules.MaxLaborReductionPermille,
        rules.GroundTileMillis,
        rules.CrossingSpeedPermille,
        rules.MinWalkSeconds,
        rules.MaxWalkBonusPermille,
        rules.TripCarryLimit,
        rules.MaxRouteStops,
        rules.MaxStopActions,
        rules.MaxDeliveryLines,
        rules.RouteBuilding?.Value,
        rules.DemolishRefundPermille,
        rules.CancelResearchRefundPermille,
        timeScale,
        rules.BuildingTilesUseRoadSpeed,
        rules.ResearchBaselineWorkers);

    /// <summary>Maps a building type with its levels.</summary>
    /// <param name="building">The building type.</param>
    /// <returns>Its response object.</returns>
    private static ContentBuilding ToBuilding(BuildingDefinition building) => new(
        building.Id.Value,
        building.Name,
        building.Kind switch
        {
            BuildingKind.House => "House",
            BuildingKind.Producer => "Producer",
            BuildingKind.Warehouse => "Warehouse",
            BuildingKind.CourierStation => "CourierStation",
            BuildingKind.Science => "Science",
            BuildingKind.SurveyStation => "SurveyStation",
            _ => throw new InvalidOperationException($"Building kind {building.Kind} has no wire name; add it to the contract."),
        },
        building.Era,
        building.IsAvailableAtStart,
        building.UnlockedByResearch?.Value,
        building.MaxPerCity,
        ToAmounts(building.Cost),
        building.BuildSeconds,
        building.BaseMaxLevel,
        building.Site switch
        {
            BuildingSite.Any => null,
            BuildingSite.NearForest => "nearForest",
            BuildingSite.NearRock => "nearRock",
            BuildingSite.FertileSoil => "fertileSoil",
            _ => throw new InvalidOperationException($"Building site {building.Site} has no wire name; add it to the contract."),
        },
        building.Demolishable,
        building.Levels.Select(ToLevel).ToArray());

    /// <summary>Maps the map back to the content file's rows: one terrain letter and one area letter per tile, row by row from y = 0.</summary>
    /// <param name="map">The map.</param>
    /// <returns>Its response object.</returns>
    private static ContentMap ToMap(MapDefinition map)
    {
        var tiles = new string[map.Height];
        var areas = new string[map.Height];
        for (int y = 0; y < map.Height; y++)
        {
            var terrainRow = new char[map.Width];
            var areaRow = new char[map.Width];
            for (int x = 0; x < map.Width; x++)
            {
                terrainRow[x] = TerrainLetter(map.TerrainAt(x, y));
                areaRow[x] = map.AreaAt(x, y);
            }

            tiles[y] = new string(terrainRow);
            areas[y] = new string(areaRow);
        }

        return new ContentMap(map.Id, map.StartArea.ToString(), map.RoughTileMillis, tiles, areas, map.Survey is SurveyDefinition survey
            ? new CityBuilder.Simulation.Content.Data.SurveyData
            {
                MinimumWorkers = survey.MinimumWorkers,
                TileWork = survey.TileWork,
                QueueLimits = survey.QueueLimits.ToList(),
                SurveyableRows = survey.SurveyableRows,
            }
            : null);
    }

    /// <summary>The letter of a terrain in <c>map.tiles</c>, as the content file spells it.</summary>
    /// <param name="terrain">The terrain.</param>
    /// <returns><c>.</c>, <c>F</c>, <c>R</c>, <c>S</c> or <c>W</c>.</returns>
    /// <exception cref="InvalidOperationException">The terrain has no letter (an engine change that forgot the contract).</exception>
    private static char TerrainLetter(Terrain terrain) => terrain switch
    {
        Terrain.Grass => '.',
        Terrain.Forest => 'F',
        Terrain.Rock => 'R',
        Terrain.Soil => 'S',
        Terrain.Water => 'W',
        _ => throw new InvalidOperationException($"Terrain {terrain} has no letter; add it to the contract."),
    };

    /// <summary>
    /// Maps one level; level 1 has no upgrade, so its upgrade cost and time are null rather than an empty cost and 0 seconds. A level without a
    /// store has a null <c>storage</c>, and only a courier station's level has a carry limit and stamina (the content's 0 elsewhere).
    /// </summary>
    /// <param name="level">The level.</param>
    /// <returns>Its response object.</returns>
    private static ContentBuildingLevel ToLevel(BuildingLevelDefinition level) => new(
        level.Level,
        level.MaxWorkers,
        level.WorkersProvided,
        level.Recipe is null
            ? null
            : new ContentRecipe(ToAmounts(level.Recipe.Inputs), ToAmounts(level.Recipe.Outputs), level.Recipe.Labor),
        level.Storage.Count == 0 ? null : ToAmounts(level.Storage),
        level.CarryLimit == 0 ? null : level.CarryLimit,
        level.StaminaSeconds == 0 ? null : level.StaminaSeconds,
        level.Level == 1 ? null : ToAmounts(level.UpgradeCost),
        level.Level == 1 ? null : level.UpgradeSeconds);

    /// <summary>Maps a research node.</summary>
    /// <param name="research">The node.</param>
    /// <returns>Its response object.</returns>
    private static ContentResearch ToResearch(ResearchDefinition research) => new(
        research.Id.Value,
        research.Name,
        research.Era,
        ToAmounts(research.Cost),
        research.DurationSeconds,
        research.Prerequisites.Select(prerequisite => prerequisite.Value).ToArray(),
        research.Effects.Select(ToEffect).ToArray());

    /// <summary>Maps one effect to the flat shape: its type name and the fields that type uses.</summary>
    /// <param name="effect">The effect.</param>
    /// <returns>Its response object.</returns>
    private static ContentResearchEffect ToEffect(ResearchEffect effect) => effect switch
    {
        UnlockBuildingEffect unlock => new ContentResearchEffect("unlockBuilding", unlock.Building.Value, null, null, null, null, null),
        LaborReductionEffect labor => new ContentResearchEffect("laborReduction", labor.Building.Value, null, labor.Permille, null, null, null),
        StorageCapBonusEffect bonus => new ContentResearchEffect("storageCapBonus", null, bonus.Item.Value, null, bonus.Amount, null, null),
        UnlockAmountModeEffect mode => new ContentResearchEffect("unlockAmountMode", null, null, null, null, ModeText(mode.Mode), null),
        WalkSpeedBonusEffect walk => new ContentResearchEffect("walkSpeedBonus", null, null, walk.Permille, null, null, null),
        MaxLevelBonusEffect levels => new ContentResearchEffect("maxLevelBonus", levels.Building.Value, null, null, levels.Amount, null, null),
        BuilderSlotBonusEffect slots => new ContentResearchEffect("builderSlotBonus", null, null, null, slots.Amount, null, null),
        ConstructionCrewLimitBonusEffect crews => new ContentResearchEffect("constructionCrewLimitBonus", null, null, null, crews.Amount, null, null),
        GrantCharterEffect => new ContentResearchEffect("grantCharter", null, null, null, null, null, null),
        OpenLandEffect land => new ContentResearchEffect("openLand", null, null, null, null, null, land.Area.ToString()),
        UnlockBridgeEffect => new ContentResearchEffect("unlockBridge", null, null, null, null, null, null),
        _ => throw new InvalidOperationException($"Effect type {effect.GetType().Name} has no wire shape; add it to the contract."),
    };

    /// <summary>The wire name of an amount mode, as the content file and the API spell it (<c>05</c> → Amounts).</summary>
    /// <param name="mode">The mode.</param>
    /// <returns><c>percent</c> or <c>exact</c>.</returns>
    /// <exception cref="InvalidOperationException">The mode has no wire name (an engine change that forgot the contract).</exception>
    private static string ModeText(AmountMode mode) => mode switch
    {
        AmountMode.Percent => "percent",
        AmountMode.Exact => "exact",
        _ => throw new InvalidOperationException($"Amount mode {mode} has no wire name; add it to the contract."),
    };

    /// <summary>Maps an item map to a JSON object: item id to quantity, in ordinal id order whatever the order of the lines.</summary>
    /// <param name="lines">The lines of a cost, recipe side or cap map.</param>
    /// <returns>The map, sorted by item id.</returns>
    private static SortedDictionary<string, long> ToAmounts(IReadOnlyList<ItemQuantity> lines)
    {
        var amounts = new SortedDictionary<string, long>(StringComparer.Ordinal);
        foreach (ItemQuantity line in lines)
        {
            amounts.Add(line.Item.Value, line.Quantity);
        }

        return amounts;
    }
}
