#nullable enable

namespace CityBuilder.Client.Presentation.Audio
{
    /// <summary>Cosmetic time-of-day period used to pick music and ambience tracks (M1-08).</summary>
    public enum TimeOfDayBand
    {
        /// <summary>Daytime (06:00–17:59 local time).</summary>
        Day,

        /// <summary>Evening (18:00–20:59 local time).</summary>
        Evening,

        /// <summary>Night (21:00–05:59 local time).</summary>
        Night,
    }

    /// <summary>Maps local device hours to <see cref="TimeOfDayBand"/> for cosmetic music and ambience (M1-08).</summary>
    public static class TimeOfDayClock
    {
        /// <summary>Returns the time-of-day band for <paramref name="hour"/> using the thresholds in <paramref name="config"/>.</summary>
        /// <param name="hour">Local hour (normalized modulo 24).</param>
        /// <param name="config">Optional config overriding hour thresholds; null uses <see cref="AudioConfig.Default"/>.</param>
        public static TimeOfDayBand BandForHour(int hour, AudioConfig? config = null)
        {
            AudioConfig cfg = config ?? AudioConfig.Default;
            int h = ((hour % 24) + 24) % 24;
            if (h >= cfg.DayStartHour && h < cfg.EveningStartHour)
            {
                return TimeOfDayBand.Day;
            }

            if (h >= cfg.EveningStartHour && h < cfg.NightStartHour)
            {
                return TimeOfDayBand.Evening;
            }

            return TimeOfDayBand.Night;
        }
    }
}
