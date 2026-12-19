#nullable enable

using System;

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Interpolates a displayed integer HUD counter smoothly toward its authoritative target value without altering game state (M1-08 part B).
    /// </summary>
    public sealed class CounterTicker
    {
        /// <summary>Animation duration in seconds.</summary>
        private readonly double _durationSeconds;

        /// <summary>Starting integer value of the current animation.</summary>
        private long _startValue;

        /// <summary>Elapsed time in the current animation, in seconds.</summary>
        private double _elapsedSeconds;

        /// <summary>Creates a ticker with the given animation duration.</summary>
        /// <param name="durationSeconds">Seconds to animate from current value to target.</param>
        public CounterTicker(double durationSeconds)
        {
            _durationSeconds = Math.Max(0.01, durationSeconds);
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
            _startValue = value;
            Current = value;
            Target = value;
            _elapsedSeconds = 0.0;
            IsAnimating = false;
        }

        /// <summary>Sets a new target value to animate toward.</summary>
        /// <param name="target">Authoritative target value.</param>
        public void SetTarget(long target)
        {
            if (target == Target)
            {
                return;
            }

            if (target == Current)
            {
                Target = target;
                IsAnimating = false;
                return;
            }

            _startValue = Current;
            Target = target;
            _elapsedSeconds = 0.0;
            IsAnimating = true;
        }

        /// <summary>Advances the animation by <paramref name="deltaSeconds"/>.</summary>
        /// <param name="deltaSeconds">Elapsed frame time in seconds.</param>
        public void Tick(double deltaSeconds)
        {
            if (!IsAnimating || deltaSeconds <= 0.0)
            {
                return;
            }

            _elapsedSeconds += deltaSeconds;
            if (_elapsedSeconds >= _durationSeconds)
            {
                Current = Target;
                IsAnimating = false;
                return;
            }

            double t = _elapsedSeconds / _durationSeconds;
            double eased = 1.0 - (1.0 - t) * (1.0 - t);
            Current = _startValue + (long)Math.Round((Target - _startValue) * eased);
        }
    }
}
