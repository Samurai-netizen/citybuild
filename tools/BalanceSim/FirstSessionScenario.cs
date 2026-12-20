using CityBuilder.BalanceSim.Strategies;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.BalanceSim;

/// <summary>
/// Measurements of the scripted first-session scenario (M1-10 part A, core-instructions/24-economy-design.md → Goals 1–4):
/// timings of the first reward, completion cadence during the first 10 minutes, first coins from production, Chapter 1 completion,
/// first courier station (early Chapter 2), and the long research left running at the end of the session.
/// </summary>
/// <param name="City">The city at the end of the first session.</param>
/// <param name="Recorder">The underlying run recorder.</param>
/// <param name="FirstRewardAt">The second the first Chronicle goal reward was claimed, or null if none.</param>
/// <param name="Chapter1CompletedAt">The second all Chapter 1 goals were completed and claimed, or null if not finished.</param>
/// <param name="FirstCoinsAt">The second the first coins were produced at the Trading Post, or null if none.</param>
/// <param name="FirstCourierAt">The second the first Courier Station finished building (early Chapter 2), or null if not built.</param>
/// <param name="Events">Completion events (building, goal, research) in chronological order.</param>
/// <param name="MaxGapInFirstTenMinutes">The longest gap in seconds without a completion event during the first 10 minutes.</param>
/// <param name="EndingResearchRemainingSeconds">Remaining seconds on the research running when the session ends, or null if none.</param>
/// <param name="MinPurse">Lowest coin purse balance observed during the session.</param>
public sealed record FirstSessionResult(
    CityState City,
    RunRecorder Recorder,
    long? FirstRewardAt,
    long? Chapter1CompletedAt,
    long? FirstCoinsAt,
    long? FirstCourierAt,
    IReadOnlyList<(long At, string Kind)> Events,
    long MaxGapInFirstTenMinutes,
    long? EndingResearchRemainingSeconds,
    long MinPurse);

/// <summary>
/// Plays a scripted new player through Chapter 1 (and into the opening of Chapter 2) to verify the first-session pacing targets of
/// core-instructions/24-economy-design.md (M1-10 part A). Deterministic: no clock, no randomness.
/// </summary>
public static class FirstSessionScenario
{
    /// <summary>The window (10 minutes) in which something should finish at least every 90 seconds.</summary>
    private const long _cadenceWindowSeconds = 600;

    /// <summary>Minimum remaining duration (15 minutes) for the research left running at the end of the first session.</summary>
    private const long _longResearchThresholdSeconds = 900;

    /// <summary>The second at which the scripted new player finishes reading the opening cards and names the town.</summary>
    private const long _nameTownAtSecond = 15;

    /// <summary>Runs the scripted first-session player against <paramref name="content"/>.</summary>
    /// <param name="content">The game content (typically Era I).</param>
    /// <param name="maxSeconds">Upper bound on simulated session length in seconds (default 20 minutes).</param>
    /// <returns>The measured first-session timings and final state.</returns>
    public static FirstSessionResult Run(GameContent content, long maxSeconds = 1200)
    {
        ArgumentNullException.ThrowIfNull(content);

        CityState city = CityFactory.CreateStarterCity(content);
        var recorder = new RunRecorder(content);
        var actions = new CityActions(city, content, recorder);
        ContentChain chain = ContentChain.Of(content);

        // Open Chapter 1 on the initial settle, just as the server does for a new city.
        recorder.Advance(city, 0);

        var events = new List<(long At, string Kind)>();
        var claimedGoals = new HashSet<string>(StringComparer.Ordinal);
        var completedBuildings = new HashSet<int>();
        var completedResearch = new HashSet<string>(StringComparer.Ordinal);

        long? firstRewardAt = null;
        long? chapter1CompletedAt = null;
        long? firstCourierAt = null;
        long minPurse = city.Purse;

        ChapterDefinition? chapter1 = content.Chapters.FirstOrDefault(ch => ch.Number == 1);

        while (city.Clock <= maxSeconds)
        {
            var turn = new Turn(city, content, chain, actions, city.Clock == 0);

            // 1. Claim every completed, unclaimed goal immediately.
            foreach (GoalRecord goal in city.Chronicle.Goals)
            {
                if (!goal.ClaimedAt.HasValue && actions.ClaimGoalReward(goal.Id))
                {
                    claimedGoals.Add(goal.Id.Value);
                    firstRewardAt ??= city.Clock;
                    events.Add((city.Clock, "goal:" + goal.Id.Value));
                }
            }

            if (chapter1CompletedAt == null && chapter1 != null && city.Chronicle.OpenChapter >= 2)
            {
                chapter1CompletedAt = city.Clock;
            }

            // 2. Follow Chapter 1 goals and early Chapter 2 (first courier + long research).
            ActForFirstSession(turn, chapter1CompletedAt.HasValue);

            // 3. Assign workers and send hand deliveries every second.
            Workforce.Assign(turn);
            Logistics.Run(turn);

            minPurse = Math.Min(minPurse, city.Purse);

            // Check if all first-session objectives are complete.
            long? activeRemaining = city.ActiveResearch?.EndsAt is long activeEnd ? Math.Max(0, activeEnd - city.Clock) : null;
            if (chapter1CompletedAt.HasValue && firstCourierAt.HasValue && activeRemaining > _longResearchThresholdSeconds)
            {
                break;
            }

            if (city.Clock >= maxSeconds)
            {
                break;
            }

            // 4. Advance 1 second and record exact completion events.
            recorder.Advance(city, 1);

            foreach (Building building in city.Buildings)
            {
                if (building.Phase is BuildingPhase.Idle or BuildingPhase.Producing && completedBuildings.Add(building.Id))
                {
                    events.Add((city.Clock, "build:" + building.TypeId.Value));
                    if (building.TypeId.Value == "courier_station")
                    {
                        firstCourierAt ??= city.Clock;
                    }
                }
            }

            foreach ((ResearchId research, long at) in recorder.ResearchDone)
            {
                if (completedResearch.Add(research.Value))
                {
                    events.Add((at, "research:" + research.Value));
                }
            }
        }

        long maxGap = ComputeMaxGap(events, Math.Min(_cadenceWindowSeconds, city.Clock));
        long? endingRemaining = city.ActiveResearch?.EndsAt is long endAt ? Math.Max(0, endAt - city.Clock) : null;

        return new FirstSessionResult(
            city,
            recorder,
            firstRewardAt,
            chapter1CompletedAt,
            recorder.FirstCoinsAt,
            firstCourierAt,
            events,
            maxGap,
            endingRemaining,
            minPurse);
    }

    /// <summary>Executes one scripted new-player decision tick following Chapter 1 and early Chapter 2.</summary>
    private static void ActForFirstSession(Turn turn, bool chapter1Done)
    {
        CityState city = turn.City;
        GameContent content = turn.Content;

        // Step 1: Name the town shortly after opening.
        if (!city.Chronicle.TownNamed && city.Clock >= _nameTownAtSecond)
        {
            turn.Actions.RenameTown("Oakford");
        }

        // Step 2: Core Chapter 1 buildings in goal order.
        TryPlaceIfMissing(turn, "house", 1);
        if (HasActiveOrBuilding(city, "house", 1))
        {
            TryPlaceIfMissing(turn, "woodcutter", 1);
        }

        if (HasActiveOrBuilding(city, "woodcutter", 1))
        {
            TryPlaceIfMissing(turn, "scriptorium", 1);
        }

        // Step 3: Start trade_charter as soon as Scriptorium is active.
        var tradeCharter = new ResearchId("trade_charter");
        if (city.ActiveResearch == null
            && !city.CompletedResearch.Contains(tradeCharter)
            && content.TryGetResearch(tradeCharter, out _))
        {
            turn.Actions.StartResearch(tradeCharter);
        }

        // Step 4: Build Sawmill (for planks) and a second Cottage so workers cover Woodcutter + Sawmill + Trading Post + delivery.
        if (HasActiveOrBuilding(city, "scriptorium", 1))
        {
            TryPlaceIfMissing(turn, "house", 2);
            TryPlaceIfMissing(turn, "sawmill", 1);
        }

        // Step 5: Once trade_charter is unlocked, place Trading Post (for c1_first_coins).
        if (city.CompletedResearch.Contains(tradeCharter))
        {
            TryPlaceIfMissing(turn, "trading_post", 1);
        }

        // Step 6: Once Chapter 2 opens, place Courier Station (for c2_courier_station).
        if (chapter1Done)
        {
            TryPlaceIfMissing(turn, "courier_station", 1);
        }

        // Step 7: Once trade_charter is done, start the first affordable long research (> 15 min) so the session ends with a return hook.
        if (city.ActiveResearch == null && city.CompletedResearch.Contains(tradeCharter))
        {
            foreach (ResearchDefinition research in content.Research)
            {
                if (research.DurationSeconds > _longResearchThresholdSeconds
                    && !city.CompletedResearch.Contains(research.Id)
                    && turn.Actions.StartResearch(research.Id))
                {
                    break;
                }
            }
        }
    }

    /// <summary>Places a building of <paramref name="typeId"/> if fewer than <paramref name="targetCount"/> exist and a builder is free.</summary>
    private static void TryPlaceIfMissing(Turn turn, string typeId, int targetCount)
    {
        var id = new BuildingTypeId(typeId);
        if (!turn.Content.TryGetBuilding(id, out BuildingDefinition? definition))
        {
            return;
        }

        if (Construction.Count(turn, definition) >= targetCount || !turn.HasFreeBuilder())
        {
            return;
        }

        if (turn.City.Purse < turn.CoinsOf(definition.Cost))
        {
            return;
        }

        (int X, int Y)? tile = FindBestTile(turn.City, turn.Content, definition);
        if (tile.HasValue)
        {
            turn.Actions.Place(definition.Id, tile.Value.X, tile.Value.Y);
        }
    }

    /// <summary>Finds a valid open ground tile for <paramref name="definition"/>, preferring tiles close to existing buildings.</summary>
    private static (int X, int Y)? FindBestTile(CityState city, GameContent content, BuildingDefinition definition)
    {
        (int X, int Y)? best = null;
        int bestDistance = int.MaxValue;
        int anchorX = city.Buildings.Count > 0 ? city.Buildings[0].X : content.Rules.GridWidth / 2;
        int anchorY = city.Buildings.Count > 0 ? city.Buildings[0].Y : content.Rules.GridHeight / 2;

        for (int y = 0; y < content.Rules.GridHeight; y++)
        {
            for (int x = 0; x < content.Rules.GridWidth; x++)
            {
                if (CityQueries.TileAt(city, x, y) != TileContent.Ground
                    || !CityQueries.IsLandOpen(city, content, x, y)
                    || CityQueries.SiteError(content, definition, x, y).HasValue)
                {
                    continue;
                }

                int distance = Math.Abs(x - anchorX) + Math.Abs(y - anchorY);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = (x, y);
                }
            }
        }

        return best;
    }

    /// <summary>Returns whether at least <paramref name="count"/> buildings of <paramref name="typeId"/> exist in any phase.</summary>
    private static bool HasActiveOrBuilding(CityState city, string typeId, int count) =>
        city.Buildings.Count(b => b.TypeId.Value == typeId) >= count;

    /// <summary>Computes the longest gap between consecutive completion events inside <c>[0, windowSeconds]</c>.</summary>
    private static long ComputeMaxGap(IReadOnlyList<(long At, string Kind)> events, long windowSeconds)
    {
        long previous = 0;
        long maxGap = 0;
        foreach ((long at, _) in events)
        {
            if (at > windowSeconds)
            {
                break;
            }

            maxGap = Math.Max(maxGap, at - previous);
            previous = at;
        }

        maxGap = Math.Max(maxGap, windowSeconds - previous);
        return maxGap;
    }
}
