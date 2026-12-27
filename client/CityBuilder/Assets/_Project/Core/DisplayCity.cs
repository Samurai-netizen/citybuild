#nullable enable

using System;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Core
{
    /// <summary>
    /// The city the client shows between snapshots (<c>core-instructions/09-unity-client.md</c>, "Display prediction"): the shared engine run on
    /// a copy of the store's snapshot, up to the <see cref="DisplayClock"/>. Each prediction starts again from the snapshot, so it equals one
    /// <see cref="Simulator.Advance"/> of the whole time, as the server's next settlement will. A new snapshot replaces it at once. It decides
    /// nothing and is never sent anywhere. It runs with one <see cref="GameContent"/>, so when the content is replaced (M0-58) the owner calls
    /// <see cref="Dispose"/> and makes a new one: a disposed display city no longer listens to the store and keeps the city it last showed.
    /// </summary>
    public sealed class DisplayCity : IDisposable
    {
        /// <summary>The store whose snapshot it predicts from.</summary>
        private readonly ClientCityStore _store;

        /// <summary>The clock it predicts up to.</summary>
        private readonly DisplayClock _clock;

        /// <summary>The content the engine runs with.</summary>
        private readonly GameContent _content;

        /// <summary>Whether <see cref="Dispose"/> ran.</summary>
        private bool _disposed;

        /// <summary>The elapsed seconds of <see cref="Current"/>.</summary>
        private long _computedElapsedSeconds;

        /// <summary>Whether the engine refused the current snapshot; it is then shown as it is until the next one arrives.</summary>
        private bool _predictionFailed;

        /// <summary>Whether an event due since the authoritative snapshot calls for a city refresh.</summary>
        private bool _cityRefreshPending;

        /// <summary>Whether a refresh was already requested for the latest snapshot.</summary>
        private bool _cityRefreshRequested;

        /// <summary>Creates a display city and computes it when the store already has a snapshot.</summary>
        /// <param name="store">The store whose snapshot it predicts from.</param>
        /// <param name="clock">The clock it predicts up to, over the same store.</param>
        /// <param name="content">The content the engine runs with.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public DisplayCity(ClientCityStore store, DisplayClock clock, GameContent content)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _store.SnapshotChanged += OnSnapshotChanged;
            if (_store.Snapshot != null)
            {
                OnSnapshotChanged();
            }
        }

        /// <summary>Raised after <see cref="Current"/> was replaced.</summary>
        public event Action? Changed;

        /// <summary>
        /// Raised after a new snapshot replaced <see cref="Current"/>, with the city shown until then; not for the first snapshot. <see cref="Changed"/>
        /// has already been raised. For <see cref="PredictionWatch"/>: nothing a screen shows depends on it.
        /// </summary>
        public event Action<CityState>? SnapshotReplaced;

        /// <summary>The predicted city, or null before the first snapshot. It is replaced, not changed, by the next prediction: read it, don't keep it.</summary>
        public CityState? Current { get; private set; }

        /// <summary>
        /// Predicts again if a whole second has passed since the last prediction, otherwise does nothing, so calling it every frame costs a
        /// clock read and allocates nothing.
        /// </summary>
        /// <returns>True when <see cref="Current"/> was replaced.</returns>
        public bool Refresh()
        {
            if (Current == null || _predictionFailed || _disposed)
            {
                return false;
            }

            long elapsed = _clock.ElapsedSeconds;
            if (elapsed == _computedElapsedSeconds)
            {
                return false;
            }

            Predict(elapsed);
            return true;
        }

        /// <summary>Consumes a pending request to confirm a predicted goal or merchant refill.</summary>
        public bool TakeCityRefreshRequest()
        {
            if (_disposed || !_cityRefreshPending)
            {
                return false;
            }

            _cityRefreshPending = false;
            _cityRefreshRequested = true;
            return true;
        }

        /// <summary>Stops listening to the store (M0-58): the content this city runs with is being replaced, and the next snapshot is another content's. Safe to call twice.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _store.SnapshotChanged -= OnSnapshotChanged;
        }

        /// <summary>The store took a new snapshot: the prediction starts over from it, whatever it showed before.</summary>
        private void OnSnapshotChanged()
        {
            CityState? shown = Current;
            _predictionFailed = false;
            _cityRefreshPending = false;
            _cityRefreshRequested = false;
            Predict(_clock.ElapsedSeconds);
            if (shown != null)
            {
                SnapshotReplaced?.Invoke(shown);
            }
        }

        /// <summary>
        /// Replaces <see cref="Current"/> with a fresh copy of the snapshot advanced by <paramref name="elapsed"/> seconds. When the engine refuses
        /// the city (it names something this content doesn't know), the display must not take the game
        /// down: it logs the error once and shows the snapshot as it is.
        /// </summary>
        private void Predict(long elapsed)
        {
            CitySnapshot snapshot = _store.Snapshot!;
            CityState city = snapshot.CopyCity();
            try
            {
                SettlementReport report = Simulator.Advance(city, _content, elapsed);
                if (!_cityRefreshRequested && !_cityRefreshPending)
                {
                    _cityRefreshPending = ReachedMerchantRefill(snapshot, city.Clock)
                        || (snapshot.Chronicle != null && ReachedChronicleGoal(snapshot.Chronicle, city, report));
                }
            }
            catch (Exception exception) when (exception is InvalidOperationException || exception is ArgumentException || exception is OverflowException)
            {
                ClientLog.Error($"DisplayCity: cannot predict state version {snapshot.StateVersion} (content {snapshot.ContentVersion}): {exception.Message}");
                _predictionFailed = true;
                city = snapshot.CopyCity();
            }

            Current = city;
            _computedElapsedSeconds = elapsed;
            Changed?.Invoke();
        }

        /// <summary>Checks whether the displayed clock crossed an authoritative board refill deadline.</summary>
        private static bool ReachedMerchantRefill(CitySnapshot snapshot, long now)
        {
            if (snapshot.Orders == null)
            {
                return false;
            }

            foreach (OrderSlot slot in snapshot.Orders.Slots)
            {
                if (slot.RefillAt is long due && due > snapshot.Clock && due <= now)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Checks only goals that a predicted event could finish. The next server snapshot confirms their progress.</summary>
        private bool ReachedChronicleGoal(ChronicleSnapshot chronicle, CityState city, SettlementReport report)
        {
            bool finishedProject = report.CompletedBuildings.Count > 0 || report.CompletedResearch.Count > 0;
            if (!finishedProject && report.Produced.Count == 0)
            {
                return false;
            }

            foreach (GoalProgress progress in chronicle.Goals)
            {
                if (progress.IsCompleted || progress.Chapter != chronicle.OpenChapter || !_content.TryGetGoal(progress.Id, out GoalDefinition? goal))
                {
                    continue;
                }

                switch (goal.Condition.Kind)
                {
                    case GoalConditionKind.BuildingCount:
                    case GoalConditionKind.EveryTypeAtLevel:
                    case GoalConditionKind.ResearchDone:
                        if (finishedProject && ChronicleQueries.IsMet(city, _content, goal))
                        {
                            return true;
                        }

                        break;

                    case GoalConditionKind.Produced:
                        if (report.Produced.TryGetValue(goal.Condition.Item!.Value, out long produced)
                            && produced >= progress.Target - progress.Current)
                        {
                            return true;
                        }

                        break;
                }
            }

            return false;
        }
    }
}
