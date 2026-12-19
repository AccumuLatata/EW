namespace ElliottWave;

public enum WindowMode
{
    Chart,
    LastNBars,
    RegularSession,
}

/// <summary>
/// Chooses the bars the analyzer sees. The analyzer does not know the exchange.
/// </summary>
public static class SessionWindow
{
    public const int ChartCap = 5000;
    public const string ChartCapNotice = "Chart cap was hit.";

    public static IReadOnlyList<Bar> Select(
        IReadOnlyList<Bar> bars,
        WindowMode mode,
        TimeOnly sessionStart,
        TimeOnly sessionEnd,
        string timeZoneId,
        out string? notice)
    {
        ArgumentNullException.ThrowIfNull(bars);
        notice = null;
        IReadOnlyList<Bar> chosen = mode switch
        {
            WindowMode.Chart => Cap(bars, ref notice),
            WindowMode.RegularSession => InSession(bars, sessionStart, sessionEnd, timeZoneId, ref notice),
            _ => bars,
        };
        return Reindex(chosen);
    }

    public static bool LastBarIsForming(IReadOnlyList<Bar> loaded, IReadOnlyList<Bar> passedToAnalyzer)
    {
        ArgumentNullException.ThrowIfNull(loaded);
        ArgumentNullException.ThrowIfNull(passedToAnalyzer);
        if (loaded.Count == 0 || passedToAnalyzer.Count == 0)
            return false;
        return passedToAnalyzer[^1].TimeUtc == loaded[^1].TimeUtc;
    }

    public static IReadOnlyList<Bar> InSession(
        IReadOnlyList<Bar> bars,
        TimeOnly sessionStart,
        TimeOnly sessionEnd,
        string timeZoneId)
    {
        string? ignored = null;
        return InSession(bars, sessionStart, sessionEnd, timeZoneId, ref ignored);
    }

    private static IReadOnlyList<Bar> InSession(
        IReadOnlyList<Bar> bars,
        TimeOnly sessionStart,
        TimeOnly sessionEnd,
        string timeZoneId,
        ref string? notice)
    {
        ArgumentNullException.ThrowIfNull(bars);
        TimeZoneInfo? zone = Zone(timeZoneId);
        if (zone is null)
        {
            notice = "Session time zone was not found.";
            return bars;
        }
        var kept = new List<Bar>();
        foreach (Bar bar in bars)
        {
            DateTime local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(bar.TimeUtc, DateTimeKind.Utc), zone);
            var clock = TimeOnly.FromDateTime(local);
            if (InRange(clock, sessionStart, sessionEnd))
                kept.Add(bar);
        }

        return kept;
    }

    private static IReadOnlyList<Bar> Cap(IReadOnlyList<Bar> bars, ref string? notice)
    {
        if (bars.Count <= ChartCap)
            return bars;

        notice = ChartCapNotice;
        return bars.Skip(bars.Count - ChartCap).ToArray();
    }

    private static bool InRange(TimeOnly clock, TimeOnly start, TimeOnly end)
    {
        if (start <= end)
            return clock >= start && clock <= end;
        return clock >= start || clock <= end;
    }

    private static TimeZoneInfo? Zone(string timeZoneId)
    {
        foreach (string id in Ids(timeZoneId))
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return null;
    }

    private static IEnumerable<string> Ids(string timeZoneId)
    {
        yield return timeZoneId;
        if (timeZoneId == "America/New_York")
            yield return "Eastern Standard Time";
    }

    private static IReadOnlyList<Bar> Reindex(IReadOnlyList<Bar> bars)
    {
        var next = new Bar[bars.Count];
        for (int i = 0; i < bars.Count; i++)
        {
            Bar bar = bars[i];
            next[i] = bar with { Index = i };
        }

        return next;
    }
}
