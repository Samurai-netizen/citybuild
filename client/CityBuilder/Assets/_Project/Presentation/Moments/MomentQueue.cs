#nullable enable

using System;

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Sequential celebration moment queue (M1-08 part B). Ensures at most one moment is active at a time,
    /// inserts a brief gap between consecutive moments, and caps input blocking to <see cref="MomentConfig.MaxInputBlockSeconds"/>.
    /// </summary>
    public sealed class MomentQueue
    {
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
        public int PendingCount => 0;

        /// <summary>Total number of moments accepted since creation or last <see cref="Clear"/>.</summary>
        public int TotalEnqueued { get; private set; }

        /// <summary>Elapsed display time of <see cref="Active"/>, in seconds.</summary>
        public double ActiveElapsedSeconds { get; private set; }

        /// <summary>Remaining input-block time of <see cref="Active"/>, in seconds.</summary>
        public double RemainingInputBlockSeconds => 0.0;

        /// <summary>Whether the active moment currently blocks player input.</summary>
        public bool IsBlockingInput => false;

        /// <summary>Enqueues <paramref name="item"/> to play after all earlier moments.</summary>
        /// <param name="item">Moment to enqueue.</param>
        public void Enqueue(MomentItem item)
        {
            // Stub for Red phase; implemented in Step 2.
            _ = item;
            _ = MomentStarted;
            _ = MomentFinished;
            _ = Changed;
        }

        /// <summary>Advances the active moment or inter-moment gap by <paramref name="deltaSeconds"/>.</summary>
        /// <param name="deltaSeconds">Elapsed unscaled frame time in seconds.</param>
        public void Tick(double deltaSeconds)
        {
            // Stub for Red phase; implemented in Step 2.
            _ = deltaSeconds;
        }

        /// <summary>Dismisses the active moment immediately, clearing its input block.</summary>
        public void DismissActive()
        {
            // Stub for Red phase; implemented in Step 2.
        }

        /// <summary>Clears the active moment, pending queue, and counters.</summary>
        public void Clear()
        {
            Active = null;
            ActiveElapsedSeconds = 0.0;
            TotalEnqueued = 0;
        }
    }
}
