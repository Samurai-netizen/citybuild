#nullable enable

using System.Globalization;
using CityBuilder.Client.Presentation.Localization;

namespace CityBuilder.Client.Presentation.Connection
{
    /// <summary>
    /// Words how long ago the client last got a snapshot from the server (M0-55): <c>just now</c> / <c>только что</c>, <c>45s ago</c>,
    /// <c>3m ago</c>, <c>2h 5m ago</c>. Coarse units follow <see cref="Loc.CurrentLanguage"/> and never the machine's culture.
    /// </summary>
    public static class SyncAgeText
    {
        /// <summary>Seconds in a minute: unit of time, not a game number.</summary>
        private const long SecondsPerMinute = 60;

        /// <summary>Seconds in an hour.</summary>
        private const long SecondsPerHour = 3600;

        /// <summary>Under this many seconds the age is <c>just now</c>: a poll or a command answer is that fresh.</summary>
        private const long JustNowSeconds = 5;

        /// <summary>The age of a snapshot received <paramref name="seconds"/> ago; a negative span counts as zero.</summary>
        public static string Format(long seconds)
        {
            if (seconds < JustNowSeconds)
            {
                return Loc.Get("time.just_now");
            }

            if (seconds < SecondsPerMinute)
            {
                return Loc.Format("time.ago", Number(seconds) + Loc.Get("time.unit.s"));
            }

            if (seconds < SecondsPerHour)
            {
                return Loc.Format("time.ago", Number(seconds / SecondsPerMinute) + Loc.Get("time.unit.m"));
            }

            long hours = seconds / SecondsPerHour;
            long minutes = seconds % SecondsPerHour / SecondsPerMinute;
            string span = Number(hours) + Loc.Get("time.unit.h")
                + (minutes == 0 ? string.Empty : " " + Number(minutes) + Loc.Get("time.unit.m"));
            return Loc.Format("time.ago", span);
        }

        /// <summary>Plain digits.</summary>
        private static string Number(long value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
