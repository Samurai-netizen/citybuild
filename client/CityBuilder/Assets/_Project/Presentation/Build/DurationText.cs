#nullable enable

using System.Globalization;
using System.Text;
using CityBuilder.Client.Presentation.Localization;

namespace CityBuilder.Client.Presentation.Build
{
    /// <summary>
    /// Words a span of whole seconds for a card: <c>2m 30s</c> / <c>2м 30с</c>, <c>45s</c>, <c>1h</c>, <c>1h 5m 10s</c>. Only the units
    /// that are not zero are shown, the largest unit is the hour, and the units follow <see cref="Loc.CurrentLanguage"/> rather than the
    /// machine's culture.
    /// </summary>
    public static class DurationText
    {
        /// <summary>Seconds in a minute: unit of time, not a game number.</summary>
        private const long SecondsPerMinute = 60;

        /// <summary>Seconds in an hour.</summary>
        private const long SecondsPerHour = 3600;

        /// <summary>Formats <paramref name="seconds"/>; zero and a negative span are <c>0s</c> / <c>0с</c>.</summary>
        public static string Format(long seconds)
        {
            string unitS = Loc.Get("time.unit.s");
            if (seconds <= 0)
            {
                return "0" + unitS;
            }

            long hours = seconds / SecondsPerHour;
            long minutes = seconds % SecondsPerHour / SecondsPerMinute;
            long rest = seconds % SecondsPerMinute;
            var text = new StringBuilder();
            Append(text, hours, Loc.Get("time.unit.h"));
            Append(text, minutes, Loc.Get("time.unit.m"));
            Append(text, rest, unitS);
            return text.ToString();
        }

        /// <summary>Adds <c>5m</c> to <paramref name="text"/> (after a space when it already has a part) unless the amount is zero.</summary>
        private static void Append(StringBuilder text, long amount, string unit)
        {
            if (amount == 0)
            {
                return;
            }

            if (text.Length > 0)
            {
                text.Append(' ');
            }

            text.Append(amount.ToString(CultureInfo.InvariantCulture)).Append(unit);
        }
    }
}
