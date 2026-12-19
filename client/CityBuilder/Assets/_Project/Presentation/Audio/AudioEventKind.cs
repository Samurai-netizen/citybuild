#nullable enable

namespace CityBuilder.Client.Presentation.Audio
{
    /// <summary>Every client-visible game event kind that plays a sound effect (M1-08 part A).</summary>
    public enum AudioEventKind
    {
        /// <summary>A new construction or upgrade started.</summary>
        BuildStarted,

        /// <summary>A new level-1 building finished construction.</summary>
        BuildingCompleted,

        /// <summary>An existing building finished upgrading to a higher level.</summary>
        UpgradeCompleted,

        /// <summary>A building was demolished.</summary>
        BuildingDemolished,

        /// <summary>A building was moved to another tile.</summary>
        BuildingMoved,

        /// <summary>A dirt or log road was placed or upgraded.</summary>
        RoadPlaced,

        /// <summary>A bridge over water was placed.</summary>
        BridgePlaced,

        /// <summary>A worker was assigned to a building.</summary>
        WorkerAssigned,

        /// <summary>A worker was removed from a building.</summary>
        WorkerRemoved,

        /// <summary>Coins were gained.</summary>
        CoinGained,

        /// <summary>Coins were spent.</summary>
        CoinSpent,

        /// <summary>Goods were delivered to a building or project.</summary>
        GoodsDelivered,

        /// <summary>A courier or trip worker was dispatched.</summary>
        CourierDispatched,

        /// <summary>A courier ran out of stamina and began resting.</summary>
        CourierRested,

        /// <summary>Couriers were re-energized.</summary>
        CourierWoke,

        /// <summary>A research node was started.</summary>
        ResearchStarted,

        /// <summary>A research node finished.</summary>
        ResearchCompleted,

        /// <summary>The active research was cancelled.</summary>
        ResearchCancelled,

        /// <summary>A Chronicle goal was completed.</summary>
        GoalCompleted,

        /// <summary>A Chronicle goal reward was claimed.</summary>
        RewardClaimed,

        /// <summary>A new Chronicle chapter opened.</summary>
        ChapterOpened,

        /// <summary>A Chronicle chapter was completed.</summary>
        ChapterCompleted,

        /// <summary>A new merchant order appeared on the order board.</summary>
        OrderAppeared,

        /// <summary>A merchant order or caravan order was fulfilled.</summary>
        OrderFulfilled,

        /// <summary>A merchant order was dismissed.</summary>
        OrderDismissed,

        /// <summary>The daily caravan arrived in town.</summary>
        CaravanArrived,

        /// <summary>A surveyed land area opened.</summary>
        LandOpened,

        /// <summary>A decoration was placed on the map.</summary>
        DecorationPlaced,

        /// <summary>The Town Charter goal was achieved.</summary>
        CharterEarned,

        /// <summary>A general informational notification arrived.</summary>
        Notification,

        /// <summary>A command failed or was rejected.</summary>
        CommandError,
    }
}
