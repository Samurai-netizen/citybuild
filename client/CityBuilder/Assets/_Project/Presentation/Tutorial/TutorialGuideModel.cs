#nullable enable

using System;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Tutorial
{
    /// <summary>The four Era I council advisors who speak in the tutorial and Chronicle (core-instructions/32-era1-names.md).</summary>
    public enum AdvisorId
    {
        /// <summary>Master Gordon, master builder.</summary>
        Builder,

        /// <summary>Agatha, merchant.</summary>
        Merchant,

        /// <summary>Brother Ambrose, scribe.</summary>
        Scribe,

        /// <summary>Wat Swiftfoot, courier master.</summary>
        Courier,
    }

    /// <summary>Expression variant for an advisor portrait (AR-M1-10).</summary>
    public enum AdvisorMood
    {
        /// <summary>Default calm expression for guidance.</summary>
        Calm,

        /// <summary>Glad expression when a goal or milestone is ready.</summary>
        Glad,
    }

    /// <summary>Which Chapter 1 tutorial step the snapshot currently calls for (M1-10 part B).</summary>
    public enum TutorialStepId
    {
        /// <summary>Tutorial is inactive (finished, skipped, or content has no chapters).</summary>
        None,

        /// <summary>Name the town (<c>c1_name_town</c>).</summary>
        NameTown,

        /// <summary>Build the first Cottage (<c>c1_cottage</c>).</summary>
        BuildCottage,

        /// <summary>Build the first Woodcutter's Hut (<c>c1_woodcutter</c>).</summary>
        BuildWoodcutter,

        /// <summary>Produce logs at the Woodcutter's Hut (<c>c1_logs</c>).</summary>
        ProduceLogs,

        /// <summary>Build the Scriptorium (<c>c1_scriptorium</c>).</summary>
        BuildScriptorium,

        /// <summary>Research Trade Charter (<c>c1_trade_charter</c>).</summary>
        ResearchTradeCharter,

        /// <summary>Produce planks at the Sawmill (<c>c1_planks</c>).</summary>
        ProducePlanks,

        /// <summary>Earn first coins at the Trading Post (<c>c1_first_coins</c>).</summary>
        ProduceFirstCoins,

        /// <summary>At least one Chapter 1 goal is completed and waiting to be claimed.</summary>
        ClaimReward,
    }

    /// <summary>UI element the tutorial spotlight and pointer highlight for the current step.</summary>
    public enum TutorialSpotlightTarget
    {
        /// <summary>No spotlight.</summary>
        None,

        /// <summary>Town name / town book button.</summary>
        TownName,

        /// <summary>Build menu button.</summary>
        BuildButton,

        /// <summary>A building on the map (to open the inspector and assign workers or send goods).</summary>
        BuildingInspector,

        /// <summary>Research screen button.</summary>
        ResearchButton,

        /// <summary>Chronicle tracker button (to claim a ready reward).</summary>
        ChronicleButton,
    }

    /// <summary>
    /// Snapshot-driven tutorial guide view-model (M1-10 part B): derived solely from <see cref="GameContent"/>, <see cref="CityState"/>,
    /// <see cref="ChronicleSnapshot"/>, and the player's <c>tutorialSkipped</c> setting. Stores no step counter of its own, so killing the
    /// app at any step and returning always shows the exact right step. Ends permanently once Chapter 1 is claimed.
    /// Pure C#; no Unity objects.
    /// </summary>
    public sealed class TutorialGuideModel : IEquatable<TutorialGuideModel>
    {
        /// <summary>Resource path of the tutorial pointer icon (AR-M1-10).</summary>
        public const string PointerResourcePath = "UI/Icons/tutorial_pointer";

        /// <summary>Inactive sentinel model.</summary>
        public static TutorialGuideModel Inactive { get; } = new TutorialGuideModel(
            false,
            TutorialStepId.None,
            AdvisorId.Scribe,
            AdvisorMood.Calm,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            TutorialSpotlightTarget.None,
            false);

        /// <summary>Creates a guide model; use <see cref="Create"/>.</summary>
        private TutorialGuideModel(
            bool isActive,
            TutorialStepId step,
            AdvisorId advisor,
            AdvisorMood mood,
            string advisorName,
            string portraitResourcePath,
            string placeholderInitials,
            string line,
            string actionHint,
            string goalId,
            TutorialSpotlightTarget spotlight,
            bool isLineDismissed)
        {
            IsActive = isActive;
            Step = step;
            Advisor = advisor;
            Mood = mood;
            AdvisorName = advisorName;
            PortraitResourcePath = portraitResourcePath;
            PlaceholderInitials = placeholderInitials;
            Line = line;
            ActionHint = actionHint;
            GoalId = goalId;
            Spotlight = spotlight;
            IsLineDismissed = isLineDismissed;
        }

        /// <summary>Whether the tutorial guide is active for this snapshot.</summary>
        public bool IsActive { get; }

        /// <summary>Current Chapter 1 step.</summary>
        public TutorialStepId Step { get; }

        /// <summary>Which advisor is speaking.</summary>
        public AdvisorId Advisor { get; }

        /// <summary>Expression of the speaking advisor.</summary>
        public AdvisorMood Mood { get; }

        /// <summary>Localized name of the speaking advisor.</summary>
        public string AdvisorName { get; }

        /// <summary>Resources path for the advisor portrait PNG (<c>UI/Portraits/adv_&lt;advisor&gt;_&lt;mood&gt;</c>).</summary>
        public string PortraitResourcePath { get; }

        /// <summary>Single-letter initials shown on a square when the portrait texture is unavailable.</summary>
        public string PlaceholderInitials { get; }

        /// <summary>Localized advisor guidance sentence.</summary>
        public string Line { get; }

        /// <summary>Localized short action hint.</summary>
        public string ActionHint { get; }

        /// <summary>The stable Chronicle goal id, used to identify an exact reward or distinguish consecutive claims.</summary>
        public string GoalId { get; }

        /// <summary>Which UI control to highlight with the spotlight and pointer.</summary>
        public TutorialSpotlightTarget Spotlight { get; }

        /// <summary>Whether the player dismissed the advisor banner for the current step (non-blocking).</summary>
        public bool IsLineDismissed { get; }

        /// <summary>Whether the advisor banner should currently be visible.</summary>
        public bool ShowsBanner => IsActive && !IsLineDismissed;

        /// <summary>
        /// Derives the tutorial guide state purely from the current snapshot and settings.
        /// </summary>
        /// <param name="content">Loaded game content.</param>
        /// <param name="city">Current city state.</param>
        /// <param name="chronicle">Current Chronicle snapshot, or null if absent.</param>
        /// <param name="tutorialSkipped">Whether the player chose "Skip tutorial" in Settings.</param>
        /// <param name="dismissedStep">Transient step whose advisor line the player dismissed in this session.</param>
        /// <returns>The immutable guide model for this snapshot.</returns>
        public static TutorialGuideModel Create(
            GameContent content,
            CityState city,
            ChronicleSnapshot? chronicle,
            bool tutorialSkipped,
            TutorialStepId dismissedStep = TutorialStepId.None)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (city == null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            if (tutorialSkipped || content.Chapters.Count == 0 || chronicle == null || chronicle.OpenChapter == 0)
            {
                return Inactive;
            }

            ChapterDefinition? chapter1 = FindChapter(content, 1);
            if (chapter1 == null)
            {
                return Inactive;
            }

            // 1. If any Chapter 1 goal is completed and unclaimed, prompt the player to claim its reward.
            foreach (GoalDefinition goal in chapter1.Goals)
            {
                GoalProgress? progress = chronicle.Find(goal.Id);
                if (progress != null && progress.IsCompleted && !progress.IsClaimed)
                {
                    AdvisorId advisor = ParseAdvisor(goal.Advisor);
                    return Build(
                        TutorialStepId.ClaimReward,
                        advisor,
                        AdvisorMood.Glad,
                        Loc.Get("tutorial.step.claim_reward"),
                        Loc.Get("tutorial.hint.claim_reward"),
                        goal.Id.Value,
                        TutorialSpotlightTarget.ChronicleButton,
                        dismissedStep);
                }
            }

            // The server opens Chapter 2 on completion. Keep pending Chapter 1 claims actionable, then retire the guide.
            if (chronicle.OpenChapter != 1)
            {
                return Inactive;
            }

            // 2. Otherwise find the first incomplete Chapter 1 goal in content order.
            foreach (GoalDefinition goal in chapter1.Goals)
            {
                GoalProgress? progress = chronicle.Find(goal.Id);
                if (progress != null && progress.IsCompleted)
                {
                    continue;
                }

                return ForGoal(city, goal, dismissedStep);
            }

            // Every Chapter 1 goal is completed and claimed.
            return Inactive;
        }

        /// <summary>Builds the step model for an incomplete Chapter 1 goal using the city's live state.</summary>
        private static TutorialGuideModel ForGoal(CityState city, GoalDefinition goal, TutorialStepId dismissedStep)
        {
            AdvisorId advisor = ParseAdvisor(goal.Advisor);
            switch (goal.Id.Value)
            {
                case "c1_name_town":
                    return Build(
                        TutorialStepId.NameTown,
                        advisor,
                        AdvisorMood.Calm,
                        Loc.Get("tutorial.step.name_town"),
                        Loc.Get("tutorial.hint.name_town"),
                        goal.Id.Value,
                        TutorialSpotlightTarget.TownName,
                        dismissedStep);

                case "c1_cottage":
                    return Build(
                        TutorialStepId.BuildCottage,
                        advisor,
                        AdvisorMood.Calm,
                        Loc.Get("tutorial.step.build_cottage"),
                        Loc.Get("tutorial.hint.build_cottage"),
                        goal.Id.Value,
                        TutorialSpotlightTarget.BuildButton,
                        dismissedStep);

                case "c1_woodcutter":
                    return Build(
                        TutorialStepId.BuildWoodcutter,
                        advisor,
                        AdvisorMood.Calm,
                        Loc.Get("tutorial.step.build_woodcutter"),
                        Loc.Get("tutorial.hint.build_woodcutter"),
                        goal.Id.Value,
                        TutorialSpotlightTarget.BuildButton,
                        dismissedStep);

                case "c1_logs":
                {
                    bool woodcutterNeedsWorkers = HasUnstaffedBuiltBuilding(city, "woodcutter");
                    return Build(
                        TutorialStepId.ProduceLogs,
                        advisor,
                        AdvisorMood.Calm,
                        Loc.Get(woodcutterNeedsWorkers ? "tutorial.step.produce_logs" : "tutorial.step.produce_logs_running"),
                        Loc.Get(woodcutterNeedsWorkers ? "tutorial.hint.produce_logs" : "tutorial.hint.produce_logs_running"),
                        goal.Id.Value,
                        woodcutterNeedsWorkers ? TutorialSpotlightTarget.BuildingInspector : TutorialSpotlightTarget.None,
                        dismissedStep);
                }

                case "c1_scriptorium":
                    return Build(
                        TutorialStepId.BuildScriptorium,
                        advisor,
                        AdvisorMood.Calm,
                        Loc.Get("tutorial.step.build_scriptorium"),
                        Loc.Get("tutorial.hint.build_scriptorium"),
                        goal.Id.Value,
                        TutorialSpotlightTarget.BuildButton,
                        dismissedStep);

                case "c1_trade_charter":
                {
                    bool researching = city.ActiveResearch != null && city.ActiveResearch.Id.Value == "trade_charter";
                    if (researching && city.ActiveResearch!.IsPaused)
                    {
                        return Build(
                            TutorialStepId.ResearchTradeCharter,
                            advisor,
                            AdvisorMood.Calm,
                            Loc.Get("tutorial.step.staff_scriptorium"),
                            Loc.Get("tutorial.hint.staff_scriptorium"),
                            goal.Id.Value,
                            TutorialSpotlightTarget.BuildingInspector,
                            dismissedStep);
                    }

                    return Build(
                        TutorialStepId.ResearchTradeCharter,
                        advisor,
                        AdvisorMood.Calm,
                        Loc.Get(researching ? "tutorial.step.research_trade_charter_running" : "tutorial.step.research_trade_charter"),
                        Loc.Get(researching ? "tutorial.hint.research_trade_charter_running" : "tutorial.hint.research_trade_charter"),
                        goal.Id.Value,
                        researching ? TutorialSpotlightTarget.None : TutorialSpotlightTarget.ResearchButton,
                        dismissedStep);
                }

                case "c1_planks":
                {
                    bool hasSawmill = HasAnyBuilding(city, "sawmill");
                    return Build(
                        TutorialStepId.ProducePlanks,
                        advisor,
                        AdvisorMood.Calm,
                        Loc.Get(hasSawmill ? "tutorial.step.produce_planks" : "tutorial.step.produce_planks_build"),
                        Loc.Get(hasSawmill ? "tutorial.hint.produce_planks" : "tutorial.hint.produce_planks_build"),
                        goal.Id.Value,
                        hasSawmill ? TutorialSpotlightTarget.BuildingInspector : TutorialSpotlightTarget.BuildButton,
                        dismissedStep);
                }

                case "c1_first_coins":
                {
                    bool hasTradingPost = HasAnyBuilding(city, "trading_post");
                    return Build(
                        TutorialStepId.ProduceFirstCoins,
                        advisor,
                        AdvisorMood.Calm,
                        Loc.Get(hasTradingPost ? "tutorial.step.produce_coins" : "tutorial.step.produce_coins_build"),
                        Loc.Get(hasTradingPost ? "tutorial.hint.produce_coins" : "tutorial.hint.produce_coins_build"),
                        goal.Id.Value,
                        hasTradingPost ? TutorialSpotlightTarget.BuildingInspector : TutorialSpotlightTarget.BuildButton,
                        dismissedStep);
                }

                default:
                    return Inactive;
            }
        }

        /// <summary>Assembles a populated active <see cref="TutorialGuideModel"/>.</summary>
        private static TutorialGuideModel Build(
            TutorialStepId step,
            AdvisorId advisor,
            AdvisorMood mood,
            string line,
            string actionHint,
            string goalId,
            TutorialSpotlightTarget spotlight,
            TutorialStepId dismissedStep)
        {
            return new TutorialGuideModel(
                true,
                step,
                advisor,
                mood,
                AdvisorDisplayName(advisor),
                PortraitPath(advisor, mood),
                AdvisorInitials(advisor),
                line,
                actionHint,
                goalId,
                spotlight,
                dismissedStep == step);
        }

        /// <summary>Returns the registered character identity for a Chapter 1 speaker.</summary>
        public static string CharacterId(AdvisorId advisor) => advisor switch
        {
            AdvisorId.Builder => "builder",
            AdvisorId.Merchant => "merchant",
            AdvisorId.Courier => "courier",
            _ => "scribe",
        };

        /// <summary>Returns the original AR-M1-10 portrait path for callers that show a flat portrait.</summary>
        public static string PortraitPath(AdvisorId advisor, AdvisorMood mood)
        {
            string moodKey = mood == AdvisorMood.Glad ? "glad" : "calm";
            return "UI/Portraits/adv_" + CharacterId(advisor) + "_" + moodKey;
        }

        /// <summary>Returns the localized advisor name.</summary>
        public static string AdvisorDisplayName(AdvisorId advisor) => advisor switch
        {
            AdvisorId.Builder => Loc.Get("advisor.builder"),
            AdvisorId.Merchant => Loc.Get("advisor.merchant"),
            AdvisorId.Scribe => Loc.Get("advisor.scribe"),
            AdvisorId.Courier => Loc.Get("advisor.courier"),
            _ => Loc.Get("advisor.scribe"),
        };

        /// <summary>Returns the localized single-letter placeholder initial for an advisor.</summary>
        public static string AdvisorInitials(AdvisorId advisor) => advisor switch
        {
            AdvisorId.Builder => Loc.Get("advisor.initial.builder"),
            AdvisorId.Merchant => Loc.Get("advisor.initial.merchant"),
            AdvisorId.Scribe => Loc.Get("advisor.initial.scribe"),
            AdvisorId.Courier => Loc.Get("advisor.initial.courier"),
            _ => Loc.Get("advisor.initial.scribe"),
        };

        /// <summary>Maps a content advisor id string to <see cref="AdvisorId"/>.</summary>
        public static AdvisorId ParseAdvisor(string? advisorId) => advisorId switch
        {
            "builder" => AdvisorId.Builder,
            "merchant" => AdvisorId.Merchant,
            "courier" or "courier_master" => AdvisorId.Courier,
            _ => AdvisorId.Scribe,
        };

        /// <summary>Finds a chapter by number.</summary>
        private static ChapterDefinition? FindChapter(GameContent content, int number)
        {
            foreach (ChapterDefinition chapter in content.Chapters)
            {
                if (chapter.Number == number)
                {
                    return chapter;
                }
            }

            return null;
        }

        /// <summary>Returns whether the city has at least one building of <paramref name="typeId"/> in any phase.</summary>
        private static bool HasAnyBuilding(CityState city, string typeId)
        {
            foreach (Building building in city.Buildings)
            {
                if (building.TypeId.Value == typeId)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Returns whether a finished building of <paramref name="typeId"/> currently has 0 workers assigned.</summary>
        private static bool HasUnstaffedBuiltBuilding(CityState city, string typeId)
        {
            foreach (Building building in city.Buildings)
            {
                if (building.TypeId.Value == typeId
                    && building.Phase != BuildingPhase.Constructing
                    && building.Phase != BuildingPhase.Queued
                    && building.AssignedWorkers == 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <inheritdoc/>
        public bool Equals(TutorialGuideModel? other)
        {
            return other != null
                && IsActive == other.IsActive
                && Step == other.Step
                && Advisor == other.Advisor
                && Mood == other.Mood
                && AdvisorName == other.AdvisorName
                && PortraitResourcePath == other.PortraitResourcePath
                && PlaceholderInitials == other.PlaceholderInitials
                && Line == other.Line
                && ActionHint == other.ActionHint
                && GoalId == other.GoalId
                && Spotlight == other.Spotlight
                && IsLineDismissed == other.IsLineDismissed;
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => Equals(obj as TutorialGuideModel);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(IsActive, Step, Advisor, Mood, Line, Spotlight, IsLineDismissed);
    }
}
