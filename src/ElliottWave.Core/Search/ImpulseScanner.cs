namespace ElliottWave;

public static class ImpulseScanner
{
    public const int DefaultMaxSwingStep = 5;
    public const int DefaultMaxSwings = 64;

    public static CountSet Select(
        IReadOnlyList<Bar> bars,
        IReadOnlyList<Swing> swings,
        int maxSwingStep = DefaultMaxSwingStep,
        int maxSwings = DefaultMaxSwings)
    {
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(swings);
        if (maxSwingStep < 1)
            throw new ArgumentOutOfRangeException(nameof(maxSwingStep));

        IReadOnlyList<Swing> window = swings.Count <= maxSwings
            ? swings
            : swings.Skip(swings.Count - maxSwings).ToArray();

        return Choose(Find(bars, window, maxSwingStep));
    }

    public static List<Pattern> Find(IReadOnlyList<Bar> bars, IReadOnlyList<Swing> swings, int maxSwingStep)
    {
        var found = new List<Pattern>();
        Collect(bars, swings, WaveDirection.Bullish, maxSwingStep, found);
        Collect(bars, swings, WaveDirection.Bearish, maxSwingStep, found);
        return found;
    }

    private static void Collect(
        IReadOnlyList<Bar> bars,
        IReadOnlyList<Swing> swings,
        WaveDirection direction,
        int maxSwingStep,
        List<Pattern> found)
    {
        SwingKind first = direction == WaveDirection.Bullish ? SwingKind.Low : SwingKind.High;
        var chosen = new int[6];

        for (int i0 = 0; i0 < swings.Count; i0++)
        {
            if (swings[i0].Kind != first)
                continue;

            chosen[0] = i0;
            Walk(bars, swings, direction, maxSwingStep, chosen, depth: 1, previous: i0, found);
        }
    }

    private static void Walk(
        IReadOnlyList<Bar> bars,
        IReadOnlyList<Swing> swings,
        WaveDirection direction,
        int maxSwingStep,
        int[] chosen,
        int depth,
        int previous,
        List<Pattern> found)
    {
        int last = Math.Min(swings.Count - 1, previous + maxSwingStep);
        for (int index = previous + 1; index <= last; index += 2)
        {
            if (!LegIsExtreme(swings, direction, depth, previous, index))
                continue;

            chosen[depth] = index;
            if (!PrefixHolds(bars, swings, direction, chosen, depth))
                continue;

            if (depth == 5)
            {
                Pattern? count = TryAccept(bars, swings, direction, chosen);
                if (count is not null)
                    found.Add(count);
            }
            else
            {
                Walk(bars, swings, direction, maxSwingStep, chosen, depth + 1, index, found);
            }
        }
    }

    internal static bool LegIsExtreme(
        IReadOnlyList<Swing> swings,
        WaveDirection direction,
        int depth,
        int from,
        int to)
    {
        bool up = direction == WaveDirection.Bullish
            ? depth % 2 == 1
            : depth % 2 == 0;

        if (up)
        {
            if (swings[to].Kind != SwingKind.High)
                return false;

            double end = swings[to].Price;
            double start = swings[from].Price;
            for (int i = from + 1; i <= to; i++)
            {
                if (swings[i].Kind == SwingKind.High && PriceMath.Greater(swings[i].Price, end))
                    return false;
                if (i < to && swings[i].Kind == SwingKind.Low && PriceMath.Less(swings[i].Price, start))
                    return false;
            }

            return PriceMath.Greater(end, start);
        }

        if (swings[to].Kind != SwingKind.Low)
            return false;

        double low = swings[to].Price;
        double downStart = swings[from].Price;
        for (int i = from + 1; i <= to; i++)
        {
            if (swings[i].Kind == SwingKind.Low && PriceMath.Less(swings[i].Price, low))
                return false;
            if (i < to && swings[i].Kind == SwingKind.High && PriceMath.Greater(swings[i].Price, downStart))
                return false;
        }

        return PriceMath.Less(low, downStart);
    }

    private static bool PrefixHolds(
        IReadOnlyList<Bar> bars,
        IReadOnlyList<Swing> swings,
        WaveDirection direction,
        int[] chosen,
        int depth)
    {
        Swing p0 = swings[chosen[0]];
        if (depth >= 2)
        {
            Swing p1 = swings[chosen[1]];
            Swing p2 = swings[chosen[2]];
            if (direction == WaveDirection.Bullish)
            {
                if (!PriceMath.Greater(p2.Price, p0.Price))
                    return false;
                if (Lowest(bars, p1.BarIndex + 1, p2.BarIndex) <= p0.Price + PriceMath.Epsilon(p0.Price))
                    return false;
            }
            else
            {
                if (!PriceMath.Less(p2.Price, p0.Price))
                    return false;
                if (Highest(bars, p1.BarIndex + 1, p2.BarIndex) >= p0.Price - PriceMath.Epsilon(p0.Price))
                    return false;
            }
        }

        if (depth >= 3)
        {
            Swing p1 = swings[chosen[1]];
            Swing p3 = swings[chosen[3]];
            bool beyond = direction == WaveDirection.Bullish
                ? PriceMath.Greater(p3.Price, p1.Price)
                : PriceMath.Less(p3.Price, p1.Price);
            if (!beyond)
                return false;
        }

        if (depth >= 4)
        {
            Swing p1 = swings[chosen[1]];
            Swing p3 = swings[chosen[3]];
            Swing p4 = swings[chosen[4]];
            if (direction == WaveDirection.Bullish)
            {
                if (!PriceMath.Greater(p4.Price, p1.Price))
                    return false;
                if (Lowest(bars, p3.BarIndex + 1, p4.BarIndex) <= p1.Price + PriceMath.Epsilon(p1.Price))
                    return false;
            }
            else
            {
                if (!PriceMath.Less(p4.Price, p1.Price))
                    return false;
                if (Highest(bars, p3.BarIndex + 1, p4.BarIndex) >= p1.Price - PriceMath.Epsilon(p1.Price))
                    return false;
            }
        }

        return true;
    }

    private static Pattern? TryAccept(
        IReadOnlyList<Bar> bars,
        IReadOnlyList<Swing> swings,
        WaveDirection direction,
        int[] chosen)
    {
        var pivots = new Swing[6];
        for (int i = 0; i < 6; i++)
            pivots[i] = swings[chosen[i]];

        return Accept(bars, direction, pivots);
    }

    internal static Pattern? Accept(IReadOnlyList<Bar> bars, WaveDirection direction, IReadOnlyList<Swing> pivots)
    {
        if (pivots.Count != 6)
            return null;

        ImpulseInspection inspection = Impulse.Inspect(direction, pivots);
        if (!inspection.IsValid || !OriginHolds(bars, direction, pivots) || !Wave4Holds(bars, direction, pivots))
            return null;

        ScoredImpulse scored = ImpulseScorer.Score(direction, pivots, inspection);
        return new Pattern(
            PatternFamily.Impulse,
            direction,
            Pattern.UnassignedDegree,
            pivots,
            [],
            PatternPhase.Complete,
            pivots[5].IsDeveloping ? PivotStatus.Developing : PivotStatus.Confirmed,
            inspection.Truncated,
            scored.Score,
            NormalizeImpulse(scored.Score, inspection),
            inspection.InvalidationPrice,
            inspection.InvalidationRule,
            inspection.Rules,
            scored.Fibs,
            scored.Channels);
    }

    private static CountSet Choose(List<Pattern> found)
    {
        if (found.Count == 0)
            return CountSet.Empty;

        Pattern primary = found
            .OrderByDescending(count => count.End.BarIndex)
            .ThenByDescending(count => count.Score)
            .ThenBy(count => count.Origin.BarIndex)
            .ThenBy(count => PatternRank.FamilyOrder(count.Family))
            .First();

        Pattern? alternate = found
            .Where(count => !count.SamePivots(primary))
            .OrderByDescending(count => count.End.BarIndex == primary.End.BarIndex)
            .ThenByDescending(count => count.Score)
            .ThenByDescending(count => count.End.BarIndex)
            .ThenBy(count => PatternRank.FamilyOrder(count.Family))
            .FirstOrDefault();

        return new CountSet(primary, alternate);
    }

    private static double NormalizeImpulse(double rawScore, ImpulseInspection inspection)
    {
        const double Denominator = 130;
        double penalty = inspection.Truncated ? 8 : 0;
        if (inspection.Wave4Retrace > 0.50)
            penalty += Math.Min(15, (inspection.Wave4Retrace - 0.50) * 40);
        double earned = rawScore + penalty;
        return Math.Clamp((100 * earned / Denominator) - penalty, 0, 100);
    }

    private static bool Wave4Holds(IReadOnlyList<Bar> bars, WaveDirection direction, IReadOnlyList<Swing> pivots)
    {
        Swing wave1 = pivots[1];
        Swing wave3 = pivots[3];
        Swing wave4 = pivots[4];
        if (direction == WaveDirection.Bullish)
        {
            return PriceMath.Greater(wave4.Price, wave1.Price)
                && Lowest(bars, wave3.BarIndex + 1, wave4.BarIndex) > wave1.Price + PriceMath.Epsilon(wave1.Price);
        }

        return PriceMath.Less(wave4.Price, wave1.Price)
            && Highest(bars, wave3.BarIndex + 1, wave4.BarIndex) < wave1.Price - PriceMath.Epsilon(wave1.Price);
    }

    private static bool OriginHolds(IReadOnlyList<Bar> bars, WaveDirection direction, IReadOnlyList<Swing> pivots)
    {
        Swing origin = pivots[0];
        int from = pivots[1].BarIndex + 1;
        int to = pivots[5].BarIndex;
        if (direction == WaveDirection.Bullish)
            return Lowest(bars, from, to) > origin.Price + PriceMath.Epsilon(origin.Price);

        return Highest(bars, from, to) < origin.Price - PriceMath.Epsilon(origin.Price);
    }

    private static double Lowest(IReadOnlyList<Bar> bars, int fromIndex, int toIndex)
    {
        double low = double.PositiveInfinity;
        foreach (Bar bar in BarsBetween(bars, fromIndex, toIndex))
            low = Math.Min(low, bar.Low);
        return low;
    }

    private static double Highest(IReadOnlyList<Bar> bars, int fromIndex, int toIndex)
    {
        double high = double.NegativeInfinity;
        foreach (Bar bar in BarsBetween(bars, fromIndex, toIndex))
            high = Math.Max(high, bar.High);
        return high;
    }

    private static IEnumerable<Bar> BarsBetween(IReadOnlyList<Bar> bars, int fromIndex, int toIndex)
    {
        int start = Math.Min(fromIndex, toIndex);
        int end = Math.Max(fromIndex, toIndex);
        foreach (Bar bar in bars)
        {
            if (bar.Index >= start && bar.Index <= end)
                yield return bar;
        }
    }
}
