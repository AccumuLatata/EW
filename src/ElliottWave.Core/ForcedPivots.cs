namespace ElliottWave;

public static class ForcedPivots
{
    public static IReadOnlyList<Swing> Apply(
        IReadOnlyList<Bar> bars,
        IReadOnlyList<Swing> swings,
        IReadOnlyList<DateTime>? times,
        out string? notice)
    {
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(swings);
        notice = null;
        if (times is null || times.Count == 0)
            return swings;

        var list = new List<Swing>(swings);
        var notes = new List<string>();
        foreach (DateTime time in times.Distinct().Order())
        {
            Bar? match = null;
            foreach (Bar bar in bars)
            {
                if (bar.TimeUtc == time)
                {
                    match = bar;
                    break;
                }
            }

            if (match is not Bar forced)
                continue;

            int existing = list.FindIndex(swing => swing.BarIndex == forced.Index);
            if (existing >= 0)
            {
                list[existing] = list[existing] with { Forced = true };
                continue;
            }

            int previous = -1;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].BarIndex < forced.Index)
                    previous = i;
            }

            int next = previous + 1 < list.Count ? previous + 1 : -1;
            SwingKind kind = KindFor(list, previous, next, forced);
            if (next >= 0 && list[next].Kind == kind)
            {
                notes.Add($"Forced pivot at {time:o} was rejected because it breaks alternation.");
                continue;
            }

            double price = kind == SwingKind.High ? forced.High : forced.Low;
            list.Insert(previous + 1, new Swing(0, forced.Index, forced.TimeUtc, price, kind, false, true));
        }

        for (int i = 0; i < list.Count; i++)
            list[i] = list[i] with { Sequence = i };
        if (notes.Count > 0)
            notice = string.Join(" ", notes);
        return list;
    }

    private static SwingKind KindFor(List<Swing> list, int previous, int next, Bar bar)
    {
        if (previous >= 0)
            return list[previous].Kind == SwingKind.High ? SwingKind.Low : SwingKind.High;
        if (next >= 0)
            return list[next].Kind == SwingKind.High ? SwingKind.Low : SwingKind.High;
        return bar.High - bar.Close >= bar.Close - bar.Low ? SwingKind.High : SwingKind.Low;
    }
}
