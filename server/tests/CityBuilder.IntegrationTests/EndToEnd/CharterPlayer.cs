using CityBuilder.Infrastructure.Content;
using CityBuilder.IntegrationTests.Content;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;

namespace CityBuilder.IntegrationTests.EndToEnd;

/// <summary>
/// A scripted player that plays the server's Era I content (<c>server/content/era1-content.json</c>, M1-02) from a new city to the last
/// research, the Town Charter, and (M1-06) through every goal of the Chronicle's chapters 1 to 5, until the epilogue opens. It looks at the
/// city every <see cref="TurnSeconds"/> and decides from the engine's state alone, so it is deterministic: it names the town, starts the
/// next research of <see cref="_researchOrder"/> it can, places the next building of <see cref="_buildPlan"/> it can, upgrades along
/// <see cref="_upgradePlan"/>, bridges the river once it may, lays <see cref="_roadTiles"/>, staffs producers,
/// fulfils the merchant cards and caravans its Trading Post holds the goods of (and sends a card away after a day), and sends workers' trips with the goods of every project
/// (constructions, upgrades and research), of the merchants' cards, with each producer's inputs, and with full producers' outputs to the
/// warehouse. In chapter 2 it places a Courier Station, sets one route and demolishes the station once the chapter's two courier goals are
/// complete: while a station stands, trips are its couriers' delivery lines, and couriers rest while the player is away. The cards depend
/// on the city's order seed, so the script does too (<see cref="PlayFor"/>). <see cref="Script"/> plays
/// it on the engine once and keeps every accepted act with its time; <see cref="CharterHttpTests"/> sends the same acts over HTTP.
/// The player chooses ids and tiles; every number it acts on (costs, workers, limits, recipes) comes from the content.
/// </summary>
/// <param name="content">The rules used for every decision in this run.</param>
internal sealed class CharterPlayer(GameContent content)
{
    /// <summary>Seconds between two looks of the player at the city.</summary>
    public const long TurnSeconds = 600;

    /// <summary>The longest the script may play before it counts as stuck: 21 days.</summary>
    public const long LimitSeconds = 21 * 24 * 3600;

    /// <summary>The presence grace of the tests' server in seconds (<c>04</c> §2); only couriers care (the one station's).</summary>
    public const long GraceSeconds = 300;

    /// <summary>The last research of the era, the one the script plays to.</summary>
    public static readonly ResearchId Charter = new("town_charter");

    /// <summary>How long a card may wait on the board before the player sends it away: a day (the Trading Post eats planks it was given).</summary>
    private const long _cardPatienceSeconds = 24 * 3600;

    /// <summary>The name the player gives the town (M1-06).</summary>
    private const string _townName = "Ashby on Lea";

    /// <summary>The free workers the player keeps for trips when it staffs producers.</summary>
    private const long _tripWorkers = 6;

    /// <summary>The most acts the player tries in one turn: a guard against a decision that loops.</summary>
    private const int _maxTriesPerTurn = 80;

    /// <summary>The research in the order the player starts it (each once its prerequisites are done and the purse holds its coins).</summary>
    private static readonly string[] _researchOrder =
    [
        "trade_charter", "sharp_axes", "tally_sticks", "sturdy_boots", "storehouses", "frame_saw", "stone_cutting", "timber_framing",
        "honest_scales", "open_fields", "bridge_building", "land_survey", "milling", "masonry", "guild_of_masons", "town_charter",
    ];

    /// <summary>
    /// The buildings in the order the player places them, each on its tile: a building waits for its research and its coins, and the ones
    /// after it wait too. Houses are not in the plan: <see cref="NextPlacement"/> places one on the next of <see cref="_houseTiles"/>
    /// whenever the workers of the planned buildings would leave fewer than <see cref="_tripWorkers"/> free.
    /// </summary>
    /// The tiles are on the Era I map (M1-03): area A west of the river, the Woodcutter's Huts beside forest, the Quarry beside rock, the Farm
    /// on the east bank's fertile soil (area C, opened by Open Fields), reached over <see cref="_bridge"/>.
    private static readonly (string Type, int X, int Y)[] _buildPlan =
    [
        ("scriptorium", 4, 4), ("woodcutter", 4, 2), ("sawmill", 5, 2), ("trading_post", 6, 3), ("warehouse", 6, 4), ("woodcutter", 4, 3),
        ("sawmill", 5, 3), ("woodcutter", 4, 5), ("sawmill", 5, 5), ("quarry", 8, 3), ("stonemason", 7, 4),
        ("stonemason", 8, 4), ("farm", 13, 3), ("farm", 13, 4), ("windmill", 10, 5), ("bakery", 9, 5), ("town_hall", 10, 8),
    ];

    /// <summary>
    /// The upgrades the player makes, each to its level on its tile, the first that is ready first: the Chronicle's levels (a Woodcutter and
    /// a Sawmill at 2, a building at 3, the Town Hall at 3), the Trading Post's room for the caravans' goods and the Warehouse's room for
    /// the overflow, so the Bakery keeps baking for chapter 5 (M1-06).
    /// </summary>
    private static readonly (int X, int Y, int Level)[] _upgradePlan =
        [(4, 2, 2), (6, 3, 2), (5, 2, 2), (2, 7, 2), (2, 7, 3), (6, 3, 3), (6, 4, 2), (10, 8, 2), (10, 8, 3)];

    /// <summary>The road tiles the player lays for the Chronicle's road goal: row 6 of area A, west to east (M1-06).</summary>
    private static readonly (int X, int Y)[] _roadTiles = [.. Enumerable.Range(2, 8).Select(x => (x, 6))];

    /// <summary>The tile of the Courier Station the player stands up for chapter 2's courier goals (M1-06).</summary>
    private static readonly (int X, int Y) _station = (7, 2);

    /// <summary>The Chronicle goals the Courier Station is there for; once both are complete the player demolishes it.</summary>
    private static readonly GoalId[] _courierGoals = [new("c2_courier_station"), new("c2_route")];

    /// <summary>The tiles of the houses, in the order the player uses them: rows 7 and 8 of area A, from column 2.</summary>
    private static readonly (int X, int Y)[] _houseTiles = [.. Enumerable.Range(0, 16).Select(index => (2 + (index % 8), 7 + (index / 8)))];

    /// <summary>The river tile the player bridges once Bridge Building is done, so walks reach the Farm (M1-03).</summary>
    private static readonly (int X, int Y) _bridge = (12, 5);

    /// <summary>The coordinate change made by the survey map.</summary>
    private int Offset => content.Map?.Survey is null ? 0 : 8;

    /// <summary>The plan shifted onto the survey map, with an office before the farms.</summary>
    private IEnumerable<(string Type, int X, int Y)> BuildPlan()
    {
        foreach ((string type, int x, int y) in _buildPlan)
        {
            if (Offset > 0 && type == "farm" && y == 3)
            {
                yield return ("survey_station", 18, 17);
            }

            yield return (type, x + Offset, y + Offset);
        }
    }

    /// <summary>Staffs the office and queues the bridge landing and two farm sites in order.</summary>
    private IEnumerable<LoopAct> SurveyActs(CityState city)
    {
        if (Offset == 0 || city.Buildings.FirstOrDefault(building => building.TypeId.Value == "survey_station") is not { IsBuilt: true } office)
        {
            yield break;
        }

        int minimum = content.Map!.Survey!.MinimumWorkers;
        if (office.AssignedWorkers < minimum && CityQueries.FreeWorkers(city, content) >= minimum - office.AssignedWorkers)
        {
            yield return new AssignAct(office.Id, minimum);
        }

        if (city.Survey.Queue.Count == 0 && city.TryGetRoad(_bridge.X + Offset, _bridge.Y + Offset, out _))
        {
            SurveyTile[] tiles = [.. Enumerable.Range(11, 3).Reverse().Select(y => new SurveyTile(21, y))
                .Where(tile => !CityQueries.IsLandOpen(city, content, tile.X, tile.Y))];
            if (tiles.Length > 0)
            {
                yield return new SurveyAct(office.Id, tiles);
            }
        }
    }

    /// <summary>The script and the engine's city at its end, played once per test run.</summary>
    private static readonly Lazy<(IReadOnlyList<(long Time, LoopAct[] Acts)> Steps, CityState End)> _played = new(() => PlayFor(0, 0));

    /// <summary>The server's Era I content, loaded as the server loads it.</summary>
    public static GameContent Content { get; } = ContentFileLoader.Load(ContentFiles.RealEra1ContentPath);

    /// <summary>The turns with at least one accepted act on a city of order seed 0: city-clock second → the acts, in the order they were accepted.</summary>
    public static IReadOnlyList<(long Time, LoopAct[] Acts)> Script => _played.Value.Steps;

    /// <summary>The engine's city at the end of <see cref="Script"/>: the turn the epilogue opened, or the limit.</summary>
    public static CityState End => _played.Value.End;

    /// <summary>
    /// Replays the script on the engine as the server runs it, up to the step at <paramref name="time"/>: each step settles the city to its
    /// time with the player away from <see cref="GraceSeconds"/> after the step before, then applies its acts, each followed by a
    /// zero-length advance.
    /// </summary>
    /// <param name="time">The city clock to stop at; one of the steps' times.</param>
    /// <returns>The city.</returns>
    public static CityState Replay(long time)
    {
        CityState city = CityFactory.CreateStarterCity(Content);
        long? lastRequest = null;
        foreach ((long stepTime, LoopAct[] acts) in Script.Where(step => step.Time <= time))
        {
            Simulator.Advance(city, Content, stepTime - city.Clock, lastRequest + GraceSeconds);
            foreach (LoopAct act in acts)
            {
                Assert.True(EraOneLoop.Mutate(city, Content, act).IsOk, $"t={stepTime} {act}\n{EraOneLoop.Describe(city)}");
                Simulator.Advance(city, Content, 0);
            }

            lastRequest = stepTime;
        }

        return city;
    }

    /// <summary>
    /// Plays the player on the engine from a new city, a turn every <see cref="TurnSeconds"/>, until the Chronicle's last chapter, the
    /// epilogue, is open (so chapters 1 to 5 and with them the Town Charter are complete) or the limit is reached. A turn settles the city to its time (away from <see cref="GraceSeconds"/> after the last turn that sent a request),
    /// then tries the player's candidate acts one by one; an act the engine refuses is dropped (it changed nothing), an accepted one is kept.
    /// </summary>
    /// <param name="orderSeed">The city's order seed (the server's <c>OrderSeed.Of</c> of the city id; 0 on the engine alone).</param>
    /// <param name="clockOriginUnixSec">The Unix second of the city's clock 0 (the server's login second; 0 on the engine alone).</param>
    /// <returns>The kept acts per turn and the city at the end.</returns>
    public static (IReadOnlyList<(long Time, LoopAct[] Acts)> Steps, CityState End) PlayFor(long orderSeed, long clockOriginUnixSec) =>
        new CharterPlayer(Content).Play(orderSeed, clockOriginUnixSec, guest: false);

    /// <summary>Builds a script on the chosen rules, optionally adding the guest's cancellation and move.</summary>
    /// <param name="orderSeed">The stored city's order seed.</param>
    /// <param name="clockOriginUnixSec">The login second.</param>
    /// <param name="guest">Whether to include the extra guest actions.</param>
    /// <returns>Accepted commands and final simulated state.</returns>
    public (IReadOnlyList<(long Time, LoopAct[] Acts)> Steps, CityState End) Play(long orderSeed, long clockOriginUnixSec, bool guest)
    {
        CityState city = CityFactory.CreateStarterCity(content, orderSeed, clockOriginUnixSec);
        var steps = new List<(long Time, LoopAct[] Acts)>();
        bool cancelled = false;
        long? lastRequest = null;
        int goalCount = content.Chapters.Sum(chapter => chapter.Goals.Count);
        for (long time = 0; time <= LimitSeconds; time += TurnSeconds)
        {
            bool epilogue = city.Chronicle.OpenChapter == content.Chapters.Count;
            if (epilogue && (!guest || city.Chronicle.Goals.Count == goalCount))
            {
                break;
            }

            Simulator.Advance(city, content, time - city.Clock, lastRequest + GraceSeconds);
            var accepted = new List<LoopAct>();
            var tried = new HashSet<LoopAct>();
            while (tried.Count < _maxTriesPerTurn && (epilogue ? Epilogue(city) : Candidates(city)).FirstOrDefault(candidate => !tried.Contains(candidate)) is { } act)
            {
                tried.Add(act);
                if (guest && act is DemolishAct station)
                {
                    var move = new MoveAct(station.BuildingId, 7, 3);
                    Assert.True(EraOneLoop.Mutate(city, content, move).IsOk);
                    Simulator.Advance(city, content, 0);
                    accepted.Add(move);
                }

                if (EraOneLoop.Mutate(city, content, act).IsOk)
                {
                    Simulator.Advance(city, content, 0);
                    accepted.Add(act);
                    if (guest && !cancelled && act is ResearchAct research)
                    {
                        var cancel = new CancelAct(research.ResearchId);
                        Assert.True(EraOneLoop.Mutate(city, content, cancel).IsOk);
                        Simulator.Advance(city, content, 0);
                        accepted.Add(cancel);
                        cancelled = true;
                        tried.Remove(act);
                    }
                }
            }

            if (accepted.Count > 0)
            {
                steps.Add((time, [.. accepted]));
                lastRequest = time;
            }
        }

        return (steps, city);
    }

    /// <summary>Finish trading and upgrade one building of each type before rebuilding the station, which replaces manual trips.</summary>
    /// <param name="city">The town after its Charter.</param>
    /// <returns>Work for the final three goals, with idle turns while awaiting the next caravan.</returns>
    private IEnumerable<LoopAct> Epilogue(CityState city)
    {
        bool trading = !city.Chronicle.TryGetGoal(new GoalId("c6_caravans"), out _) || !city.Chronicle.TryGetGoal(new GoalId("c6_orders"), out _);
        Building? station = city.Buildings.FirstOrDefault(building => Definition(building).Kind == BuildingKind.CourierStation);
        if (station is not null)
        {
            if (station.IsBuilt && station.Level < Definition(station).MaxLevel)
            {
                yield return new UpgradeAct(station.Id);
            }

            foreach (LoopAct trip in ProjectTrips(city).Concat(InputTrips(city)))
            {
                yield return trip;
            }

            yield break;
        }

        bool upgrading = false;
        foreach (Building building in city.Buildings.DistinctBy(candidate => candidate.TypeId))
        {
            if (building.Level < Definition(building).MaxLevel)
            {
                upgrading = true;
                yield return new UpgradeAct(building.Id);
            }
        }

        if (!upgrading && !trading)
        {
            yield return new PlaceAct("courier_station", _station.X + Offset, _station.Y + Offset);
            yield break;
        }

        if (!upgrading && city.Orders.Caravan is null && city.Chronicle.TryGetGoal(new GoalId("c6_orders"), out _))
        {
            yield break;
        }

        foreach (LoopAct act in Fulfils(city).Concat(Staffing(city)).Concat(ProjectTrips(city)).Concat(OrderTrips(city)).Concat(InputTrips(city)).Concat(OverflowTrips(city)))
        {
            yield return act;
        }
    }

    /// <summary>
    /// The acts the player would like to send now, most wanted first: the town's name, the cards it can fulfil, research, staffing, project
    /// goods, inputs, the cards' goods, overflow, building, upgrading, the bridge, roads, the route.
    /// </summary>
    /// <param name="city">The city, settled to the turn's time.</param>
    /// <returns>The candidates; the engine may refuse any of them.</returns>
    private IEnumerable<LoopAct> Candidates(CityState city)
    {
        if (!city.Chronicle.TownNamed)
        {
            yield return new RenameAct(_townName);
        }

        foreach (LoopAct act in Fulfils(city).Concat(CourierGoals(city)).Concat(SurveyActs(city)))
        {
            yield return act;
        }

        if (city.ActiveResearch is null && NextResearch(city) is { } research)
        {
            yield return new ResearchAct(research.Id.Value);
        }

        foreach (LoopAct act in Staffing(city).Concat(ProjectTrips(city)).Concat(InputTrips(city)).Concat(OrderTrips(city)).Concat(OverflowTrips(city)))
        {
            yield return act;
        }

        if (NextPlacement(city) is { } place)
        {
            yield return place;
        }

        if (CityQueries.IsBridgeUnlocked(city, content) && !city.TryGetRoad(_bridge.X + Offset, _bridge.Y + Offset, out _) && city.Purse >= Coins(content.Bridge!.Cost))
        {
            yield return new RoadAct(_bridge.X + Offset, _bridge.Y + Offset);
        }

        if (NextUpgrade(city) is { } upgrade)
        {
            yield return upgrade;
        }

        foreach (LoopAct act in Roads(city))
        {
            yield return act;
        }
    }

    /// <summary>
    /// A fulfil for each card of the board and for the caravan whose every good the finished Trading Post holds; a dismissal for each other
    /// card that has waited longer than <see cref="_cardPatienceSeconds"/>.
    /// </summary>
    /// <param name="city">The city.</param>
    /// <returns>The fulfils and dismissals, board slots first.</returns>
    private IEnumerable<LoopAct> Fulfils(CityState city)
    {
        if (TradingPost(city) is not { } post)
        {
            yield break;
        }

        foreach ((int? slot, MerchantOrder order) in HeldOrders(city))
        {
            if (order.Goods.All(good => post.Store.GetValueOrDefault(good.Item) >= good.Quantity))
            {
                yield return new FulfilAct(post.Id, slot, order.Number);
            }
            else if (slot is int boardSlot && city.Clock - order.CreatedAt > _cardPatienceSeconds)
            {
                yield return new DismissAct(boardSlot, order.Number);
            }
        }
    }

    /// <summary>
    /// Trips with the goods of the cards the Trading Post can hold (each good within its limit): per good, the cards' total up to that limit,
    /// beyond its store and what is on its way.
    /// </summary>
    /// <param name="city">The city.</param>
    /// <returns>The trips.</returns>
    private IEnumerable<LoopAct> OrderTrips(CityState city)
    {
        if (TradingPost(city) is not { } post)
        {
            yield break;
        }

        var wanted = new SortedDictionary<string, long>(StringComparer.Ordinal);
        foreach ((_, MerchantOrder order) in HeldOrders(city))
        {
            if (order.Goods.All(good => CityQueries.TryGetEffectiveLimit(city, content, post, good.Item, out long limit) && good.Quantity <= limit))
            {
                foreach (ItemQuantity good in order.Goods)
                {
                    wanted[good.Item.Value] = wanted.GetValueOrDefault(good.Item.Value) + good.Quantity;
                }
            }
        }

        foreach ((string id, long total) in wanted)
        {
            var item = new ItemId(id);
            CityQueries.TryGetEffectiveLimit(city, content, post, item, out long limit);
            long missing = Math.Min(total, limit) - post.Store.GetValueOrDefault(item) - OnTheWay(city, post.Id, item);
            if (missing > 0 && Trip(city, post, item, missing) is { } trip)
            {
                yield return trip;
            }
        }
    }

    /// <summary>The cards the board holds, by slot from 0, then the caravan (slot null) when it is in town.</summary>
    /// <param name="city">The city.</param>
    /// <returns>The slot and order of each.</returns>
    private static IEnumerable<(int? Slot, MerchantOrder Order)> HeldOrders(CityState city)
    {
        for (int slot = 0; slot < city.Orders.Slots.Count; slot++)
        {
            if (city.Orders.Slots[slot].Order is { } order)
            {
                yield return (slot, order);
            }
        }

        if (city.Orders.Caravan is { } caravan)
        {
            yield return (null, caravan);
        }
    }

    /// <summary>Whether the caravan is in town, fits <paramref name="post"/>'s limits and wants one of its recipe's inputs.</summary>
    /// <param name="city">The city.</param>
    /// <param name="post">The Trading Post.</param>
    /// <returns>True when the post should stop working until the caravan is served.</returns>
    private bool HoldsCaravanInputs(CityState city, Building post) =>
        city.Orders.Caravan is { } caravan
        && caravan.Goods.All(good => CityQueries.TryGetEffectiveLimit(city, content, post, good.Item, out long limit) && good.Quantity <= limit)
        && caravan.Goods.Any(good => Recipe(post).Inputs.Any(input => input.Item == good.Item));

    /// <summary>The city's first finished Trading Post (the content's order building), or null.</summary>
    /// <param name="city">The city.</param>
    /// <returns>The building.</returns>
    private Building? TradingPost(CityState city) =>
        city.Buildings.FirstOrDefault(building => building.TypeId == content.Orders!.Building && building.IsBuilt);

    /// <summary>
    /// The first upgrade of <see cref="_upgradePlan"/> not made whose building stands finished and working one level below, which the
    /// research allows and whose coins the purse holds on top of the next planned building's.
    /// </summary>
    /// <param name="city">The city.</param>
    /// <returns>The upgrade, or null.</returns>
    private UpgradeAct? NextUpgrade(CityState city)
    {
        long reserve = NextPlanned(city) is { } planned ? Coins(planned.Cost) : 0;
        foreach ((int x, int y, int level) in _upgradePlan)
        {
            Building? building = city.Buildings.FirstOrDefault(candidate => candidate.X == x + Offset && candidate.Y == y + Offset);
            bool ready = building is { Phase: BuildingPhase.Idle or BuildingPhase.Producing } && building.Level == level - 1
                && CityQueries.MaxLevel(city, content, building.TypeId) >= level
                && city.Purse >= Coins(Definition(building).GetLevel(level).UpgradeCost) + reserve;
            if (ready)
            {
                return new UpgradeAct(building!.Id);
            }
        }

        return null;
    }

    /// <summary>The next road of <see cref="_roadTiles"/>, once the Warehouse is placed (the economy runs by then).</summary>
    /// <param name="city">The city.</param>
    /// <returns>The road, or nothing.</returns>
    private IEnumerable<LoopAct> Roads(CityState city)
    {
        bool started = city.Buildings.Any(building => Definition(building).Kind == BuildingKind.Warehouse);
        foreach ((int x, int y) in _roadTiles.Where(tile => started && !city.TryGetRoad(tile.X + Offset, tile.Y + Offset, out _)).Take(1))
        {
            yield return new RoadAct(x + Offset, y + Offset);
        }
    }

    /// <summary>
    /// Chapter 2's courier goals: once the chapter is open, a Courier Station at <see cref="_station"/>, then, as soon as it is finished and
    /// before any trip becomes a delivery line of its couriers, a route on slot 1 (the first Woodcutter's logs to the first Sawmill); once
    /// both goals are complete, the station's demolition.
    /// </summary>
    /// <param name="city">The city.</param>
    /// <returns>The acts, or nothing.</returns>
    private IEnumerable<LoopAct> CourierGoals(CityState city)
    {
        Building? station = city.Buildings.FirstOrDefault(building => building.X == _station.X + Offset && building.Y == _station.Y + Offset);
        bool done = _courierGoals.All(goal => city.Chronicle.TryGetGoal(goal, out _));
        if (done)
        {
            if (station is { IsBuilt: true })
            {
                yield return new DemolishAct(station.Id, ConfirmLoss: true);
            }

            yield break;
        }

        if (city.Chronicle.OpenChapter < 2)
        {
            yield break;
        }

        Building? from = city.Buildings.FirstOrDefault(building => building.TypeId.Value == "woodcutter");
        Building? to = city.Buildings.FirstOrDefault(building => building.TypeId.Value == "sawmill");
        if (station is null)
        {
            yield return new PlaceAct("courier_station", _station.X + Offset, _station.Y + Offset);
        }
        else if (station.IsBuilt && city.Routes.Count == 0 && from is not null && to is not null)
        {
            yield return new RouteAct(station.Id, 1, from.Id, to.Id, "logs");
        }
    }

    /// <summary>
    /// The first research of <see cref="_researchOrder"/> not done whose prerequisites are done and whose coins the purse holds on top of the
    /// coins of the next building of the plan (locked or not), so research never starves the economy it pays from.
    /// </summary>
    /// <param name="city">The city.</param>
    /// <returns>The research, or null.</returns>
    private ResearchDefinition? NextResearch(CityState city)
    {
        long reserve = NextPlanned(city) is { } planned ? Coins(planned.Cost) : 0;
        foreach (string id in _researchOrder)
        {
            Assert.True(content.TryGetResearch(new ResearchId(id), out ResearchDefinition? node), id);
            bool canSupplyFood = Offset == 0 || node.Cost.All(item => item.Item.Value switch
            {
                "grain" => city.Buildings.Any(building => building.IsBuilt && building.TypeId.Value == "farm"),
                "flour" => city.Buildings.Any(building => building.IsBuilt && building.TypeId.Value == "windmill"),
                "bread" => city.Buildings.Any(building => building.IsBuilt && building.TypeId.Value == "bakery"),
                _ => true,
            });
            if (canSupplyFood && !city.CompletedResearch.Contains(node.Id))
            {
                bool ready = node.Prerequisites.All(city.CompletedResearch.Contains) && city.Purse >= Coins(node.Cost) + reserve;
                if (ready)
                {
                    return node;
                }
            }
        }

        return null;
    }

    /// <summary>The type of the next building of <see cref="_buildPlan"/> not placed yet, or null when all are.</summary>
    /// <param name="city">The city.</param>
    /// <returns>The type.</returns>
    private BuildingDefinition? NextPlanned(CityState city)
    {
        foreach ((string type, int x, int y) in BuildPlan())
        {
            if (!city.Buildings.Any(building => building.X == x && building.Y == y))
            {
                Assert.True(content.TryGetBuilding(new BuildingTypeId(type), out BuildingDefinition? building), type);
                return building;
            }
        }

        return null;
    }

    /// <summary>
    /// The next building of <see cref="_buildPlan"/> not placed yet, when it is unlocked and the purse holds its coins; or first a house, when
    /// the houses (built or not) would provide fewer workers than every staffed building (built or not) and the next one take at most, plus
    /// <see cref="_tripWorkers"/>: the engine staffs a building when it completes, so the carriers must be housed before.
    /// </summary>
    /// <param name="city">The city.</param>
    /// <returns>The placement, or null.</returns>
    private PlaceAct? NextPlacement(CityState city)
    {
        if (NextPlanned(city) is not { } next)
        {
            return null;
        }

        long provided = city.Buildings.Sum(building => (long)Definition(building).GetLevel(building.Level).WorkersProvided);
        long taken = city.Buildings.Sum(building => (long)Definition(building).GetLevel(building.Level).MaxWorkers) + next.GetLevel(1).MaxWorkers;
        if (provided < taken + _tripWorkers)
        {
            (int x, int y) = _houseTiles.Select(tile => (tile.X + Offset, tile.Y + Offset))
                .First(tile => !city.Buildings.Any(building => building.X == tile.Item1 && building.Y == tile.Item2));
            return new PlaceAct("house", x, y);
        }

        (string type, int planX, int planY) = BuildPlan().First(entry => !city.Buildings.Any(building => building.X == entry.X && building.Y == entry.Y));
        return CityQueries.IsUnlocked(city, content, next.Id) && city.Purse >= Coins(next.Cost) ? new PlaceAct(type, planX, planY) : null;
    }

    /// <summary>
    /// Workers for each producer short of its level's maximum, keeping <see cref="_tripWorkers"/> free for trips; none for the Trading Post
    /// while a caravan it can hold wants one of its recipe's inputs (it would eat the caravan's goods, M1-06).
    /// </summary>
    /// <param name="city">The city.</param>
    /// <returns>The assignments.</returns>
    private IEnumerable<LoopAct> Staffing(CityState city)
    {
        long spare = CityQueries.WorkersProvided(city, content) - CityQueries.WorkersAssigned(city) - _tripWorkers;
        foreach (Building building in Producers(city).Where(building => building.Phase is BuildingPhase.Idle or BuildingPhase.Producing))
        {
            if (building.TypeId == content.Orders!.Building && HoldsCaravanInputs(city, building))
            {
                if (building.AssignedWorkers > 0)
                {
                    yield return new AssignAct(building.Id, 0);
                }

                continue;
            }

            int max = Definition(building).GetLevel(building.Level).MaxWorkers;
            if (spare > 0 && building.AssignedWorkers < max)
            {
                int workers = (int)Math.Min(max, building.AssignedWorkers + spare);
                spare -= workers - building.AssignedWorkers;
                yield return new AssignAct(building.Id, workers);
            }
        }
    }

    /// <summary>Trips with the goods each project still waits for (construction sites, upgrades, the running research), beyond what is on its way.</summary>
    /// <param name="city">The city.</param>
    /// <returns>The trips.</returns>
    private IEnumerable<LoopAct> ProjectTrips(CityState city)
    {
        var projects = city.Buildings.Select(building => (Target: building, Needs: building.Needs)).ToList();
        if (city.ActiveResearch is { } research && CityQueries.ScienceBuilding(city, content) is { } science)
        {
            projects.Add((science, research.Needs));
        }

        foreach ((Building target, IReadOnlyDictionary<ItemId, long> needs) in projects)
        {
            foreach ((ItemId item, long need) in needs.OrderBy(pair => pair.Key.Value, StringComparer.Ordinal))
            {
                long missing = need - OnTheWay(city, target.Id, item);
                if (missing > 0 && Trip(city, target, item, missing) is { } trip)
                {
                    yield return trip;
                }
            }
        }
    }

    /// <summary>Trips with each producer's recipe inputs, while its store has room for at least a worker's load more than is on its way.</summary>
    /// <param name="city">The city.</param>
    /// <returns>The trips.</returns>
    private IEnumerable<LoopAct> InputTrips(CityState city)
    {
        foreach (Building consumer in Producers(city).Where(building => building.IsBuilt))
        {
            foreach (ItemQuantity input in Recipe(consumer).Inputs)
            {
                long room = CityQueries.Room(city, content, consumer, input.Item) - OnTheWay(city, consumer.Id, input.Item);
                if (room >= content.Rules.TripCarryLimit && Trip(city, consumer, input.Item, room) is { } trip)
                {
                    yield return trip;
                }
            }
        }
    }

    /// <summary>Half the output of each producer whose store is at least half full, to the first warehouse with room, unless such a trip is on its way.</summary>
    /// <param name="city">The city.</param>
    /// <returns>The trips.</returns>
    private IEnumerable<LoopAct> OverflowTrips(CityState city)
    {
        Building? warehouse = city.Buildings.FirstOrDefault(building => Definition(building).Kind == BuildingKind.Warehouse && building.IsBuilt);
        if (warehouse is null)
        {
            yield break;
        }

        foreach (Building producer in Producers(city))
        {
            foreach (ItemQuantity output in Recipe(producer).Outputs.Where(output => output.Item != content.Currency))
            {
                long stock = producer.Store.GetValueOrDefault(output.Item);
                bool full = CityQueries.TryGetEffectiveLimit(city, content, producer, output.Item, out long limit) && stock * 2 >= limit;
                bool sending = city.Trips.Any(trip => trip.SourceId == producer.Id && trip.Item == output.Item);
                if (full && !sending && CityQueries.Room(city, content, warehouse, output.Item) >= stock)
                {
                    yield return new TripAct(producer.Id, warehouse.Id, output.Item.Value, "half");
                }
            }
        }
    }

    /// <summary>
    /// A trip of <paramref name="item"/> to <paramref name="target"/> from the building with the most of it (a warehouse or a producer that
    /// makes it, never another consumer's input store), with the largest preset that sends no more than <paramref name="wanted"/> (a quarter
    /// when even that is more).
    /// </summary>
    /// <param name="city">The city.</param>
    /// <param name="target">Where the goods go.</param>
    /// <param name="item">The good.</param>
    /// <param name="wanted">How many the target still wants.</param>
    /// <returns>The trip, or null when no source has any.</returns>
    private TripAct? Trip(CityState city, Building target, ItemId item, long wanted)
    {
        Building? source = city.Buildings
            .Where(building => building.Id != target.Id && building.Store.GetValueOrDefault(item) > 0 && IsSourceOf(building, item))
            .OrderByDescending(building => building.Store.GetValueOrDefault(item))
            .ThenBy(building => building.Id)
            .FirstOrDefault();
        if (source is null)
        {
            return null;
        }

        long stock = source.Store[item];
        string amount = content.AmountPresets.OrderByDescending(preset => preset.Percent)
            .FirstOrDefault(preset => stock * preset.Percent / 100 <= wanted)?.Id.Value ?? "quarter";
        return new TripAct(source.Id, target.Id, item.Value, amount);
    }

    /// <summary>Whether goods of <paramref name="item"/> may be taken from <paramref name="building"/>: a warehouse, or a producer whose recipe makes it.</summary>
    /// <param name="building">The building.</param>
    /// <param name="item">The good.</param>
    /// <returns>True when it is a source.</returns>
    private bool IsSourceOf(Building building, ItemId item)
    {
        BuildingDefinition definition = Definition(building);
        return definition.Kind == BuildingKind.Warehouse
            || (definition.Kind == BuildingKind.Producer && Recipe(building).Outputs.Any(output => output.Item == item));
    }

    /// <summary>How many of <paramref name="item"/> the workers' trips still bring to <paramref name="targetId"/>: their loads and their rests.</summary>
    /// <param name="city">The city.</param>
    /// <param name="targetId">The target building.</param>
    /// <param name="item">The good.</param>
    /// <returns>The quantity.</returns>
    private static long OnTheWay(CityState city, int targetId, ItemId item) =>
        city.Trips.Where(trip => trip.TargetId == targetId && trip.Item == item).Sum(trip => trip.Quantity + trip.Remaining);

    /// <summary>The city's producers in id order.</summary>
    /// <param name="city">The city.</param>
    /// <returns>The producers.</returns>
    private IEnumerable<Building> Producers(CityState city) =>
        city.Buildings.Where(building => Definition(building).Kind == BuildingKind.Producer);

    /// <summary>A producer's recipe at its level.</summary>
    /// <param name="building">The producer.</param>
    /// <returns>The recipe.</returns>
    private RecipeDefinition Recipe(Building building) => Definition(building).GetLevel(building.Level).Recipe!;

    /// <summary>A building's type in the content.</summary>
    /// <param name="building">The building.</param>
    /// <returns>The type.</returns>
    private BuildingDefinition Definition(Building building)
    {
        Assert.True(content.TryGetBuilding(building.TypeId, out BuildingDefinition? definition), building.TypeId.Value);
        return definition;
    }

    /// <summary>The coins of a cost.</summary>
    /// <param name="cost">The cost.</param>
    /// <returns>The coins, 0 when it has none.</returns>
    private long Coins(IReadOnlyList<ItemQuantity> cost) => cost.Where(amount => amount.Item == content.Currency).Sum(amount => amount.Quantity);
}
