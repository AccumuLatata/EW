namespace ElliottWave;

/// <summary>
/// Locates a bar-index span without walking the whole series.
/// Bars are ordered by <see cref="Bar.Index"/>.
/// </summary>
internal static class BarSpan
{
    public static int LowerBound(IReadOnlyList<Bar> bars, int index)
    {
        int lo = 0;
        int hi = bars.Count;
        while (lo < hi)
        {
            int mid = (lo + hi) >> 1;
            if (bars[mid].Index < index)
                lo = mid + 1;
            else
                hi = mid;
        }

        return lo;
    }

    public static Bar? Find(IReadOnlyList<Bar> bars, int index)
    {
        int at = LowerBound(bars, index);
        if (at < bars.Count && bars[at].Index == index)
            return bars[at];
        return null;
    }
}
