namespace CityBuilder.Client.Net
{
    /// <summary>The commands a player can give (<c>05</c> Commands); one member for each <c>POST /commands/*</c> endpoint.</summary>
    public enum CommandKind
    {
        /// <summary><c>place-building</c>: build a type on a tile.</summary>
        PlaceBuilding,

        /// <summary><c>upgrade-building</c>: raise a building one level.</summary>
        UpgradeBuilding,

        /// <summary><c>assign-workers</c>: set a building's absolute worker count (the worker stepper).</summary>
        AssignWorkers,

        /// <summary>Replace a survey office queue.</summary>
        SetSurvey,

        /// <summary><c>start-research</c>: start a research node.</summary>
        StartResearch,

        /// <summary><c>start-trip</c>: send a free worker from a source store to a target building or project (CR-0008).</summary>
        StartTrip,

        /// <summary><c>place-roads</c>: place level-1 roads on one or more tiles (CR-0008).</summary>
        PlaceRoads,

        /// <summary><c>upgrade-roads</c>: raise one or more road tiles one level (CR-0008).</summary>
        UpgradeRoads,

        /// <summary><c>remove-roads</c>: remove one or more road tiles (CR-0008).</summary>
        RemoveRoads,

        /// <summary><c>set-route</c>: set or clear a courier slot's route (CR-0008).</summary>
        SetRoute,

        /// <summary><c>reenergize-couriers</c>: give every courier its full stamina again (CR-0008).</summary>
        ReenergizeCouriers,

        /// <summary><c>cancel-delivery</c>: cancel one delivery line of a courier, or all of its lines and its route (CR-0008 amendment 1).</summary>
        CancelDelivery,

        /// <summary><c>set-paused</c>: pause or resume a producer or a courier station (CR-0008 amendment 2).</summary>
        SetPaused,

        /// <summary><c>claim-goal-reward</c>: claim the reward of a completed Chronicle goal (M1-04).</summary>
        ClaimGoalReward,

        /// <summary><c>fulfil-order</c>: fulfil a board order or the caravan from a Trading Post (M1-05).</summary>
        FulfilOrder,

        /// <summary><c>dismiss-order</c>: send a board order away; its slot refills later (M1-05).</summary>
        DismissOrder,

        /// <summary><c>rename-city</c>: give the town a name (M1-06).</summary>
        RenameCity,

        /// <summary><c>move-building</c>: move a finished building to another tile, free (M1-06).</summary>
        MoveBuilding,

        /// <summary><c>demolish-building</c>: take a building down for a share of its coins (M1-06).</summary>
        DemolishBuilding,

        /// <summary><c>place-decoration</c>: put an owned decoration on a tile (M1-06).</summary>
        PlaceDecoration,

        /// <summary><c>put-away-decoration</c>: take a placed decoration back to the owned ones (M1-06).</summary>
        PutAwayDecoration,

        /// <summary><c>cancel-research</c>: stop the running research for a share of its coins (M1-06).</summary>
        CancelResearch,

        /// <summary>Restart the authenticated player's town after confirmation.</summary>
        RestartCity,

        /// <summary><c>set-stockpile</c>: sets the Trading Post's ordinary sale mode (CR-0028).</summary>
        SetStockpile,

        /// <summary>Applies the building's own eligible stock to its waiting upgrade.</summary>
        SupplyUpgradeFromLocalStock,
    }
}
