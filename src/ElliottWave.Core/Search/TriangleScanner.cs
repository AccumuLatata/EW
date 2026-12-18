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

        List<Pattern> parts = alreadyFound.Where(IsComponent).Concat(triangles).ToList();
        // Every triangle still reaches the search. Linking every sideways pair in a 64-swing
        // window blows the time budget, so a busy window links the best component of each
        // family from each start. Smaller windows link the full list.
        if (parts.Count > 40)
            parts = BestFromStart(parts, 1);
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
        var scored = new Dictionary<Pattern, CorrectiveScorer.Scored>();
        var beam = new Dictionary<(int Origin, int End, PatternFamily Family), List<Pattern>>();
        foreach (Pattern w in parts)
        {
            foreach (Pattern y in After(byOrigin, w, maxSwingStep))
            {
                if (Sideways(w, y) && !DirectionalZigzags(w, y) && PatternPositions.CombinationAllows([w, y], finalX: null))
                {
                    double pair = Score(w, scored).Normalized + Score(y, scored).Normalized;
                    if (Room(beam, w.Origin.Sequence, y.End.Sequence, PatternFamily.DoubleThree, pair))
                        Keep(beam, Join(PatternFamily.DoubleThree, [w, y], "Sideways W-X-Y.", scored));
                }

                foreach (Pattern z in After(byOrigin, y, maxSwingStep))
                {
                    if (!Sideways(w, z) || !PatternPositions.CombinationAllows([w, y, z], finalX: null))
                        continue;
                    double triple = Score(w, scored).Normalized + Score(y, scored).Normalized + Score(z, scored).Normalized;
                    if (!Room(beam, w.Origin.Sequence, z.End.Sequence, PatternFamily.TripleThree, triple))
                        continue;

                    Keep(beam, Join(PatternFamily.TripleThree, [w, y, z], "Sideways W-X-Y-X-Z.", scored));
                }
            }
        }

        return beam.Values.SelectMany(list => list).ToList();
    }

    private static List<Pattern> BestFromStart(List<Pattern> patterns, int width) =>
        patterns
            .GroupBy(pattern => (pattern.Origin.Sequence, pattern.Family))
            .SelectMany(group => group
                .OrderByDescending(pattern => pattern.NormalizedScore)
                .ThenByDescending(pattern => pattern.End.BarIndex)
                .Take(width))
            .ToList();

    private static bool Room(
        Dictionary<(int Origin, int End, PatternFamily Family), List<Pattern>> beam,
        int origin,
        int end,
        PatternFamily family,
        double score)
    {
        if (!beam.TryGetValue((origin, end, family), out List<Pattern>? list) || list.Count < NestedSearch.BeamWidth)
            return true;

        return score >= list[^1].NormalizedScore;
    }

    private static void Keep(Dictionary<(int Origin, int End, PatternFamily Family), List<Pattern>> beam, Pattern pattern)
    {
        var key = (pattern.Origin.Sequence, pattern.End.Sequence, pattern.Family);
        if (!beam.TryGetValue(key, out List<Pattern>? list))
        {
            list = new List<Pattern>(NestedSearch.BeamWidth);
            beam[key] = list;
        }

        int index = list.FindIndex(existing => existing.NormalizedScore < pattern.NormalizedScore);
        if (index < 0)
        {
            if (list.Count < NestedSearch.BeamWidth)
                list.Add(pattern);
            return;
        }

        list.Insert(index, pattern);
        if (list.Count > NestedSearch.BeamWidth)
            list.RemoveAt(list.Count - 1);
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

    private static Pattern Join(
        PatternFamily family,
        IReadOnlyList<Pattern> components,
        string detail,
        Dictionary<Pattern, CorrectiveScorer.Scored> scored)
    {
        CorrectiveScorer.Scored total = components
            .Select(component => Score(component, scored))
            .Aggregate(new CorrectiveScorer.Scored(0, 0, [], []), CorrectiveScorer.Scored.Sum);
        if (components.Count >= 2)
        {
            if (family == PatternFamily.DoubleThree)
                total = CorrectiveScorer.Scored.Sum(total, CombinationGuidelines(components[0], components[1]));
            total = CorrectiveScorer.Scored.Sum(total, RightLook(components));
        }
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
            total.Score,
            total.Normalized,
            components[0].Origin.Price,
            "",
            [new RuleCheck(family.ToString(), true, true, detail)],
            total.Fibs,
            total.Channels,
            GuidelineDenominator: total.Denominator,
            GuidelinePenalty: total.Penalty);
    }

    private static CorrectiveScorer.Scored CombinationGuidelines(Pattern w, Pattern y)
    {
        double x = Math.Abs(y.Origin.Price - w.End.Price);
        double wLength = Math.Abs(w.End.Price - w.Origin.Price);
        double yLength = Math.Abs(y.End.Price - y.Origin.Price);
        bool longerX = x > wLength + PriceMath.Epsilon(wLength) && x > yLength + PriceMath.Epsilon(yLength);
        bool oneZigzag = (w.Family == PatternFamily.Zigzag) != (y.Family == PatternFamily.Zigzag);
        var fibs = new List<FibEvidence>
        {
            new(
                "Combination X",
                w.End.TimeUtc,
                y.Origin.TimeUtc,
                w.End.Price,
                y.Origin.Price,
                1,
                wLength > 0 ? x / wLength : 0,
                longerX ? 1 : 0),
        };
        double earned = (oneZigzag ? Weights.OneZigzagInDoubleThree : 0) - (longerX ? Weights.OneZigzagInDoubleThree : 0);
        return new CorrectiveScorer.Scored(earned, Weights.OneZigzagInDoubleThree, fibs, []);
    }

    private static CorrectiveScorer.Scored RightLook(IReadOnlyList<Pattern> components)
    {
        double[] actionary = components.Select(component => Math.Abs(component.End.Price - component.Origin.Price)).ToArray();
        var connectors = new List<double>();
        for (int i = 1; i < components.Count; i++)
            connectors.Add(Math.Abs(components[i].Origin.Price - components[i - 1].End.Price));
        double penalty = GuidelineMath.RightLook(actionary, connectors.ToArray());
        return new CorrectiveScorer.Scored(0, 0, [], [], penalty);
    }

    private static CorrectiveScorer.Scored Score(Pattern pattern, Dictionary<Pattern, CorrectiveScorer.Scored> scored)
    {
        if (scored.TryGetValue(pattern, out CorrectiveScorer.Scored cached))
            return cached;

        CorrectiveScorer.Scored fresh = Evidence(pattern);
        scored[pattern] = fresh;
        return fresh;
    }

    private static CorrectiveScorer.Scored Evidence(Pattern pattern) =>
        pattern.Family is PatternFamily.Zigzag
            or PatternFamily.RegularFlat
            or PatternFamily.ExpandedFlat
            or PatternFamily.RunningFlat
            ? CorrectiveScorer.Score(pattern.Family, pattern.Direction, pattern.Pivots)
            : new CorrectiveScorer.Scored(0, 0, [], pattern.Channels);
}
