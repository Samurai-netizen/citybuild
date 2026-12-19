#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.WelcomeBack;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Observes <see cref="CommandSender"/> outcomes and <see cref="ClientCityStore"/> snapshots to enqueue exactly one
    /// celebration moment per finished event, collapsing welcome-back settlements into one summary (M1-08 part B).
    /// </summary>
    public sealed class MomentDetector : IDisposable
    {
        /// <summary>Command sender being observed.</summary>
        private readonly CommandSender _sender;

        /// <summary>City snapshot store being observed.</summary>
        private readonly ClientCityStore _store;

        /// <summary>Loaded game content used to inspect building names and research effects.</summary>
        private readonly GameContent _content;

        /// <summary>Destination queue for detected moments.</summary>
        private readonly MomentQueue _queue;

        /// <summary>Real-to-city time multiplier from content.</summary>
        private readonly int _timeScale;

        /// <summary>Whether at least one snapshot has been observed.</summary>
        private bool _hasBaseline;

        /// <summary>Purse balance from the previous snapshot.</summary>
        private long _lastPurse;

        /// <summary>Open Chronicle chapter number from the previous snapshot.</summary>
        private int _lastOpenChapter;

        /// <summary>Completed Chronicle goal ids from the previous snapshot.</summary>
        private readonly HashSet<GoalId> _lastCompletedGoals = new HashSet<GoalId>();

        /// <summary>Whether <see cref="Dispose"/> has run.</summary>
        private bool _disposed;

        /// <summary>Creates the detector and begins observing command and snapshot events.</summary>
        /// <param name="sender">Command sender to observe.</param>
        /// <param name="store">City snapshot store to diff.</param>
        /// <param name="content">Loaded game content.</param>
        /// <param name="queue">Queue receiving detected moments.</param>
        /// <param name="timeScale">Real-to-city time multiplier from content.</param>
        public MomentDetector(
            CommandSender sender,
            ClientCityStore store,
            GameContent content,
            MomentQueue queue,
            int timeScale = 1)
        {
            _sender = sender ?? throw new ArgumentNullException(nameof(sender));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _queue = queue ?? throw new ArgumentNullException(nameof(queue));
            _timeScale = Math.Max(1, timeScale);
            _sender.Completed += OnCommandCompleted;
            _store.SnapshotChanged += OnSnapshotChanged;
        }

        /// <summary>Raised when a building finishes constructing (<c>isUpgrade = false</c>) or upgrading (<c>isUpgrade = true</c>).</summary>
        public event Action<int, bool>? BuildingFinished;

        /// <summary>Raised when the player earns currency from a snapshot transition.</summary>
        public event Action<ItemId, long>? RewardEarned;

        /// <summary>Detaches event subscriptions.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _sender.Completed -= OnCommandCompleted;
            _store.SnapshotChanged -= OnSnapshotChanged;
        }

        /// <summary>Enqueues moments for order and caravan fulfilments confirmed by the server.</summary>
        private void OnCommandCompleted(CommandOutcome outcome)
        {
            if (outcome.Kind != CommandOutcomeKind.Succeeded || outcome.Intent.Kind != CommandKind.FulfilOrder)
            {
                return;
            }

            MomentConfig config = _queue.Config;
            bool isCaravan = outcome.Intent.OrderSlot == null;
            if (isCaravan)
            {
                _queue.Enqueue(new MomentItem(
                    MomentKind.CaravanFulfilled,
                    Loc.Get("moment.title.caravan"),
                    Loc.Get("moment.subtitle.caravan"),
                    config.GrandBannerDurationSeconds,
                    config.GrandInputBlockSeconds,
                    isGrand: true));
            }
            else
            {
                _queue.Enqueue(new MomentItem(
                    MomentKind.OrderFulfilled,
                    Loc.Get("moment.title.order"),
                    Loc.Get("moment.subtitle.order"),
                    config.BannerDurationSeconds));
            }
        }

        /// <summary>Diffs the incoming snapshot against the baseline and enqueues celebration moments.</summary>
        private void OnSnapshotChanged()
        {
            CitySnapshot? snapshot = _store.Snapshot;
            if (snapshot == null)
            {
                return;
            }

            CityState city = snapshot.CopyCity();
            SettlementSummary? summary = snapshot.Settlement;
            bool isWelcomeBack = summary != null && summary.ElapsedSeconds >= WelcomeBackModel.ThresholdSeconds * _timeScale;
            List<GoalId> newGoals = CollectNewGoals(summary, snapshot.Chronicle);
            bool chapterCompleted = _hasBaseline
                && _lastOpenChapter > 0
                && snapshot.Chronicle != null
                && snapshot.Chronicle.OpenChapter > _lastOpenChapter;

            if (isWelcomeBack)
            {
                int total = summary!.CompletedBuildings.Count
                    + summary.CompletedResearch.Count
                    + newGoals.Count
                    + (chapterCompleted ? 1 : 0);
                if (total > 0)
                {
                    _queue.Enqueue(new MomentItem(
                        MomentKind.WelcomeBackSummary,
                        Loc.Get("moment.title.welcome_back"),
                        Loc.Plural("moment.subtitle.welcome_back", total),
                        _queue.Config.GrandBannerDurationSeconds,
                        inputBlockSeconds: 0.0,
                        isGrand: true,
                        collapsedCount: total));
                }

                RecordBaseline(snapshot, city);
                return;
            }

            if (!_hasBaseline)
            {
                RecordBaseline(snapshot, city);
                return;
            }

            MomentConfig config = _queue.Config;
            if (summary != null)
            {
                foreach (int buildingId in summary.CompletedBuildings)
                {
                    Building? building = FindBuilding(city, buildingId);
                    bool isUpgrade = building != null && building.Level > 1;
                    string buildingName = building != null ? Loc.BuildingName(_content, building.TypeId) : string.Empty;
                    if (isUpgrade)
                    {
                        _queue.Enqueue(new MomentItem(
                            MomentKind.UpgradeCompleted,
                            Loc.Get("moment.title.upgrade"),
                            Loc.Format("moment.subtitle.upgrade", buildingName, building!.Level.ToString(CultureInfo.InvariantCulture)),
                            config.BannerDurationSeconds,
                            buildingId: buildingId));
                    }
                    else
                    {
                        _queue.Enqueue(new MomentItem(
                            MomentKind.BuildingCompleted,
                            Loc.Get("moment.title.building"),
                            Loc.Format("moment.subtitle.building", buildingName),
                            config.BannerDurationSeconds,
                            buildingId: buildingId));
                    }

                    BuildingFinished?.Invoke(buildingId, isUpgrade);
                }

                foreach (ResearchId researchId in summary.CompletedResearch)
                {
                    string researchName = Loc.ResearchName(_content, researchId);
                    if (HasResearchEffect<GrantCharterEffect>(researchId))
                    {
                        _queue.Enqueue(new MomentItem(
                            MomentKind.CharterEarned,
                            Loc.Get("moment.title.charter"),
                            Loc.Get("moment.subtitle.charter"),
                            config.GrandBannerDurationSeconds,
                            config.GrandInputBlockSeconds,
                            isGrand: true));
                    }
                    else if (HasResearchEffect<OpenLandEffect>(researchId))
                    {
                        _queue.Enqueue(new MomentItem(
                            MomentKind.LandOpened,
                            Loc.Get("moment.title.land_opened"),
                            researchName,
                            config.GrandBannerDurationSeconds,
                            config.GrandInputBlockSeconds,
                            isGrand: true));
                    }
                    else
                    {
                        _queue.Enqueue(new MomentItem(
                            MomentKind.ResearchCompleted,
                            Loc.Get("moment.title.research"),
                            researchName,
                            config.BannerDurationSeconds));
                    }
                }
            }

            foreach (GoalId goalId in newGoals)
            {
                _queue.Enqueue(new MomentItem(
                    MomentKind.GoalCompleted,
                    Loc.Get("moment.title.goal"),
                    string.Empty,
                    config.BannerDurationSeconds));
            }

            if (chapterCompleted && snapshot.Chronicle != null)
            {
                _queue.Enqueue(new MomentItem(
                    MomentKind.ChapterCompleted,
                    Loc.Get("moment.title.chapter"),
                    Loc.Format("moment.subtitle.chapter", snapshot.Chronicle.OpenChapter.ToString(CultureInfo.InvariantCulture)),
                    config.GrandBannerDurationSeconds,
                    config.GrandInputBlockSeconds,
                    isGrand: true));
            }

            if (city.Purse > _lastPurse)
            {
                ItemId? currency = FindCurrencyItem();
                if (currency.HasValue)
                {
                    RewardEarned?.Invoke(currency.Value, city.Purse - _lastPurse);
                }
            }

            RecordBaseline(snapshot, city);
        }

        /// <summary>Collects distinct newly completed goal ids from <paramref name="summary"/> and <paramref name="chronicle"/>.</summary>
        private List<GoalId> CollectNewGoals(SettlementSummary? summary, ChronicleSnapshot? chronicle)
        {
            var result = new List<GoalId>();
            var seen = new HashSet<GoalId>();

            if (summary != null)
            {
                foreach (GoalId goalId in summary.CompletedGoals)
                {
                    if (!_lastCompletedGoals.Contains(goalId) && seen.Add(goalId))
                    {
                        result.Add(goalId);
                    }
                }
            }

            if (chronicle != null)
            {
                foreach (GoalProgress goal in chronicle.Goals)
                {
                    if (goal.IsCompleted && !_lastCompletedGoals.Contains(goal.Id) && seen.Add(goal.Id))
                    {
                        result.Add(goal.Id);
                    }
                }
            }

            return result;
        }

        /// <summary>Stores baseline values from the latest snapshot.</summary>
        private void RecordBaseline(CitySnapshot snapshot, CityState city)
        {
            _hasBaseline = true;
            _lastPurse = city.Purse;
            _lastCompletedGoals.Clear();
            if (snapshot.Chronicle != null)
            {
                _lastOpenChapter = snapshot.Chronicle.OpenChapter;
                foreach (GoalProgress goal in snapshot.Chronicle.Goals)
                {
                    if (goal.IsCompleted)
                    {
                        _lastCompletedGoals.Add(goal.Id);
                    }
                }
            }
        }

        /// <summary>Finds a building by id in <paramref name="city"/>.</summary>
        private static Building? FindBuilding(CityState city, int buildingId)
        {
            foreach (Building building in city.Buildings)
            {
                if (building.Id == buildingId)
                {
                    return building;
                }
            }

            return null;
        }

        /// <summary>Returns the currency item id from loaded content, or null if none is defined.</summary>
        private ItemId? FindCurrencyItem()
        {
            foreach (ItemDefinition item in _content.Items)
            {
                if (item.IsCurrency)
                {
                    return item.Id;
                }
            }

            return null;
        }

        /// <summary>Returns whether <paramref name="researchId"/> grants a research effect of type <typeparamref name="TEffect"/>.</summary>
        private bool HasResearchEffect<TEffect>(ResearchId researchId) where TEffect : ResearchEffect
        {
            foreach (ResearchDefinition node in _content.Research)
            {
                if (node.Id != researchId)
                {
                    continue;
                }

                foreach (ResearchEffect effect in node.Effects)
                {
                    if (effect is TEffect)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
