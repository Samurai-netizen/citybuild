#nullable enable

using System;
using System.Collections.Generic;

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Sequential celebration moment queue (M1-08 part B). Ensures at most one moment is active at a time,
    /// inserts a brief gap between consecutive moments, and caps input blocking to <see cref="MomentConfig.MaxInputBlockSeconds"/>.
    /// </summary>
    public sealed class MomentQueue
    {
        /// <summary>Pending moments waiting to be displayed in FIFO order.</summary>
        private readonly Queue<MomentItem> _pending = new Queue<MomentItem>();

        /// <summary>Effective input-block duration for the active moment (already clamped to config).</summary>
        private double _activeBlockSeconds;

        /// <summary>Remaining gap duration before the next pending moment starts.</summary>
        private double _gapRemainingSeconds;

        /// <summary>Creates a queue using <paramref name="config"/>.</summary>
        /// <param name="config">Timing and input-block cap configuration.</param>
        public MomentQueue(MomentConfig config)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
        }

        /// <summary>Configuration governing durations, gaps, and input-block caps.</summary>
        public MomentConfig Config { get; }

        /// <summary>Raised when a new moment becomes active.</summary>
        public event Action<MomentItem>? MomentStarted;

        /// <summary>Raised when the active moment finishes or is dismissed.</summary>
        public event Action<MomentItem>? MomentFinished;

        /// <summary>Raised whenever active state or input-blocking changes.</summary>
        public event Action? Changed;

        /// <summary>Currently active moment, or null when idle or in the gap between moments.</summary>
        public MomentItem? Active { get; private set; }

        /// <summary>Number of moments waiting behind the active moment.</summary>
        public int PendingCount => _pending.Count;

        /// <summary>Total number of moments accepted since creation or last <see cref="Clear"/>.</summary>
        public int TotalEnqueued { get; private set; }

        /// <summary>Elapsed display time of <see cref="Active"/>, in seconds.</summary>
        public double ActiveElapsedSeconds { get; private set; }

        /// <summary>Remaining input-block time of <see cref="Active"/>, in seconds.</summary>
        public double RemainingInputBlockSeconds => Active == null ? 0.0 : Math.Max(0.0, _activeBlockSeconds - ActiveElapsedSeconds);

        /// <summary>Whether the active moment currently blocks player input.</summary>
        public bool IsBlockingInput => RemainingInputBlockSeconds > 0.0;

        /// <summary>Enqueues <paramref name="item"/> to play after all earlier moments.</summary>
        /// <param name="item">Moment to enqueue.</param>
        public void Enqueue(MomentItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            TotalEnqueued++;
            if (Active == null && _gapRemainingSeconds <= 0.0)
            {
                StartMoment(item);
            }
            else
            {
                _pending.Enqueue(item);
                Changed?.Invoke();
            }
        }

        /// <summary>Advances the active moment or inter-moment gap by <paramref name="deltaSeconds"/>.</summary>
        /// <param name="deltaSeconds">Elapsed unscaled frame time in seconds.</param>
        public void Tick(double deltaSeconds)
        {
            if (deltaSeconds <= 0.0)
            {
                return;
            }

            if (Active != null)
            {
                bool wasBlocking = IsBlockingInput;
                ActiveElapsedSeconds += deltaSeconds;
                if (ActiveElapsedSeconds >= Active.DurationSeconds)
                {
                    MomentItem finished = Active;
                    Active = null;
                    ActiveElapsedSeconds = 0.0;
                    _activeBlockSeconds = 0.0;
                    _gapRemainingSeconds = _pending.Count > 0 ? Math.Max(0.0, Config.GapBetweenMomentsSeconds) : 0.0;
                    MomentFinished?.Invoke(finished);
                    Changed?.Invoke();
                }
                else if (wasBlocking && !IsBlockingInput)
                {
                    Changed?.Invoke();
                }

                return;
            }

            if (_pending.Count == 0)
            {
                return;
            }

            _gapRemainingSeconds -= deltaSeconds;
            if (_gapRemainingSeconds <= 0.0)
            {
                _gapRemainingSeconds = 0.0;
                StartMoment(_pending.Dequeue());
            }
        }

        /// <summary>Dismisses the active moment immediately, clearing its input block.</summary>
        public void DismissActive()
        {
            if (Active == null)
            {
                return;
            }

            MomentItem finished = Active;
            Active = null;
            ActiveElapsedSeconds = 0.0;
            _activeBlockSeconds = 0.0;
            _gapRemainingSeconds = _pending.Count > 0 ? Math.Max(0.0, Config.GapBetweenMomentsSeconds) : 0.0;
            MomentFinished?.Invoke(finished);
            Changed?.Invoke();
        }

        /// <summary>Clears the active moment, pending queue, and counters.</summary>
        public void Clear()
        {
            Active = null;
            ActiveElapsedSeconds = 0.0;
            _activeBlockSeconds = 0.0;
            _gapRemainingSeconds = 0.0;
            _pending.Clear();
            TotalEnqueued = 0;
            Changed?.Invoke();
        }

        /// <summary>Activates <paramref name="item"/> with input blocking clamped to <see cref="MomentConfig.MaxInputBlockSeconds"/>.</summary>
        private void StartMoment(MomentItem item)
        {
            Active = item;
            ActiveElapsedSeconds = 0.0;
            double requestedBlock = Math.Max(0.0, item.InputBlockSeconds);
            _activeBlockSeconds = Math.Min(requestedBlock, Math.Max(0.0, Config.MaxInputBlockSeconds));
            MomentStarted?.Invoke(item);
            Changed?.Invoke();
        }
    }
}
