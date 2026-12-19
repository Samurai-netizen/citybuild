#nullable enable

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Interpolates a displayed integer HUD counter smoothly toward its authoritative target value without altering game state (M1-08 part B).
    /// </summary>
    public sealed class CounterTicker
    {
        /// <summary>Creates a ticker with the given animation duration.</summary>
        /// <param name="durationSeconds">Seconds to animate from current value to target.</param>
        public CounterTicker(double durationSeconds)
        {
            _ = durationSeconds;
        }

        /// <summary>Currently displayed integer value.</summary>
        public long Current { get; private set; }

        /// <summary>Authoritative target integer value.</summary>
        public long Target { get; private set; }

        /// <summary>Whether the ticker is currently animating toward <see cref="Target"/>.</summary>
        public bool IsAnimating { get; private set; }

        /// <summary>Snaps both <see cref="Current"/> and <see cref="Target"/> to <paramref name="value"/> immediately.</summary>
        /// <param name="value">New value.</param>
        public void SetImmediate(long value)
        {
            Current = value;
            Target = value;
            IsAnimating = false;
        }

        /// <summary>Sets a new target value to animate toward.</summary>
        /// <param name="target">Authoritative target value.</param>
        public void SetTarget(long target)
        {
            // Stub for Red phase; implemented in Step 2.
            Target = target;
        }

        /// <summary>Advances the animation by <paramref name="deltaSeconds"/>.</summary>
        /// <param name="deltaSeconds">Elapsed frame time in seconds.</param>
        public void Tick(double deltaSeconds)
        {
            // Stub for Red phase; implemented in Step 2.
            _ = deltaSeconds;
        }
    }
}
