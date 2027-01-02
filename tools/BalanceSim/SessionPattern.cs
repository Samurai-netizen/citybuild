using System.Globalization;

namespace CityBuilder.BalanceSim;

/// <summary>
/// When the simulated player checks in (docs/how-to/run-balance-simulator.md → Check-in patterns).
/// Supports daily times, fixed intervals, <c>once a day</c> and named first-week presets.
/// The run starts at the first check-in: city clock 0 is that moment.
/// </summary>
public sealed class SessionPattern
{
    /// <summary>The seconds in a day.</summary>
    private const long _day = 86_400;

    /// <summary>Sorted check-in seconds after midnight for each distinct day in sequence. The last day repeats.</summary>
    private readonly long[][] _days;

    /// <summary>The seconds between check-ins for an interval pattern; 0 for patterns with times of day.</summary>
    private readonly long _interval;

    /// <summary>Creates a pattern; only <see cref="Parse"/> does.</summary>
    /// <param name="text">The pattern as written.</param>
    /// <param name="slug">The folder-safe name.</param>
    /// <param name="days">The daily check-in times, or empty for an interval pattern.</param>
    /// <param name="interval">The interval in seconds, or 0.</param>
    private SessionPattern(string text, string slug, long[][] days, long interval)
    {
        Text = text;
        Slug = slug;
        _days = days;
        _interval = interval;
    }

    /// <summary>The pattern as the user wrote it, trimmed.</summary>
    public string Text { get; }

    /// <summary>A name for folders and tables: <c>daily-0800-1300-2000</c>, <c>every-4h</c>, <c>every-90min</c>.</summary>
    public string Slug { get; }

    /// <summary>Whether the pattern supplies visit durations for the first week and beyond.</summary>
    internal bool UsesPresetLengths => _days.Length > 1;

    /// <summary>Reads a pattern.</summary>
    /// <param name="text">The text, for example <c>08:00,13:00,20:00 daily</c>, <c>every 4h</c>, <c>once a day</c> or <c>week1-standard</c>.</param>
    /// <returns>The pattern.</returns>
    /// <exception cref="FormatException">The pattern is unknown, a time is not <c>HH:MM</c> below 24:00, or an interval is not above 0.</exception>
    public static SessionPattern Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string trimmed = text.Trim();
        string lower = trimmed.ToLowerInvariant();
        if (lower == "once a day")
        {
            return Daily(trimmed, ["08:00"]);
        }

        if (lower.EndsWith(" daily", StringComparison.Ordinal))
        {
            string[] times = lower[..^" daily".Length].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            return Daily(trimmed, times);
        }

        if (lower.StartsWith("every ", StringComparison.Ordinal))
        {
            string amount = lower["every ".Length..].Replace(" ", string.Empty, StringComparison.Ordinal);
            (string unit, long seconds) = amount.EndsWith("min", StringComparison.Ordinal) ? ("min", 60L)
                : amount.EndsWith('h') ? ("h", 3_600L)
                : throw new FormatException($"The interval in \"{trimmed}\" needs a unit: h or min (for example \"every 4h\").");
            string number = amount[..^unit.Length];
            if (!long.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out long count) || count < 1)
            {
                throw new FormatException($"The interval in \"{trimmed}\" must be a whole number above 0.");
            }

            return new SessionPattern(trimmed, $"every-{count}{unit}", [], checked(count * seconds));
        }

        return lower switch
        {
            "week1-calm" => FirstWeek(trimmed, lower, [8, 10, 13, 17, 20], [8, 12, 16, 20], [8, 13, 20]),
            "week1-standard" => FirstWeek(trimmed, lower, [8, 10, 12, 15, 18, 20], [8, 11, 14, 17, 20], [8, 12, 16, 20]),
            "week1-engaged" => FirstWeek(trimmed, lower, [8, 10, 12, 14, 16, 18, 20], [8, 10, 12, 15, 18, 20], [8, 11, 14, 17, 20]),
            "week1-evening" => FirstWeek(trimmed, lower, [20], [8, 11, 14, 17, 20], [8, 12, 16, 20]),
            "week1-skip-day2" => FirstWeek(trimmed, lower, [8, 10, 12, 15, 18, 20], [], [8, 12, 16, 20]),
            "week1-away-48h" => FirstWeek(trimmed, lower, [8], [], [9, 12, 16, 20], [8, 12, 16, 20]),
            _ => throw new FormatException($"\"{trimmed}\" is not a check-in pattern. See --help for supported patterns."),
        };
    }

    /// <summary>The check-in start times on the city clock, ascending, below <paramref name="runSeconds"/>; the first is always 0.</summary>
    /// <param name="runSeconds">The length of the run.</param>
    /// <returns>The start times.</returns>
    public IReadOnlyList<long> Starts(long runSeconds)
    {
        var starts = new List<long>();
        if (_interval > 0)
        {
            for (long time = 0; time < runSeconds; time += _interval)
            {
                starts.Add(time);
            }

            return starts;
        }

        long first = _days[0][0];
        for (long day = 0; ; day++)
        {
            foreach (long timeOfDay in _days[Math.Min(day, _days.Length - 1)])
            {
                long time = (day * _day) + timeOfDay - first;
                if (time >= runSeconds)
                {
                    return starts;
                }

                starts.Add(time);
            }
        }
    }

    /// <summary>Returns the length of a visit, using the first-week durations for named presets.</summary>
    /// <param name="start">When the visit starts on the city clock, in seconds.</param>
    /// <param name="firstSeconds">The duration of the first visit for other patterns.</param>
    /// <param name="laterSeconds">The duration of later visits for other patterns.</param>
    internal long VisitSeconds(long start, long firstSeconds, long laterSeconds)
    {
        if (!UsesPresetLengths)
        {
            return start == 0 ? firstSeconds : laterSeconds;
        }

        long day = (start + _days[0][0]) / _day;
        return day switch
        {
            0 when start == 0 => 40 * 60,
            0 => 15 * 60,
            1 => 12 * 60,
            <= 4 => 10 * 60,
            _ => 8 * 60,
        };
    }

    /// <summary>Makes a named first-week schedule from the hours of the first, second and subsequent days.</summary>
    /// <param name="text">The pattern as written.</param>
    /// <param name="slug">The canonical preset name used in output paths.</param>
    /// <param name="hours">The ascending hours for each distinct day.</param>
    private static SessionPattern FirstWeek(string text, string slug, params int[][] hours) =>
        new(text, slug, hours.Select(day => day.Select(hour => hour * 3_600L).ToArray()).ToArray(), 0);

    /// <summary>Makes a daily pattern from its <c>HH:MM</c> times.</summary>
    /// <param name="text">The pattern as written.</param>
    /// <param name="times">The times.</param>
    /// <returns>The pattern.</returns>
    /// <exception cref="FormatException">There is no time, or one is not <c>HH:MM</c> below 24:00.</exception>
    private static SessionPattern Daily(string text, string[] times)
    {
        if (times.Length == 0)
        {
            throw new FormatException($"\"{text}\" names no time of day.");
        }

        long[] seconds = times.Select(time => ParseTime(text, time)).Distinct().Order().ToArray();
        string slug = "daily-" + string.Join('-', seconds.Select(value => (value / 3_600).ToString("00", CultureInfo.InvariantCulture)
            + (value % 3_600 / 60).ToString("00", CultureInfo.InvariantCulture)));
        return new SessionPattern(text, slug, [seconds], 0);
    }

    /// <summary>Reads one <c>HH:MM</c> time of day.</summary>
    /// <param name="text">The whole pattern, for the message.</param>
    /// <param name="time">The time.</param>
    /// <returns>Seconds after midnight.</returns>
    /// <exception cref="FormatException">The time is not <c>HH:MM</c> below 24:00.</exception>
    private static long ParseTime(string text, string time)
    {
        string[] parts = time.Split(':');
        if (parts.Length == 2
            && int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int hours)
            && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int minutes)
            && hours < 24 && minutes < 60 && parts[1].Length == 2)
        {
            return (hours * 3_600L) + (minutes * 60L);
        }

        throw new FormatException($"\"{time}\" in \"{text}\" is not a time of day (HH:MM, below 24:00).");
    }
}
