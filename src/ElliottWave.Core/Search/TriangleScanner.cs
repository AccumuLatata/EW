namespace ElliottWave;

public static class TriangleScanner
{
    public static List<Pattern> Find(
        IReadOnlyList<Swing> swings,
        int maxSwingStep,
        IReadOnlyList<Pattern> alreadyFound)
    {
        ArgumentNullException.ThrowIfNull(swings);
        ArgumentNullException.ThrowIfNull(alreadyFound);
        var triangles = new List<Pattern>();
        Collect(swings, WaveDirection.Bullish, maxSwingStep, triangles);
        Collect(swings, WaveDirection.Bearish, maxSwingStep, triangles);

        var parts = alreadyFound.Where(IsComponent).Concat(triangles).ToList();
        var found = new List<Pattern>(triangles);
        found.AddRange(Link(parts, maxSwingStep));
        return found;
    }

    public static bool IsComponent(Pattern pattern) =>
        pattern.Family is PatternFamily.Zigzag
            or PatternFamily.RegularFlat
            or PatternFamily.ExpandedFlat
            or PatternFamily.RunningFlat
            or PatternFamily.ContractingTriangle
            or PatternFamily.BarrierTriangle
            or PatternFamily.ExpandingTriangle;

    private static void Collect(
        IReadOnlyList<Swing> swings,
        WaveDirection direction,
        int maxSwingStep,
        List<Pattern> found)
    {
        SwingKind first = direction == WaveDirection.Bullish ? SwingKind.Low : SwingKind.High;
        var chosen = new int[6];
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
            if (depth == 5)
            {
                Swing[] pivots =
                [
                    swings[chosen[0]],
                    swings[chosen[1]],
                    swings[chosen[2]],
                    swings[chosen[3]],
                    swings[chosen[4]],
                    swings[chosen[5]],
                ];
                Pattern? triangle = Triangle.Classify(direction, pivots);
                if (triangle is not null)
                    found.Add(triangle);
            }
            else
            {
                Walk(swings, direction, maxSwingStep, chosen, depth + 1, index, found);
            }
        }
    }

    private static List<Pattern> Link(IReadOnlyList<Pattern> parts, int maxSwingStep)
    {
        var byOrigin = parts
            .GroupBy(pattern => pattern.Origin.Sequence)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<Pattern>)group.ToList());
        var found = new List<Pattern>();
        foreach (Pattern w in parts)
        {
            foreach (Pattern y in After(byOrigin, w, maxSwingStep))
            {
                if (!Sideways(w, y) || DirectionalZigzags(w, y))
                    continue;
                if (!PatternPositions.CombinationAllows([w, y], finalX: null))
                    continue;

                found.Add(Join(PatternFamily.DoubleThree, [w, y], "Sideways W-X-Y."));
                foreach (Pattern z in After(byOrigin, y, maxSwingStep))
                {
                    if (!Sideways(w, z) || !PatternPositions.CombinationAllows([w, y, z], finalX: null))
                        continue;

                    found.Add(Join(PatternFamily.TripleThree, [w, y, z], "Sideways W-X-Y-X-Z."));
                }
            }
        }

        return found;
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
                yield return pattern;
        }
    }

    private static bool Sideways(Pattern w, Pattern last)
    {
        double length = Math.Abs(w.End.Price - w.Origin.Price);
        double net = Math.Abs(last.End.Price - w.Origin.Price);
        return net <= length + PriceMath.Epsilon(length);
    }

    private static bool DirectionalZigzags(Pattern w, Pattern y) =>
        w.Family == PatternFamily.Zigzag
        && y.Family == PatternFamily.Zigzag
        && (w.Direction == WaveDirection.Bullish
            ? PriceMath.Greater(y.End.Price, w.End.Price)
            : PriceMath.Less(y.End.Price, w.End.Price));

    private static Pattern Join(PatternFamily family, IReadOnlyList<Pattern> components, string detail)
    {
        CorrectiveScorer.Scored scored = components
            .Select(Evidence)
            .Aggregate(new CorrectiveScorer.Scored(0, 0, [], []), CorrectiveScorer.Scored.Sum);
        Swing[] pivots = components.SelectMany(component => component.Pivots).ToArray();
        return new Pattern(
            family,
            components[0].Direction,
            Pattern.UnassignedDegree,
            pivots,
            components.ToArray(),
            PatternPhase.Complete,
            pivots[^1].IsDeveloping ? PivotStatus.Developing : PivotStatus.Confirmed,
            false,
            scored.Score,
            scored.Normalized,
            components[0].Origin.Price,
            "",
            [new RuleCheck(family.ToString(), true, true, detail)],
            scored.Fibs,
            scored.Channels);
    }

    private static CorrectiveScorer.Scored Evidence(Pattern pattern) =>
        pattern.Family is PatternFamily.Zigzag
            or PatternFamily.RegularFlat
            or PatternFamily.ExpandedFlat
            or PatternFamily.RunningFlat
            ? CorrectiveScorer.Score(pattern.Family, pattern.Direction, pattern.Pivots)
            : new CorrectiveScorer.Scored(0, 0, [], []);
}
