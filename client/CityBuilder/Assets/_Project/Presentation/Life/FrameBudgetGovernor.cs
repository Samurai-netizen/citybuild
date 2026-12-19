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
        /// <summary>Exponential moving average smoothing weight applied to each new frame.</summary>
        private const float SmoothingAlpha = 0.1f;

        /// <summary>Configuration defining caps and hysteresis thresholds.</summary>
        private readonly LifeConfig _config;

        /// <summary>Current allowed ambient figure cap.</summary>
        private int _currentCap;

        /// <summary>Exponentially smoothed frame time in milliseconds.</summary>
        private float _smoothedFrameMs;

        /// <summary>Whether at least one valid frame has been recorded.</summary>
        private bool _hasSample;

        /// <summary>Consecutive frames with smoothed time above the slow threshold.</summary>
        private int _slowFrames;

        /// <summary>Consecutive frames with smoothed time below the fast threshold.</summary>
        private int _fastFrames;

        /// <summary>Creates a governor starting at <see cref="LifeConfig.MaxAmbientFigures"/>.</summary>
        /// <param name="config">Life configuration; null uses <see cref="LifeConfig.Default"/>.</param>
        public FrameBudgetGovernor(LifeConfig? config = null)
        {
            _config = config ?? LifeConfig.Default;
            _currentCap = _config.MaxAmbientFigures;
        }

        /// <summary>Current allowed ambient figure count, always in [<see cref="LifeConfig.MinAmbientFigures"/>, <see cref="LifeConfig.MaxAmbientFigures"/>].</summary>
        public int CurrentCap => _currentCap;

        /// <summary>Exponentially smoothed frame duration in milliseconds.</summary>
        public float SmoothedFrameMs => _smoothedFrameMs;

        /// <summary>Records one frame's duration in seconds and adjusts <see cref="CurrentCap"/> when sustained pressure is detected.</summary>
        /// <param name="deltaSeconds">Frame duration in seconds.</param>
        public void RecordFrame(float deltaSeconds)
        {
            if (deltaSeconds <= 0f || float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds))
            {
                return;
            }

            float frameMs = deltaSeconds * 1000f;
            if (!_hasSample)
            {
                _smoothedFrameMs = frameMs;
                _hasSample = true;
            }
            else
            {
                _smoothedFrameMs = _smoothedFrameMs + SmoothingAlpha * (frameMs - _smoothedFrameMs);
            }

            if (_smoothedFrameMs > _config.HighFrameThresholdMs)
            {
                _slowFrames++;
                _fastFrames = 0;
                if (_slowFrames >= _config.SlowFramesBeforeStepDown)
                {
                    _slowFrames = 0;
                    int next = _currentCap - _config.StepDownAmount;
                    _currentCap = next < _config.MinAmbientFigures ? _config.MinAmbientFigures : next;
                }
            }
            else if (_smoothedFrameMs < _config.LowFrameThresholdMs)
            {
                _fastFrames++;
                _slowFrames = 0;
                if (_fastFrames >= _config.FastFramesBeforeStepUp)
                {
                    _fastFrames = 0;
                    int next = _currentCap + _config.StepUpAmount;
                    _currentCap = next > _config.MaxAmbientFigures ? _config.MaxAmbientFigures : next;
                }
            }
            else
            {
                _slowFrames = 0;
                _fastFrames = 0;
            }
        }
    }
}
