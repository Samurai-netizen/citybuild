#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.WelcomeBack;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Map;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Audio
{
    /// <summary>
    /// Bridges <see cref="CommandSender"/> outcomes and <see cref="ClientCityStore"/> snapshot diffs into
    /// canonical <see cref="SoundMap"/> SFX ids (M1-08 part A). Suppresses burst completion audio on the initial
    /// snapshot and on welcome-back settlements spanning five minutes or more.
    /// </summary>
    public sealed class AudioEventBridge : IDisposable
    {
        /// <summary>Command sender being observed.</summary>
        private readonly CommandSender _sender;

        /// <summary>City snapshot store being observed.</summary>
        private readonly ClientCityStore _store;

        /// <summary>Loaded game content used to inspect land-unlock, charter research, and terrain.</summary>
        private readonly GameContent _content;

        /// <summary>Callback invoked with each canonical sound id to play.</summary>
        private readonly Action<string> _playSound;

        /// <summary>Whether at least one snapshot has been observed.</summary>
        private bool _hasBaseline;

        /// <summary>Purse balance from the previous snapshot.</summary>
        private long _lastPurse;

        /// <summary>Building assigned-worker counts from the previous snapshot keyed by building id.</summary>
        private readonly Dictionary<int, int> _lastBuildingWorkers = new Dictionary<int, int>();

        /// <summary>Completed Chronicle goal ids from the previous snapshot.</summary>
        private readonly HashSet<GoalId> _lastCompletedGoals = new HashSet<GoalId>();

        /// <summary>Open Chronicle chapter number from the previous snapshot.</summary>
        private int _lastOpenChapter;

        /// <summary>Whether a caravan was present in the previous snapshot.</summary>
        private bool _lastHadCaravan;

        /// <summary>Active board order numbers from the previous snapshot.</summary>
        private readonly HashSet<long> _lastOrderNumbers = new HashSet<long>();

        /// <summary>Resting courier count from the previous snapshot.</summary>
        private int _lastRestingCouriers;

        /// <summary>Whether <see cref="Dispose"/> has run.</summary>
        private bool _disposed;

        /// <summary>Creates the bridge and subscribes to command and snapshot events.</summary>
        /// <param name="sender">Command sender to observe.</param>
        /// <param name="store">City snapshot store to diff.</param>
        /// <param name="content">Loaded game content (used for land-unlock research and charter checks).</param>
        /// <param name="playSound">Callback invoked with each canonical sound id to play.</param>
        public AudioEventBridge(
            CommandSender sender,
            ClientCityStore store,
            GameContent content,
            Action<string> playSound)
        {
            _sender = sender ?? throw new ArgumentNullException(nameof(sender));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _playSound = playSound ?? throw new ArgumentNullException(nameof(playSound));
            _sender.Completed += OnCommandCompleted;
            _store.SnapshotChanged += OnSnapshotChanged;
        }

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

        /// <summary>Plays a sound for a completed command outcome.</summary>
        private void OnCommandCompleted(CommandOutcome outcome)
        {
            if (outcome.Kind == CommandOutcomeKind.Failed)
            {
                _playSound(SoundMap.ForEvent(AudioEventKind.CommandError));
                return;
            }

            if (outcome.Kind != CommandOutcomeKind.Succeeded)
            {
                return;
            }

            if (outcome.Intent.Kind == CommandKind.AssignWorkers
                && _lastBuildingWorkers.TryGetValue(outcome.Intent.BuildingId, out int previousWorkers))
            {
                AudioEventKind kind = outcome.Intent.Workers < previousWorkers
                    ? AudioEventKind.WorkerRemoved
                    : AudioEventKind.WorkerAssigned;
                _playSound(SoundMap.ForEvent(kind));
                return;
            }

            if (outcome.Intent.Kind == CommandKind.PlaceRoads && HasWaterTile(outcome.Intent.Tiles))
            {
                _playSound(SoundMap.ForEvent(AudioEventKind.BridgePlaced));
                return;
            }

            _playSound(SoundMap.ForCommandSuccess(outcome.Intent.Kind));
        }

        /// <summary>Diffs the incoming snapshot against the baseline and emits sounds for newly completed events.</summary>
        private void OnSnapshotChanged()
        {
            CitySnapshot? snapshot = _store.Snapshot;
            if (snapshot == null)
            {
                return;
            }

            CityState city = snapshot.CopyCity();
            bool suppressBurst = !_hasBaseline
                || (snapshot.Settlement != null && snapshot.Settlement.ElapsedSeconds >= WelcomeBackModel.ThresholdSeconds);

            if (!suppressBurst)
            {
                EmitSettlementAudio(snapshot, city);
            }

            RecordBaseline(snapshot, city);
        }

        /// <summary>Emits sound effects for transitions between the previous baseline and <paramref name="snapshot"/>.</summary>
        private void EmitSettlementAudio(CitySnapshot snapshot, CityState city)
        {
            SettlementSummary? summary = snapshot.Settlement;
            if (summary != null)
            {
                foreach (int buildingId in summary.CompletedBuildings)
                {
                    int level = FindBuildingLevel(city, buildingId);
                    _playSound(SoundMap.ForEvent(level > 1 ? AudioEventKind.UpgradeCompleted : AudioEventKind.BuildingCompleted));
                }

                foreach (ResearchId researchId in summary.CompletedResearch)
                {
                    _playSound(SoundMap.ForEvent(AudioEventKind.ResearchCompleted));
                    if (HasResearchEffect<OpenLandEffect>(researchId))
                    {
                        _playSound(SoundMap.ForEvent(AudioEventKind.LandOpened));
                    }

                    if (HasResearchEffect<GrantCharterEffect>(researchId))
                    {
                        _playSound(SoundMap.ForEvent(AudioEventKind.CharterEarned));
                    }
                }

                if (summary.Delivered.Count > 0)
                {
                    _playSound(SoundMap.ForEvent(AudioEventKind.GoodsDelivered));
                }
            }

            if (city.Purse > _lastPurse)
            {
                _playSound(SoundMap.ForEvent(AudioEventKind.CoinGained));
            }
            else if (city.Purse < _lastPurse)
            {
                _playSound(SoundMap.ForEvent(AudioEventKind.CoinSpent));
            }

            int restingNow = CountRestingCouriers(city);
            if (restingNow > _lastRestingCouriers)
            {
                _playSound(SoundMap.ForEvent(AudioEventKind.CourierRested));
            }

            if (snapshot.Chronicle != null)
            {
                if (_lastOpenChapter > 0 && snapshot.Chronicle.OpenChapter > _lastOpenChapter)
                {
                    _playSound(SoundMap.ForEvent(AudioEventKind.ChapterCompleted));
                    _playSound(SoundMap.ForEvent(AudioEventKind.ChapterOpened));
                }

                foreach (GoalProgress goal in snapshot.Chronicle.Goals)
                {
                    if (goal.IsCompleted && !_lastCompletedGoals.Contains(goal.Id))
                    {
                        _playSound(SoundMap.ForEvent(AudioEventKind.GoalCompleted));
                    }
                }
            }

            if (snapshot.Orders != null)
            {
                bool hasCaravan = snapshot.Orders.Caravan != null;
                if (hasCaravan && !_lastHadCaravan)
                {
                    _playSound(SoundMap.ForEvent(AudioEventKind.CaravanArrived));
                }

                foreach (OrderSlot slot in snapshot.Orders.Slots)
                {
                    if (slot.Order != null && !_lastOrderNumbers.Contains(slot.Order.Number))
                    {
                        _playSound(SoundMap.ForEvent(AudioEventKind.OrderAppeared));
                    }
                }
            }
        }

        /// <summary>Updates stored baseline values from <paramref name="snapshot"/> and <paramref name="city"/>.</summary>
        private void RecordBaseline(CitySnapshot snapshot, CityState city)
        {
            _hasBaseline = true;
            _lastPurse = city.Purse;
            _lastRestingCouriers = CountRestingCouriers(city);

            _lastBuildingWorkers.Clear();
            foreach (Building building in city.Buildings)
            {
                _lastBuildingWorkers[building.Id] = building.AssignedWorkers;
            }

            _lastCompletedGoals.Clear();
            _lastOpenChapter = snapshot.Chronicle?.OpenChapter ?? _lastOpenChapter;
            if (snapshot.Chronicle != null)
            {
                foreach (GoalProgress goal in snapshot.Chronicle.Goals)
                {
                    if (goal.IsCompleted)
                    {
                        _lastCompletedGoals.Add(goal.Id);
                    }
                }
            }

            _lastHadCaravan = snapshot.Orders?.Caravan != null;
            _lastOrderNumbers.Clear();
            if (snapshot.Orders != null)
            {
                foreach (OrderSlot slot in snapshot.Orders.Slots)
                {
                    if (slot.Order != null)
                    {
                        _lastOrderNumbers.Add(slot.Order.Number);
                    }
                }
            }
        }

        /// <summary>Returns whether any road tile in <paramref name="tiles"/> sits on water (a bridge).</summary>
        private bool HasWaterTile(IReadOnlyList<RoadTileRequestDto> tiles)
        {
            if (_content.Map == null)
            {
                return false;
            }

            for (int i = 0; i < tiles.Count; i++)
            {
                RoadTileRequestDto tile = tiles[i];
                if (_content.Map.TerrainAt(tile.X, tile.Y) == CityBuilder.Simulation.Content.Terrain.Water)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Returns the current level of building <paramref name="buildingId"/> in <paramref name="city"/>.</summary>
        private static int FindBuildingLevel(CityState city, int buildingId)
        {
            foreach (Building building in city.Buildings)
            {
                if (building.Id == buildingId)
                {
                    return building.Level;
                }
            }

            return 1;
        }

        /// <summary>Counts how many couriers are currently resting in <paramref name="city"/>.</summary>
        private static int CountRestingCouriers(CityState city)
        {
            int count = 0;
            foreach (Courier courier in city.Couriers)
            {
                if (courier.State == CourierState.Resting)
                {
                    count++;
                }
            }

            return count;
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
