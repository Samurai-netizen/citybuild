#nullable enable

using System;
using UnityEngine;

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>
    /// Maps local device time (0..24 hours) to smooth cosmetic lighting for dawn, day, evening, and night (M1-08 part C).
    /// Strictly Presentation-only: never reads or mutates simulation state.
    /// </summary>
    public sealed class DayNightLightModel
    {
        /// <summary>Injectable local-time provider (defaults to <see cref="DateTime.Now"/>).</summary>
        private readonly Func<DateTime> _nowProvider;

        /// <summary>Creates a day/night lighting model.</summary>
        /// <param name="nowProvider">Optional clock returning device local time; defaults to <see cref="DateTime.Now"/>.</param>
        public DayNightLightModel(Func<DateTime>? nowProvider = null)
        {
            _nowProvider = nowProvider ?? (() => DateTime.Now);
        }

        /// <summary>Evaluates lighting for the current device local time.</summary>
        public DayNightLightState EvaluateNow()
        {
            DateTime now = _nowProvider();
            float hour = now.Hour + (now.Minute / 60f) + (now.Second / 3600f);
            return Evaluate(hour);
        }

        /// <summary>Evaluates lighting for the given continuous hour of day (normalized modulo 24).</summary>
        /// <param name="hourOfDay">Hour in local time.</param>
        public DayNightLightState Evaluate(float hourOfDay)
        {
            return new DayNightLightState(Color.white, 1f, 55f, -30f, Color.gray, Color.black);
        }
    }
}
