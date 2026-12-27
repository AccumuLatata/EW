namespace ElliottWave;

/// <summary>A held count published so a lower chart can use it as a frame.</summary>
public sealed record HeldFrame(
    string ChartId,
    string Symbol,
    string Period,
    TimeSpan PeriodDuration,
    int HoldRevision,
    DateTime LastBarTimeUtc,
    string Degree,
    IReadOnlyList<HeldPivot> Pivots);

/// <summary>Maps a higher held count onto the lower chart and names the frame status.</summary>
public static class HigherFrame
{
    public const string Outside = "Outside higher frame.";

    public const string Missing = "Higher frame is missing.";

    public const string DegreeNotHigher = "Frame degree is not higher.";

    public static string? Notice(
        HeldCount? lower,
        IReadOnlyList<Bar> lowerBars,
        string? framePeriod,
        HeldFrame? frame)
    {
        if (string.IsNullOrWhiteSpace(framePeriod) || lower is null)
            return null;
        if (frame is null || frame.Pivots.Count == 0)
            return Missing;

        var lines = new List<string>();
        if (!DegreeIsHigher(frame.Degree, lower.Degree))
            lines.Add(DegreeNotHigher);
        if (TryInside(lower, lowerBars, frame, out bool inside) && !inside)
            lines.Add(Outside);
        return lines.Count == 0 ? null : string.Join("\n", lines);
    }

    public static HeldFrame? Current(string symbol, string framePeriod, HeldFrame? snapshot)
    {
        HeldFrame? published = SharedCounts.ReadFrame(symbol, framePeriod);
        if (published is not null)
            return published;
        SharedCount? higher = SharedCounts.Read(symbol, framePeriod);
        if (higher is not null && higher.Counts.Held is null)
            return null;
        return snapshot is not null
            && string.Equals(snapshot.Symbol, symbol, StringComparison.Ordinal)
            && string.Equals(snapshot.Period, framePeriod, StringComparison.Ordinal)
            ? snapshot
            : null;
    }

    public static string Format(HeldFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        var text = new System.Text.StringBuilder();
        text.Append(frame.ChartId).Append('\t')
            .Append(frame.Symbol).Append('\t')
            .Append(frame.Period).Append('\t')
            .Append(frame.PeriodDuration.Ticks).Append('\t')
            .Append(frame.HoldRevision).Append('\t')
            .Append(frame.LastBarTimeUtc.ToString("o", System.Globalization.CultureInfo.InvariantCulture)).Append('\t')
            .Append(frame.Degree);
        foreach (HeldPivot pivot in frame.Pivots)
        {
            text.Append('\n')
                .Append(pivot.TimeUtc.ToString("o", System.Globalization.CultureInfo.InvariantCulture)).Append('\t')
                .Append(pivot.Kind).Append('\t')
                .Append(pivot.Price.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        return text.ToString();
    }

    public static bool TryParse(string? text, out HeldFrame? frame)
    {
        frame = null;
        if (string.IsNullOrWhiteSpace(text))
            return false;
        string[] lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        string[] head = lines[0].Split('\t');
        if (head.Length != 7
            || !long.TryParse(head[3], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long ticks)
            || !int.TryParse(head[4], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int revision)
            || !DateTime.TryParse(head[5], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime lastBar))
            return false;

        var pivots = new List<HeldPivot>();
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
                continue;
            string[] parts = lines[i].Split('\t');
            if (parts.Length != 3
                || !DateTime.TryParse(parts[0], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime time)
                || !Enum.TryParse(parts[1], out SwingKind kind)
                || !double.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double price))
                return false;
            pivots.Add(new HeldPivot(DateTime.SpecifyKind(time, DateTimeKind.Utc), kind, price));
        }

        if (pivots.Count == 0)
            return false;
        frame = new HeldFrame(head[0], head[1], head[2], TimeSpan.FromTicks(ticks), revision, DateTime.SpecifyKind(lastBar, DateTimeKind.Utc), head[6], pivots);
        return true;
    }

    private static bool DegreeIsHigher(string frameDegree, string lowerDegree)
    {
        int frame = Array.IndexOf(Degree.SmallestToLargest, Degree.Normalize(frameDegree));
        int lower = Array.IndexOf(Degree.SmallestToLargest, Degree.Normalize(lowerDegree));
        return frame > lower;
    }

    private static bool TryInside(HeldCount lower, IReadOnlyList<Bar> lowerBars, HeldFrame frame, out bool inside)
    {
        inside = false;
        if (lower.Tree.Pivots.Count < 2 || frame.Pivots.Count < 2 || frame.PeriodDuration <= TimeSpan.Zero)
            return false;
        if (!TryMap(frame.Pivots[0], frame.PeriodDuration, lowerBars, out DateTime higherOrigin))
            return false;
        if (lower.Tree.Pivots[0].TimeUtc < higherOrigin)
            return true;

        HeldPivot frameOpenStart = frame.Pivots[^2];
        HeldPivot frameOpenEnd = frame.Pivots[^1];
        HeldPivot lowerOpenStart = lower.Tree.Pivots[^2];
        HeldPivot lowerOpenEnd = lower.Tree.Pivots[^1];
        if (!TryMap(frameOpenStart, frame.PeriodDuration, lowerBars, out DateTime mappedOpenStart))
            return false;
        if (!TryMap(frameOpenEnd, frame.PeriodDuration, lowerBars, out _))
            return false;
        DateTime openEndBound = frameOpenEnd.TimeUtc + frame.PeriodDuration;
        inside = lowerOpenStart.TimeUtc >= mappedOpenStart && lowerOpenEnd.TimeUtc < openEndBound;
        return true;
    }

    private static bool TryMap(HeldPivot pivot, TimeSpan duration, IReadOnlyList<Bar> bars, out DateTime time)
    {
        time = default;
        if (duration <= TimeSpan.Zero)
            return false;
        DateTime start = pivot.TimeUtc;
        DateTime end = start + duration;
        bool found = false;
        Bar chosen = default;
        foreach (Bar bar in bars)
        {
            if (bar.TimeUtc < start || bar.TimeUtc >= end)
                continue;
            if (!found)
            {
                chosen = bar;
                found = true;
                continue;
            }

            if (pivot.Kind == SwingKind.High && bar.High > chosen.High)
                chosen = bar;
            else if (pivot.Kind == SwingKind.Low && bar.Low < chosen.Low)
                chosen = bar;
        }

        if (!found)
            return false;
        time = chosen.TimeUtc;
        return true;
    }
}
