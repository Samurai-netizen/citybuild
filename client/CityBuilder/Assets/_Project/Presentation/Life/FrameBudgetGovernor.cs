#nullable enable

using System;

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>
    /// Tracks smoothed frame duration and dynamically adjusts the effective ambient figure cap so town life stays inside the
    /// 30 fps frame budget (M1-08 part C). Zero heap allocations.
    /// </summary>
    public sealed class FrameBudgetGovernor
    {
        /// <summary>Configuration defining caps and hysteresis thresholds.</summary>
        private readonly LifeConfig _config;

        /// <summary>Creates a governor starting at <see cref="LifeConfig.MaxAmbientFigures"/>.</summary>
        /// <param name="config">Life configuration; null uses <see cref="LifeConfig.Default"/>.</param>
        public FrameBudgetGovernor(LifeConfig? config = null)
        {
            _config = config ?? LifeConfig.Default;
        }

        /// <summary>Current allowed ambient figure count, always in [<see cref="LifeConfig.MinAmbientFigures"/>, <see cref="LifeConfig.MaxAmbientFigures"/>].</summary>
        public int CurrentCap => _config.MaxAmbientFigures;

        /// <summary>Exponentially smoothed frame duration in milliseconds.</summary>
        public float SmoothedFrameMs => 0f;

        /// <summary>Records one frame's duration in seconds and adjusts <see cref="CurrentCap"/> when sustained pressure is detected.</summary>
        /// <param name="deltaSeconds">Frame duration in seconds.</param>
        public void RecordFrame(float deltaSeconds)
        {
            throw new NotImplementedException("M1-08 Part C stub.");
        }
    }
}
