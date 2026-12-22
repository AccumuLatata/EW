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
        int maxSequence = 0;
        foreach (Pattern part in parts)
            maxSequence = Math.Max(maxSequence, part.Origin.Sequence);
        var byOrigin = new List<Pattern>?[maxSequence + 1];
        foreach (Pattern part in parts)
        {
            int sequence = part.Origin.Sequence;
            (byOrigin[sequence] ??= []).Add(part);
        }

        var scored = new Dictionary<Pattern, CorrectiveScorer.Scored>(ReferenceEqualityComparer.Instance);
        var beam = new Dictionary<(int Origin, int End, PatternFamily Family), List<Pattern>>();
        foreach (Pattern w in parts)
        {
            foreach (Pattern y in After(byOrigin, w, maxSwingStep))
            {
                if (Sideways(w, y) && !DirectionalZigzags(w, y) && PatternPositions.CombinationAllows([w, y], finalX: null))
                {
                    double pair = Score(w, scored).Normalized + Score(y, scored).Normalized;
                    if (Room(beam, w.Origin.Sequence, y.End.Sequence, PatternFamily.DoubleThree, pair)
                        && WouldKeep(beam, w.Origin.Sequence, y.End.Sequence, PatternFamily.DoubleThree, JoinedNormalized(PatternFamily.DoubleThree, [w, y], scored)))
                        Keep(beam, Join(PatternFamily.DoubleThree, [w, y], "Sideways W-X-Y.", scored));
                }

                foreach (Pattern z in After(byOrigin, y, maxSwingStep))
                {
                    if (!Sideways(w, z) || !PatternPositions.CombinationAllows([w, y, z], finalX: null))
                        continue;
                    double triple = Score(w, scored).Normalized + Score(y, scored).Normalized + Score(z, scored).Normalized;
                    if (!Room(beam, w.Origin.Sequence, z.End.Sequence, PatternFamily.TripleThree, triple))
                        continue;
                    if (!WouldKeep(beam, w.Origin.Sequence, z.End.Sequence, PatternFamily.TripleThree, JoinedNormalized(PatternFamily.TripleThree, [w, y, z], scored)))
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

    private static bool WouldKeep(
        Dictionary<(int Origin, int End, PatternFamily Family), List<Pattern>> beam,
        int origin,
        int end,
        PatternFamily family,
        double normalized)
    {
        if (!beam.TryGetValue((origin, end, family), out List<Pattern>? list) || list.Count < NestedSearch.BeamWidth)
            return true;

        foreach (Pattern existing in list)
        {
            if (existing.NormalizedScore < normalized)
                return true;
        }

        return false;
    }

    private static double JoinedNormalized(
        PatternFamily family,
        Pattern[] components,
        Dictionary<Pattern, CorrectiveScorer.Scored> scored)
    {
        double earned = 0;
        double denominator = 0;
        double penalty = 0;
        foreach (Pattern component in components)
        {
            CorrectiveScorer.Scored part = Score(component, scored);
            earned += part.Earned;
            denominator += part.Denominator;
            penalty += part.Penalty;
        }

        if (family == PatternFamily.DoubleThree)
        {
            double x = Math.Abs(components[1].Origin.Price - components[0].End.Price);
            double wLength = Math.Abs(components[0].End.Price - components[0].Origin.Price);
            double yLength = Math.Abs(components[1].End.Price - components[1].Origin.Price);
            bool longerX = x > wLength + PriceMath.Epsilon(wLength) && x > yLength + PriceMath.Epsilon(yLength);
            bool oneZigzag = (components[0].Family == PatternFamily.Zigzag) != (components[1].Family == PatternFamily.Zigzag);
            earned += (oneZigzag ? Weights.OneZigzagInDoubleThree : 0) - (longerX ? Weights.OneZigzagInDoubleThree : 0);
            denominator += Weights.OneZigzagInDoubleThree;
        }

        double[] actionary = new double[components.Length];
        for (int i = 0; i < components.Length; i++)
            actionary[i] = Math.Abs(components[i].End.Price - components[i].Origin.Price);
        double[] connectors = new double[components.Length - 1];
        for (int i = 1; i < components.Length; i++)
            connectors[i - 1] = Math.Abs(components[i].Origin.Price - components[i - 1].End.Price);
        penalty += GuidelineMath.RightLook(actionary, connectors);

        double normalized = denominator <= 0 ? 0 : Math.Clamp((100 * earned / denominator) - penalty, 0, 100);
        return normalized;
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
        List<Pattern>?[] byOrigin,
        Pattern previous,
        int maxSwingStep)
    {
        for (int step = 1; step <= maxSwingStep; step += 2)
        {
            int sequence = previous.End.Sequence + step;
            if ((uint)sequence >= (uint)byOrigin.Length || byOrigin[sequence] is not List<Pattern> next)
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
        double earned = 0;
        double denominator = 0;
        double penalty = 0;
        int pivotCount = 0;
        var fibs = new List<FibEvidence>();
        var channels = new List<ChannelEvidence>();
        foreach (Pattern component in components)
        {
            CorrectiveScorer.Scored part = Score(component, scored);
            earned += part.Earned;
            denominator += part.Denominator;
            penalty += part.Penalty;
            pivotCount += component.Pivots.Count;
            fibs.AddRange(part.Fibs);
            channels.AddRange(part.Channels);
        }

        if (components.Count >= 2)
        {
            if (family == PatternFamily.DoubleThree)
            {
                CorrectiveScorer.Scored guidelines = CombinationGuidelines(components[0], components[1]);
                earned += guidelines.Earned;
                denominator += guidelines.Denominator;
                penalty += guidelines.Penalty;
                fibs.AddRange(guidelines.Fibs);
                channels.AddRange(guidelines.Channels);
            }

            CorrectiveScorer.Scored look = RightLook(components);
            penalty += look.Penalty;
        }

        var pivots = new Swing[pivotCount];
        int written = 0;
        Pattern[] children = components as Pattern[] ?? components.ToArray();
        foreach (Pattern component in children)
        {
            for (int i = 0; i < component.Pivots.Count; i++)
                pivots[written++] = component.Pivots[i];
        }

        double normalized = denominator <= 0 ? 0 : Math.Clamp((100 * earned / denominator) - penalty, 0, 100);
        return new Pattern(
            family,
            children[0].Direction,
            Pattern.UnassignedDegree,
            pivots,
            children,
            PatternPhase.Complete,
            pivots[^1].IsDeveloping ? PivotStatus.Developing : PivotStatus.Confirmed,
            false,
            Math.Round(normalized, 2),
            normalized,
            children[0].Origin.Price,
            "",
            [new RuleCheck(family.ToString(), true, true, detail)],
            fibs,
            channels,
            GuidelineDenominator: denominator,
            GuidelinePenalty: penalty);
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
