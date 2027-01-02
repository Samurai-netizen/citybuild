namespace CityBuilder.Infrastructure.Persistence.Rows;

/// <summary>
/// A row of <c>cities</c> (core-instructions/06-data-model.md): one player's city with its clock, era, purse and active research. The
/// engine's <c>CityState</c> is mapped from it and its child rows (M0-20); this class is not a Simulation type.
/// </summary>
public sealed class CityRow
{
    /// <summary><c>id</c>, the primary key; set by the application, not the database.</summary>
    public Guid Id { get; set; }

    /// <summary><c>player_id</c>: the owner (<see cref="PlayerRow"/>); unique, one city per player.</summary>
    public Guid PlayerId { get; set; }

    /// <summary><c>era</c>: the city's era number, 1 or more.</summary>
    public short Era { get; set; }

    /// <summary><c>clock_seconds</c>: the city clock in seconds, the time the engine has advanced the city to.</summary>
    public long ClockSeconds { get; set; }

    /// <summary><c>last_settled_unix</c>: the server time (Unix seconds) of the last settlement.</summary>
    public long LastSettledUnix { get; set; }

    /// <summary><c>last_seen_unix</c>: the server time (Unix seconds) of the player's last request that settled the city (CR-0008).</summary>
    public long LastSeenUnix { get; set; }

    /// <summary><c>next_building_id</c>: the id the next placed building gets.</summary>
    public int NextBuildingId { get; set; }

    /// <summary><c>purse</c>: the coins of the city, the currency, in no building (<c>04</c> section 16; CR-0008); never negative.</summary>
    public long Purse { get; set; }

    /// <summary><c>next_trip_id</c>: the id the next trip gets (CR-0008), 1 or more.</summary>
    public int NextTripId { get; set; } = 1;

    /// <summary><c>next_line_id</c>: the id the next delivery line gets (CR-0008 amendment 1), 1 or more.</summary>
    public int NextLineId { get; set; } = 1;

    /// <summary><c>next_queued_order</c>: the order the next queued construction or upgrade gets (CR-0013), 1 or more.</summary>
    public int NextQueuedOrder { get; set; } = 1;

    /// <summary><c>chronicle_chapter</c>: the Chronicle's open chapter, 0 until the first settle of content with chapters (M1-04).</summary>
    public short ChronicleChapter { get; set; }

    /// <summary><c>orders_fulfilled</c>: the trading-post orders the city has fulfilled, a Chronicle counter, 0 or more (M1-04; M1-05 counts them).</summary>
    public long OrdersFulfilled { get; set; }

    /// <summary><c>caravans_fulfilled</c>: the caravans the city has fulfilled, a Chronicle counter, 0 or more (M1-04; M1-05 counts them).</summary>
    public long CaravansFulfilled { get; set; }

    /// <summary><c>town_named</c>: whether the player has named the town, for the Chronicle (M1-04; M1-06 names it).</summary>
    public bool TownNamed { get; set; }

    /// <summary><c>town_name</c>: the town's name, at most 40 characters; null until the player names it (M1-06).</summary>
    public string? TownName { get; set; }

    /// <summary><c>order_seed</c>: the seed of the city's merchant orders, from its id (M1-05, decision 1).</summary>
    public long OrderSeed { get; set; }

    /// <summary><c>clock_origin_unix</c>: the Unix second at which the city clock was 0, for the caravan's daily hour (M1-05, decision 2).</summary>
    public long ClockOriginUnix { get; set; }

    /// <summary><c>orders_open</c>: whether the order board has opened (the first Trading Post was finished, M1-05).</summary>
    public bool OrdersOpen { get; set; }

    /// <summary><c>next_order_number</c>: the number the next board order gets, 1 or more (M1-05).</summary>
    public long NextOrderNumber { get; set; } = 1;

    /// <summary><c>next_caravan_at</c>: the city second the next caravan arrives; set exactly when the board is open (M1-05).</summary>
    public long? NextCaravanAt { get; set; }

    /// <summary><c>caravans_arrived</c>: how many caravans have arrived, 0 or more (M1-05).</summary>
    public long CaravansArrived { get; set; }

    /// <summary><c>research_id</c>: the research being done, or <see langword="null"/> when none is active.</summary>
    public string? ResearchId { get; set; }

    /// <summary><c>research_started_at</c>: the city clock second the active research started, or <see langword="null"/> (none, or it waits for goods).</summary>
    public long? ResearchStartedAt { get; set; }

    /// <summary><c>research_ends_at</c>: the projected city-clock completion second, or <see langword="null"/> when idle or waiting for goods or workers.</summary>
    public long? ResearchEndsAt { get; set; }

    /// <summary>The clock at which the last research staffing change took effect.</summary>
    public long? ResearchSegmentStartedAt { get; set; }

    /// <summary>The staffed research's full work requirement in worker-seconds.</summary>
    public long? ResearchTotalWork { get; set; }

    /// <summary>Work still required at the most recent staffing change, in worker-seconds.</summary>
    public long? ResearchRemainingWork { get; set; }

    /// <summary>Workers contributing since the research segment began.</summary>
    public int? ResearchWorkers { get; set; }

    /// <summary>The cutoff in city seconds for a research that began under the fixed timer.</summary>
    public long? ResearchLegacyUntil { get; set; }

    /// <summary><c>state_version</c>: raised by every write; the concurrency token, a second guard after the row lock (06).</summary>
    public long StateVersion { get; set; }

    /// <summary><c>research_speed_permille</c>: the active research work rate relative to normal.</summary>
    public int ResearchSpeedPermille { get; set; } = 1000;

    /// <summary><c>research_remaining_fraction</c>: the fractional worker-second outstanding at the segment start.</summary>
    public int ResearchRemainingFraction { get; set; }

    /// <summary><c>founding_state</c>: the pantry, prepared research, Charter and founding Chronicle counters.</summary>
    public string? FoundingState { get; set; }

    /// <summary><c>content_version</c>: the content version the city was last settled with.</summary>
    public string ContentVersion { get; set; } = string.Empty;

    /// <summary>Discovered tiles, the active queue and partial survey work as JSON.</summary>
    public string? Survey { get; set; }

    /// <summary><c>created_at</c>: when the city was created (UTC).</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary><c>updated_at</c>: when the city was last written (UTC).</summary>
    public DateTimeOffset UpdatedAt { get; set; }
}
