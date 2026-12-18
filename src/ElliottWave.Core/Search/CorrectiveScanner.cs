namespace ElliottWave;

public static class CorrectiveScanner
{
    public static List<Pattern> Find(IReadOnlyList<Bar> bars, IReadOnlyList<Swing> swings, int maxSwingStep)
    {
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(swings);
        var found = new List<Pattern>();
        Collect(swings, WaveDirection.Bullish, maxSwingStep, found);
        Collect(swings, WaveDirection.Bearish, maxSwingStep, found);
        Link(swings, maxSwingStep, found);
        return found;
    }

    private static Dictionary<int, int> Indexes(IReadOnlyList<Swing> swings)
    {
        var indexOf = new Dictionary<int, int>(swings.Count);
        for (int i = 0; i < swings.Count; i++)
            indexOf[swings[i].Sequence] = i;
        return indexOf;
    }

    private static void Collect(
        IReadOnlyList<Swing> swings,
        WaveDirection direction,
        int maxSwingStep,
        List<Pattern> found)
    {
        SwingKind first = direction == WaveDirection.Bullish ? SwingKind.Low : SwingKind.High;
        var chosen = new int[4];
        for (int origin = 0; origin < swings.Count; origin++)
        {
            if (swings[origin].Kind != first)
                continue;

            chosen[0] = origin;
            Walk(swings, direction, maxSwingStep, chosen, depth: 1, previous: origin, found);
        }
    }

    private static void Walk(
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
            if (!ImpulseScanner.LegIsExtreme(swings, direction, depth, previous, index))
                continue;

            chosen[depth] = index;
            if (depth == 3)
            {
                Swing[] pivots = [swings[chosen[0]], swings[chosen[1]], swings[chosen[2]], swings[chosen[3]]];
                found.AddRange(Corrective.Monowaves(direction, pivots));
            }
            else
            {
                Walk(swings, direction, maxSwingStep, chosen, depth + 1, index, found);
            }
        }
    }

    private static void Link(IReadOnlyList<Swing> swings, int maxSwingStep, List<Pattern> found)
    {
        Dictionary<int, int> indexOf = Indexes(swings);
        var zigzags = found.Where(pattern => pattern.Family == PatternFamily.Zigzag).ToList();
        var byOrigin = zigzags
            .GroupBy(pattern => pattern.Origin.Sequence)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<Pattern>)group.ToList());

        foreach (Pattern w in zigzags)
        {
            foreach (Pattern y in After(byOrigin, w, maxSwingStep))
            {
                if (!EndsBeyond(w, y) || !XHolds(swings, indexOf, w, w.End.Sequence, y.Origin.Sequence))
                    continue;

                CorrectiveScorer.Scored wy = CorrectiveScorer.Scored.Sum(
                    CorrectiveScorer.Scored.Sum(Score(w), Score(y)),
                    CorrectiveScorer.YVersusW(w, y));
                wy = CorrectiveScorer.Scored.Sum(wy, ConnectorPenalty(w, y));
                found.Add(Joined(PatternFamily.DoubleZigzag, w, y, wy, "W-X-Y. Y ends beyond W."));

                foreach (Pattern z in After(byOrigin, y, maxSwingStep))
                {
                    if (!EndsBeyond(y, z) || !XHolds(swings, indexOf, w, y.End.Sequence, z.Origin.Sequence))
                        continue;

                    found.Add(Joined(
                        PatternFamily.TripleZigzag,
                        w,
                        y,
                        z,
                        CorrectiveScorer.Scored.Sum(CorrectiveScorer.Scored.Sum(wy, Score(z)), ConnectorPenalty(y, z)),
                        "W-X-Y-X-Z. Each actionary wave ends beyond the previous one."));
                }
            }
        }
    }

    private static IEnumerable<Pattern> After(
        Dictionary<int, IReadOnlyList<Pattern>> byOrigin,
        Pattern previous,
        int maxSwingStep)
    {
        for (int step = 1; step <= maxSwingStep; step += 2)
        {
            if (!byOrigin.TryGetValue(previous.End.Sequence + step, out IReadOnlyList<Pattern>? next))
                continue;

            foreach (Pattern pattern in next)
            {
                if (pattern.Direction == previous.Direction)
                    yield return pattern;
            }
        }
    }

    private static bool EndsBeyond(Pattern previous, Pattern next) =>
        previous.Direction == WaveDirection.Bullish
            ? PriceMath.Greater(next.End.Price, previous.End.Price)
            : PriceMath.Less(next.End.Price, previous.End.Price);

    private static bool XHolds(
        IReadOnlyList<Swing> swings,
        Dictionary<int, int> indexOf,
        Pattern w,
        int fromSequence,
        int toSequence)
    {
        if (!indexOf.TryGetValue(fromSequence, out int from) || !indexOf.TryGetValue(toSequence, out int to))
            return false;

        for (int i = from + 1; i <= to; i++)
        {
            if (w.Direction == WaveDirection.Bullish
                && swings[i].Kind == SwingKind.Low
                && PriceMath.Less(swings[i].Price, w.Origin.Price))
                return false;

            if (w.Direction == WaveDirection.Bearish
                && swings[i].Kind == SwingKind.High
                && PriceMath.Greater(swings[i].Price, w.Origin.Price))
                return false;
        }

        return true;
    }

    private static CorrectiveScorer.Scored Score(Pattern zigzag) =>
        CorrectiveScorer.Score(PatternFamily.Zigzag, zigzag.Direction, zigzag.Pivots);

    private static CorrectiveScorer.Scored ConnectorPenalty(Pattern previous, Pattern next)
    {
        double penalty = GuidelineMath.RightLook(
            [Math.Abs(previous.End.Price - previous.Origin.Price), Math.Abs(next.End.Price - next.Origin.Price)],
            Math.Abs(next.Origin.Price - previous.End.Price));
        return new CorrectiveScorer.Scored(0, 0, [], [], penalty);
    }

    private static Pattern Joined(
        PatternFamily family,
        Pattern w,
        Pattern y,
        CorrectiveScorer.Scored scored,
        string detail)
    {
        Swing[] pivots = w.Pivots.Concat(y.Pivots).ToArray();
        return Corrective.Join(family, w.Direction, pivots, scored, detail) with { Children = [w, y] };
    }

    private static Pattern Joined(
        PatternFamily family,
        Pattern w,
        Pattern y,
        Pattern z,
        CorrectiveScorer.Scored scored,
        string detail)
    {
        Swing[] pivots = w.Pivots.Concat(y.Pivots).Concat(z.Pivots).ToArray();
        return Corrective.Join(family, w.Direction, pivots, scored, detail) with { Children = [w, y, z] };
    }
}
