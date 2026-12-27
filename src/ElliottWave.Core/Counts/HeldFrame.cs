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
    IReadOnlyList<HeldPivot> Pivots,
    IReadOnlyList<DateTime>? PivotEnds = null);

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
        if (lowerBars.Count > 0 && (!TryInside(lower, lowerBars, frame, out bool inside) || !inside))
            lines.Add(Outside);
        return lines.Count == 0 ? null : string.Join("\n", lines);
    }

    public static HeldFrame? Current(string symbol, string framePeriod, HeldFrame? snapshot)
    {
        HeldFrame? published = SharedCounts.ReadFrame(symbol, framePeriod);
        if (published is not null)
            return published;
        if (SharedCounts.Read(symbol, framePeriod) is not null)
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
        for (int i = 0; i < frame.Pivots.Count; i++)
        {
            HeldPivot pivot = frame.Pivots[i];
            text.Append('\n')
                .Append(pivot.TimeUtc.ToString("o", System.Globalization.CultureInfo.InvariantCulture)).Append('\t')
                .Append(pivot.Kind).Append('\t')
                .Append(pivot.Price.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (frame.PivotEnds is not null && i < frame.PivotEnds.Count)
                text.Append('\t').Append(frame.PivotEnds[i].ToString("o", System.Globalization.CultureInfo.InvariantCulture));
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
        var ends = new List<DateTime>();
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
                continue;
            string[] parts = lines[i].Split('\t');
            if (parts.Length is not (3 or 4)
                || !DateTime.TryParse(parts[0], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime time)
                || !Enum.TryParse(parts[1], out SwingKind kind)
                || !double.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double price))
                return false;
            pivots.Add(new HeldPivot(DateTime.SpecifyKind(time, DateTimeKind.Utc), kind, price));
            if (parts.Length == 4)
            {
                if (!DateTime.TryParse(parts[3], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime end))
                    return false;
                ends.Add(DateTime.SpecifyKind(end, DateTimeKind.Utc));
            }
        }

        if (pivots.Count == 0 || (ends.Count != 0 && ends.Count != pivots.Count))
            return false;
        frame = new HeldFrame(head[0], head[1], head[2], TimeSpan.FromTicks(ticks), revision, DateTime.SpecifyKind(lastBar, DateTimeKind.Utc), head[6], pivots, ends.Count == 0 ? null : ends);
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
        if (lower.Tree.Pivots.Count < 2 || frame.Pivots.Count < 2)
            return false;
        if (lower.Tree.Pivots[0].TimeUtc < frame.Pivots[0].TimeUtc)
            return true;
        if (!TryMap(frame, 0, lowerBars, out DateTime higherOrigin))
            return false;
        if (lower.Tree.Pivots[0].TimeUtc < higherOrigin)
            return true;

        int open = frame.Pivots.Count - 2;
        HeldPivot lowerOpenStart = lower.Tree.Pivots[^2];
        HeldPivot lowerOpenEnd = lower.Tree.Pivots[^1];
        DateTime frameEnd = SpanEnd(frame, frame.Pivots.Count - 1);
        if (lower.Tree.Pivots[0].TimeUtc >= frameEnd || lowerOpenEnd.TimeUtc >= frameEnd || lowerOpenStart.TimeUtc < frame.Pivots[open].TimeUtc)
            return true;
        if (!TryMap(frame, open, lowerBars, out DateTime mappedOpenStart))
            return false;
        if (!TryMap(frame, frame.Pivots.Count - 1, lowerBars, out DateTime mappedOpenEnd))
            return false;
        inside = lowerOpenStart.TimeUtc >= mappedOpenStart && lowerOpenEnd.TimeUtc <= mappedOpenEnd;
        return true;
    }

    private static DateTime SpanEnd(HeldFrame frame, int index)
    {
        DateTime start = frame.Pivots[index].TimeUtc;
        if (frame.PivotEnds is not null && index < frame.PivotEnds.Count && frame.PivotEnds[index] > start)
            return frame.PivotEnds[index];
        return frame.PeriodDuration > TimeSpan.Zero ? start + frame.PeriodDuration : start;
    }

    private static bool TryMap(HeldFrame frame, int index, IReadOnlyList<Bar> bars, out DateTime time)
    {
        time = default;
        DateTime start = frame.Pivots[index].TimeUtc;
        DateTime end = SpanEnd(frame, index);
        if (end <= start)
            return false;
        HeldPivot pivot = frame.Pivots[index];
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
