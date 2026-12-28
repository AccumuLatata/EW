namespace ElliottWave;

/// <summary>
/// DAY-27 visit window from stored durations and the closed bars the analyzer received.
/// </summary>
public static class VisitWindow
{
    public const int VisitWindowPad = 1;

    private static readonly double[] Ratios = [0.618, 1, 1.618];

    public static bool TryProject(Pattern count, IReadOnlyList<Bar>? bars, out DateTime start, out DateTime end, out int barsLong)
    {
        start = count.End.TimeUtc;
        end = count.End.TimeUtc;
        barsLong = 0;
        if (bars is null || bars.Count == 0)
            return false;
        if (!TryDuration(count, out int duration) || duration <= 0)
            return false;

        Swing confirmed = LastConfirmed(count);
        int pad = count.End.IsDeveloping || count.Status == PivotStatus.Developing || count.VisitDeveloping ? VisitWindowPad : 0;
        barsLong = duration + pad;
        start = TimeAt(bars, confirmed.BarIndex, confirmed.TimeUtc);
        end = TimeAt(bars, confirmed.BarIndex + barsLong, start);
        return end > start;
    }

    public static int StartBar(Pattern count) => LastConfirmed(count).BarIndex;

    private static bool TryDuration(Pattern count, out int duration)
    {
        duration = 0;
        if (count.Family is PatternFamily.Impulse or PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal)
        {
            if (!HasStored(count, "Time of waves 1 and 3") && !HasStored(count, "Time of waves 1 and 5"))
                return false;
            if (!TryMotiveLeg(count, out int measured))
                return false;
            duration = Longest(measured);
            return duration > 0;
        }

        if (PatternPositions.IsTriangle(count))
        {
            duration = LongestTriangleLeg(count);
            return duration > 0;
        }

        if (count.Family is PatternFamily.Zigzag or PatternFamily.RegularFlat or PatternFamily.ExpandedFlat or PatternFamily.RunningFlat)
        {
            if (!HasStored(count, "Time of A and C") || count.Pivots.Count < 2 || count.Pivots[1].IsDeveloping)
                return false;
            duration = Longest(count.Pivots[1].BarIndex - count.Pivots[0].BarIndex);
            return duration > 0;
        }

        if (count.Family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree)
        {
            if (!HasStored(count, "Time of A and C") && !count.Children.Any(child => HasStored(child, "Time of A and C")))
                return false;
            Pattern? previous = count.Children.LastOrDefault(child =>
                    !child.End.IsDeveloping
                    && child.Status != PivotStatus.Developing
                    && !(count.VisitDeveloping && ReferenceEquals(child, count.Children[^1])))
                ?? count.Children.LastOrDefault();
            if (previous is null)
                return false;
            duration = Longest(previous.End.BarIndex - previous.Origin.BarIndex);
            return duration > 0;
        }

        return false;
    }

    private static bool TryMotiveLeg(Pattern count, out int measured)
    {
        measured = 0;
        if (count.Pivots.Count >= 2 && !count.Pivots[1].IsDeveloping)
        {
            measured = count.Pivots[1].BarIndex - count.Pivots[0].BarIndex;
            if (measured > 0)
                return true;
        }

        if (count.Pivots.Count >= 4 && !count.Pivots[3].IsDeveloping)
        {
            measured = count.Pivots[3].BarIndex - count.Pivots[2].BarIndex;
            return measured > 0;
        }

        return false;
    }

    private static int LongestTriangleLeg(Pattern count)
    {
        int longest = 0;
        for (int i = 1; i < count.Pivots.Count; i++)
        {
            if (count.Pivots[i].IsDeveloping)
                continue;
            longest = Math.Max(longest, count.Pivots[i].BarIndex - count.Pivots[i - 1].BarIndex);
        }

        return longest;
    }

    private static int Longest(int measured) =>
        Ratios.Max(ratio => (int)Math.Round(measured * ratio, MidpointRounding.AwayFromZero));

    private static bool HasStored(Pattern count, string name) =>
        count.Fibs.Any(fib => fib.Name == name && Ratios.Any(ratio => Math.Abs(fib.ExpectedRatio - ratio) < 1e-9));

    private static Swing LastConfirmed(Pattern count)
    {
        for (int i = count.Pivots.Count - 1; i >= 0; i--)
        {
            if (!count.Pivots[i].IsDeveloping && !(i == count.Pivots.Count - 1 && count.VisitDeveloping))
                return count.Pivots[i];
        }

        return count.Origin;
    }

    private static DateTime TimeAt(IReadOnlyList<Bar> bars, int barIndex, DateTime fallback)
    {
        foreach (Bar bar in bars)
        {
            if (bar.Index == barIndex)
                return bar.TimeUtc;
        }

        Bar last = bars[^1];
        if (barIndex <= last.Index)
            return fallback;

        return last.TimeUtc + (BarStep(bars) * (barIndex - last.Index));
    }

    private static TimeSpan BarStep(IReadOnlyList<Bar> bars)
    {
        TimeSpan? shortest = null;
        for (int i = 1; i < bars.Count; i++)
        {
            TimeSpan step = bars[i].TimeUtc - bars[i - 1].TimeUtc;
            if (step <= TimeSpan.Zero)
                continue;
            if (shortest is null || step < shortest)
                shortest = step;
        }

        return shortest ?? TimeSpan.FromMinutes(1);
    }
}
