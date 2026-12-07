using CityBuilder.Simulation.Content.Data;

namespace CityBuilder.Simulation.Tests.Content;

/// <summary>
/// A small, valid content in code, new on every call, so a test can break exactly one value. Its numbers are made up for the tests and
/// are not the game's (those live in <c>server/content/*.json</c>, <c>core-instructions/24-economy-design.md</c> → Ownership of numbers).
/// It uses every feature: two eras, the currency and two goods, each building kind (a house, two producers (one locked), a warehouse, a
/// courier station, the science building), stores per level, each effect type, walking rules, two road levels and two amount presets.
/// </summary>
internal static class ContentFixture
{
    /// <summary>
    /// The valid test content, built new on every call: two eras; gold (the currency), wood and boards; a hut (3, 5, then 7 workers; level 3
    /// only after research: its base max level is 2), a lumber
    /// camp (1 wood from 40 labor, 2 then 3 workers, a store of 100 then 150 wood), a workshop locked behind carpentry (2 wood → 1 boards, 90
    /// labor, a store of 20 wood and 80 boards; it costs 40 gold and 10 wood), a depot (warehouse: 100 wood and 100 boards, then 200 each), a
    /// post (courier station: 2 then 3 couriers carrying 5 then 8, stamina 600 then 1 200 s) and a school (the science building, one per
    /// city); research carpentry → better_saws (−250 ‰ camp, −100 ‰ workshop) → warehouses (era 2, +50 wood, +40 boards), tallying (percent
    /// amounts, after carpentry), boots (walks 100 ‰ faster), tallying → guild (hut max level +1, +1 builder slot) → charter (grants the charter); walking 4 000 ms per ground tile, crossings at 250 ‰, a path (2 000 ms, 2 gold)
    /// and a paved path (1 000 ms, 6 gold); presets all (100 %) and half (50 %); trips carry 6; routes of up to 6 stops with 3 actions each;
    /// a new city starts with 100 gold.
    /// </summary>
    public static GameContentData Valid() => new()
    {
        ContentVersion = "test-1",
        Rules = new GameRulesData
        {
            GridWidth = 6,
            GridHeight = 5,
            BuilderSlots = 2,
            ResearchSlots = 1,
            MinCycleSeconds = 5,
            MaxLaborReductionPermille = 400,
            GroundTileMillis = 4000,
            CrossingSpeedPermille = 250,
            MinWalkSeconds = 2,
            MaxWalkBonusPermille = 300,
            TripCarryLimit = 6,
            MaxRouteStops = 6,
            MaxStopActions = 3,
            MaxDeliveryLines = 20,
        },
        Roads =
        [
            new RoadLevelData { Level = 1, Name = "Path", TileMillis = 2000, Cost = new() { ["gold"] = 2 } },
            new RoadLevelData { Level = 2, Name = "Paved path", TileMillis = 1000, Cost = new() { ["gold"] = 6 } },
        ],
        AmountPresets =
        [
            new AmountPresetData { Id = "all", Name = "All", Percent = 100 },
            new AmountPresetData { Id = "half", Name = "Half", Percent = 50 },
        ],
        StartingCity = new StartingCityData { Era = 1, Purse = 100 },
        Eras =
        [
            new EraData { Number = 1, Id = "first_era", Name = "First Era" },
            new EraData { Number = 2, Id = "second_era", Name = "Second Era" },
        ],
        Items =
        [
            new ItemData { Id = "gold", Name = "Gold", Era = 1, Currency = true, Tradable = false },
            new ItemData { Id = "wood", Name = "Wood", Era = 1, Currency = false, Tradable = true },
            new ItemData { Id = "boards", Name = "Boards", Era = 1, Currency = false, Tradable = true },
        ],
        Buildings =
        [
            new BuildingData
            {
                Id = "hut", Name = "Hut", Kind = "house", Era = 1, AvailableAtStart = true,
                Cost = new() { ["gold"] = 10 }, BuildSeconds = 5,
                Levels =
                [
                    new BuildingLevelData { Level = 1, WorkersProvided = 3 },
                    new BuildingLevelData { Level = 2, WorkersProvided = 5, UpgradeCost = new() { ["gold"] = 20, ["wood"] = 5 }, UpgradeSeconds = 8 },
                    new BuildingLevelData { Level = 3, WorkersProvided = 7, UpgradeCost = new() { ["gold"] = 40, ["wood"] = 10 }, UpgradeSeconds = 10 },
                ],
                BaseMaxLevel = 2,
            },
            new BuildingData
            {
                Id = "lumber_camp", Name = "Lumber Camp", Kind = "producer", Era = 1, AvailableAtStart = true,
                Cost = new() { ["gold"] = 20 }, BuildSeconds = 10,
                Levels =
                [
                    new BuildingLevelData
                    {
                        Level = 1, MaxWorkers = 2, Recipe = Recipe(inputs: null, outputs: new() { ["wood"] = 1 }, labor: 40),
                        Storage = new() { ["wood"] = 100 },
                    },
                    new BuildingLevelData
                    {
                        Level = 2, MaxWorkers = 3, Recipe = Recipe(inputs: null, outputs: new() { ["wood"] = 1 }, labor: 40),
                        Storage = new() { ["wood"] = 150 }, UpgradeCost = new() { ["gold"] = 30 }, UpgradeSeconds = 12,
                    },
                ],
            },
            new BuildingData
            {
                Id = "workshop", Name = "Workshop", Kind = "producer", Era = 1, AvailableAtStart = false,
                Cost = new() { ["gold"] = 40, ["wood"] = 10 }, BuildSeconds = 20,
                Levels =
                [
                    new BuildingLevelData
                    {
                        Level = 1, MaxWorkers = 2, Recipe = Recipe(new() { ["wood"] = 2 }, new() { ["boards"] = 1 }, 90),
                        Storage = new() { ["wood"] = 20, ["boards"] = 80 },
                    },
                ],
            },
            new BuildingData
            {
                Id = "depot", Name = "Depot", Kind = "warehouse", Era = 1, AvailableAtStart = true,
                Cost = new() { ["gold"] = 15 }, BuildSeconds = 6,
                Levels =
                [
                    new BuildingLevelData { Level = 1, Storage = new() { ["wood"] = 100, ["boards"] = 100 } },
                    new BuildingLevelData
                    {
                        Level = 2, Storage = new() { ["wood"] = 200, ["boards"] = 200 }, UpgradeCost = new() { ["gold"] = 25 }, UpgradeSeconds = 9,
                    },
                ],
            },
            new BuildingData
            {
                Id = "post", Name = "Post", Kind = "courierStation", Era = 1, AvailableAtStart = true,
                Cost = new() { ["gold"] = 25 }, BuildSeconds = 6,
                Levels =
                [
                    new BuildingLevelData { Level = 1, MaxWorkers = 2, CarryLimit = 5, StaminaSeconds = 600 },
                    new BuildingLevelData
                    {
                        Level = 2, MaxWorkers = 3, CarryLimit = 8, StaminaSeconds = 1200, UpgradeCost = new() { ["gold"] = 35, ["boards"] = 4 },
                        UpgradeSeconds = 10,
                    },
                ],
            },
            new BuildingData
            {
                Id = "school", Name = "School", Kind = "science", Era = 1, AvailableAtStart = true, MaxPerCity = 1,
                Cost = new() { ["gold"] = 30 }, BuildSeconds = 5,
                Levels = [new BuildingLevelData { Level = 1 }],
            },
        ],
        Research =
        [
            new ResearchData
            {
                Id = "carpentry", Name = "Carpentry", Era = 1, Cost = new() { ["gold"] = 50 }, DurationSeconds = 100,
                Effects = [new ResearchEffectData { Type = "unlockBuilding", Building = "workshop" }],
            },
            new ResearchData
            {
                Id = "better_saws", Name = "Better Saws", Era = 1, Cost = new() { ["gold"] = 60, ["boards"] = 5 }, DurationSeconds = 200,
                Prerequisites = ["carpentry"],
                Effects =
                [
                    new ResearchEffectData { Type = "laborReduction", Building = "lumber_camp", Permille = 250 },
                    new ResearchEffectData { Type = "laborReduction", Building = "workshop", Permille = 100 },
                ],
            },
            new ResearchData
            {
                Id = "warehouses", Name = "Warehouses", Era = 2, Cost = new() { ["gold"] = 80 }, DurationSeconds = 300,
                Prerequisites = ["better_saws"],
                Effects =
                [
                    new ResearchEffectData { Type = "storageCapBonus", Item = "wood", Amount = 50 },
                    new ResearchEffectData { Type = "storageCapBonus", Item = "boards", Amount = 40 },
                ],
            },
            new ResearchData
            {
                Id = "tallying", Name = "Tallying", Era = 1, Cost = new() { ["gold"] = 15 }, DurationSeconds = 50, Prerequisites = ["carpentry"],
                Effects = [new ResearchEffectData { Type = "unlockAmountMode", Mode = "percent" }],
            },
            new ResearchData
            {
                Id = "boots", Name = "Boots", Era = 1, Cost = new() { ["gold"] = 20, ["wood"] = 3 }, DurationSeconds = 40,
                Effects = [new ResearchEffectData { Type = "walkSpeedBonus", Permille = 100 }],
            },
            new ResearchData
            {
                Id = "guild", Name = "Guild", Era = 1, Cost = new() { ["gold"] = 20 }, DurationSeconds = 60, Prerequisites = ["tallying"],
                Effects =
                [
                    new ResearchEffectData { Type = "maxLevelBonus", Building = "hut", Amount = 1 },
                    new ResearchEffectData { Type = "builderSlotBonus", Amount = 1 },
                ],
            },
            new ResearchData
            {
                Id = "charter", Name = "Charter", Era = 1, Cost = new() { ["gold"] = 10 }, DurationSeconds = 30, Prerequisites = ["guild"],
                Effects = [new ResearchEffectData { Type = "grantCharter" }],
            },
        ],
    };

    /// <summary>
    /// The fixture's Chronicle (M1-04), three chapters with every condition kind: 1 "Start" (a hut 10 gold, 3 wood 5 gold, carpentry → the
    /// lamp), 2 "Roads" (2 path tiles 7 gold, a route, a level-2 lumber camp 20 gold), 3 "End" (the town named, an order, a caravan, every type
    /// at level 2 → the flag, 2 boards).
    /// </summary>
    public static List<ChapterData?> Chronicle() =>
    [
        new ChapterData
        {
            Number = 1, Name = "Start",
            Goals =
            [
                Goal("g_hut", "builder", new() { Kind = "buildingCount", Building = "hut", Count = 1 }, coins: 10),
                Goal("g_wood", "builder", new() { Kind = "produced", Item = "wood", Count = 3 }, coins: 5),
                Goal("g_carpentry", "scribe", new() { Kind = "researchDone", Research = "carpentry" }, decoration: "lamp"),
            ],
        },
        new ChapterData
        {
            Number = 2, Name = "Roads",
            Goals =
            [
                Goal("g_paths", "courier_master", new() { Kind = "roadTiles", Road = "road", Count = 2 }, coins: 7),
                Goal("g_route", "courier_master", new() { Kind = "routesSet", Count = 1 }),
                Goal("g_camp2", "builder", new() { Kind = "buildingCount", Building = "lumber_camp", MinLevel = 2, Count = 1 }, coins: 20),
            ],
        },
        new ChapterData
        {
            Number = 3, Name = "End",
            Goals =
            [
                Goal("g_named", "scribe", new() { Kind = "townNamed" }),
                Goal("g_all2", "builder", new() { Kind = "everyTypeAtLevel", MinLevel = 2 }, decoration: "flag"),
                Goal("g_boards", "builder", new() { Kind = "produced", Item = "boards", Count = 2 }),
            ],
        },
    ];

    /// <summary>
    /// Adds the fixture's Chronicle, its two decorations (the lamp and the flag) and the town-name rules its <c>townNamed</c> goal needs (3 to
    /// 12 characters, <c>admin</c> denied; M1-06) to <paramref name="data"/>.
    /// </summary>
    public static void AddChronicle(GameContentData data)
    {
        data.TownName = new TownNameData { MinLength = 3, MaxLength = 12, Deny = ["admin"], DefaultName = "Newford" };
        data.Decorations =
        [
            new DecorationData { Id = "lamp", Name = "Lamp" },
            new DecorationData { Id = "flag", Name = "Flag" },
        ];
        data.Chapters = Chronicle();
    }

    /// <summary>The valid fixture with its Chronicle (<see cref="AddChronicle"/>) and then <paramref name="change"/> applied.</summary>
    public static GameContentData ValidWithChronicle(Action<GameContentData>? change = null) => ValidWith(data =>
    {
        AddChronicle(data);
        change?.Invoke(data);
    });

    /// <summary>
    /// The fixture's merchant orders (M1-05): the depot fills them; 3 slots; a day of 86 400 s starting at 3 600; prices wood 2, boards 5;
    /// merchants <c>forester</c> (wood), <c>joiner</c> (boards), the mixer <c>steward</c> and the caravan's <c>trader</c>; tier 1 (from chapter
    /// 1): both merchants, 1–2 kinds, wood 10–30, boards 5–15, 1 300–1 500 ‰, refill 1 200 s; tier 3 (from chapter 3): 2 kinds, wood 20–40,
    /// boards 10–20, 1 400–1 600 ‰, refill 2 400 s; the caravan: 2–3 kinds, 3 × the amounts, 2 000 ‰, every second one brings the flag,
    /// then the lamp; a shape budget of 4 096. It needs the Chronicle's decorations (<see cref="AddChronicle"/>).
    /// </summary>
    public static OrdersData Orders() => new()
    {
        Building = "depot",
        Slots = 3,
        DaySeconds = 86_400,
        DayStartSecond = 3_600,
        Prices = new() { ["wood"] = 2, ["boards"] = 5 },
        ShapeBudget = 4096,
        Merchants =
        [
            new MerchantData { Id = "forester", Name = "Forester", Items = ["wood"] },
            new MerchantData { Id = "joiner", Name = "Joiner", Items = ["boards"] },
            new MerchantData { Id = "steward", Name = "Steward" },
            new MerchantData { Id = "trader", Name = "Trader" },
        ],
        Mixer = "steward",
        Tiers =
        [
            new OrderTierData
            {
                FromChapter = 1, Merchants = ["forester", "joiner"], Kinds = Range(1, 2),
                Amounts = new() { ["wood"] = Range(10, 30), ["boards"] = Range(5, 15) }, MarkupPermille = Range(1300, 1500), RefillSeconds = 1200,
            },
            new OrderTierData
            {
                FromChapter = 3, Merchants = ["forester", "joiner"], Kinds = Range(2, 2),
                Amounts = new() { ["wood"] = Range(20, 40), ["boards"] = Range(10, 20) }, MarkupPermille = Range(1400, 1600), RefillSeconds = 2400,
            },
        ],
        Caravan = new CaravanData
        {
            Merchant = "trader",
            Kinds = Range(2, 3),
            AmountFactor = 3,
            MarkupPermille = 2000,
            DecorationEvery = 2,
            Decorations = ["flag", "lamp"],
        },
    };

    /// <summary>
    /// The valid fixture with its Chronicle and its orders (<see cref="Orders"/>), then <paramref name="change"/> applied. Chapter 3 also asks
    /// for an order (<c>g_order</c>) and a caravan (<c>g_caravan</c>) after <c>g_named</c>: content without orders refuses those goals (rule 17).
    /// </summary>
    public static GameContentData ValidWithOrders(Action<GameContentData>? change = null) => ValidWithChronicle(data =>
    {
        data.Orders = Orders();
        Chapter(data, 3).Goals!.InsertRange(1, OrderGoals());
        change?.Invoke(data);
    });

    /// <summary>The goals that need merchant orders: one order fulfilled (<c>g_order</c>) and one caravan fulfilled (<c>g_caravan</c>).</summary>
    public static GoalData[] OrderGoals() =>
    [
        Goal("g_order", "merchant", new() { Kind = "ordersFulfilled", Count = 1 }),
        Goal("g_caravan", "merchant", new() { Kind = "caravansFulfilled", Count = 1 }),
    ];

    /// <summary>A range of the content data.</summary>
    public static RangeData Range(long min, long max) => new() { Min = min, Max = max };

    /// <summary>A tier of the data's orders by its first chapter.</summary>
    public static OrderTierData Tier(GameContentData data, int fromChapter) => data.Orders!.Tiers!.Single(tier => tier!.FromChapter == fromChapter)!;

    /// <summary>A merchant of the data's orders by id.</summary>
    public static MerchantData Merchant(GameContentData data, string id) => data.Orders!.Merchants!.Single(merchant => merchant!.Id == id)!;

    /// <summary>One goal of the fixture's Chronicle.</summary>
    public static GoalData Goal(string id, string advisor, GoalConditionData condition, long? coins = null, string? decoration = null) =>
        new() { Id = id, Advisor = advisor, Condition = condition, Coins = coins, Decoration = decoration };

    /// <summary>A goal of the data by id, in any chapter.</summary>
    public static GoalData GoalOf(GameContentData data, string id) =>
        data.Chapters!.SelectMany(chapter => chapter!.Goals!).Single(goal => goal!.Id == id)!;

    /// <summary>A chapter of the data by number.</summary>
    public static ChapterData Chapter(GameContentData data, int number) => data.Chapters!.Single(chapter => chapter!.Number == number)!;

    /// <summary>The valid fixture with one change applied: the way each rule test breaks exactly one value.</summary>
    public static GameContentData ValidWith(Action<GameContentData> change)
    {
        GameContentData data = Valid();
        change(data);
        return data;
    }

    // The fixture is built fresh each time, so every test may change any of it; these shortcuts reach into it without null checks.
    /// <summary>The fixture's global rules.</summary>
    public static GameRulesData RulesOf(GameContentData data) => data.Rules!;

    /// <summary>The fixture's building type with the id.</summary>
    public static BuildingData Building(GameContentData data, string id) => data.Buildings!.Single(building => building!.Id == id)!;

    /// <summary>A level of one of the fixture's building types, by its number.</summary>
    public static BuildingLevelData Level(GameContentData data, string building, int level) =>
        Building(data, building).Levels!.Single(candidate => candidate!.Level == level)!;

    /// <summary>The fixture's research node with the id.</summary>
    public static ResearchData Research(GameContentData data, string id) => data.Research!.Single(node => node!.Id == id)!;

    /// <summary>The fixture's item with the id.</summary>
    public static ItemData Item(GameContentData data, string id) => data.Items!.Single(item => item!.Id == id)!;

    /// <summary>The fixture's era with the number.</summary>
    public static EraData Era(GameContentData data, int number) => data.Eras!.Single(era => era!.Number == number)!;

    /// <summary>The road level with this number in <paramref name="data"/>.</summary>
    public static RoadLevelData Road(GameContentData data, int level) => data.Roads!.Single(road => road!.Level == level)!;

    /// <summary>The fixture's amount preset with the id.</summary>
    public static AmountPresetData Preset(GameContentData data, string id) => data.AmountPresets!.Single(preset => preset!.Id == id)!;

    /// <summary>A recipe's data from its inputs (null for a raw producer), outputs and labor.</summary>
    private static RecipeData Recipe(Dictionary<string, long?>? inputs, Dictionary<string, long?> outputs, long labor) =>
        new() { Inputs = inputs, Outputs = outputs, Labor = labor };
}
