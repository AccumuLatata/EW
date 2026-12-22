namespace ElliottWave;

/// <summary>
/// Guidelines that need the whole result: clusters, child alternation, and the retrace after an extended fifth.
/// None of these reject a pattern.
/// </summary>
public static class GuidelinePass
{
    /// <summary>
    /// Removes decorations this pass adds, and reverses their score credit.
    /// Extended-fifth retrace stays, because that credit depends on a neighboring impulse.
    /// </summary>
    public static Pattern WithoutPassDecorations(Pattern pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        Pattern current = pattern;
        current = UndoCredit(current, "Prior fourth", Weights.PriorFourth, currentCredit: true);
        current = UndoCredit(current, "Alternation of mode", Weights.AlternationMode, currentCredit: true);
        current = UndoCredit(current, "Corrective alternation", Weights.CorrectiveAlternation, currentCredit: true);
        current = WithoutNamedFibs(current, "Triangle thrust");
        current = UndoCredit(current, "Fib cluster", Weights.FibCluster, currentCredit: false);
        return current;
    }

    public static List<Pattern> Apply(IReadOnlyList<Pattern> patterns, double tick, double atr)
    {
        double tolerance = Math.Max(2 * (tick > 0 ? tick : 0.01), atr > 0 ? 0.1 * atr : 0);
        var next = new List<Pattern>(patterns.Count);
        foreach (Pattern pattern in patterns)
            next.Add(Decorate(pattern, tolerance, tick, atr));

        var extended = new Dictionary<int, Pattern>();
        foreach (Pattern pattern in next)
        {
            if (pattern.Family == PatternFamily.Impulse && FifthIsExtended(pattern))
                extended[pattern.End.Sequence] = pattern;
        }

        if (extended.Count == 0)
            return next;

        for (int i = 0; i < next.Count; i++)
        {
            Pattern pattern = next[i];
            if (!extended.TryGetValue(pattern.Origin.Sequence, out Pattern? impulse) || pattern.Family == PatternFamily.Impulse)
                continue;
            if (!ReachesWave2(pattern, impulse))
                continue;
            if (pattern.Fibs.Any(fib => fib.Name == "Extended fifth retrace"))
                continue;
            next[i] = Credit(pattern, Weights.ExtendedFifthRetrace, Weights.ExtendedFifthRetrace, RetraceFib(pattern, impulse));
        }

        return next;
    }

    private static Pattern Decorate(Pattern pattern, double tolerance, double tick, double atr)
    {
        Pattern current = pattern;
        FibEvidence? cluster = Cluster(current.Fibs, tolerance);
        if (cluster != null)
            current = Credit(current, Weights.FibCluster, Weights.FibCluster, cluster);

        if (current.Family == PatternFamily.Impulse)
            current = ImpulseChildren(current);
        else if (IsFlat(current.Family))
            current = CorrectiveChildren(current);
        else if (IsTriangle(current.Family))
            current = WithThrust(current, tick, atr);

        return current;
    }

    private static Pattern ImpulseChildren(Pattern impulse)
    {
        if (impulse.Children.Count < 4)
            return impulse;

        string? second = Mode(impulse.Children[1]);
        string? fourth = Mode(impulse.Children[3]);
        Pattern current = impulse;
        if (second != null && fourth != null)
        {
            bool alternates = second != fourth;
            current = Credit(
                current,
                alternates ? Weights.AlternationMode : 0,
                Weights.AlternationMode,
                new FibEvidence("Alternation of mode", impulse.Children[1].End.TimeUtc, impulse.Children[3].End.TimeUtc, 0, 0, 1, alternates ? 1 : 0, alternates ? 0 : 1));
        }

        if (impulse.Children[2].Family != PatternFamily.Impulse || impulse.Children[2].Pivots.Count < 5 || impulse.Pivots.Count < 5)
            return current;

        Pattern lesser = impulse.Children[2];
        double low = Math.Min(lesser.Pivots[3].Price, lesser.Pivots[4].Price);
        double high = Math.Max(lesser.Pivots[3].Price, lesser.Pivots[4].Price);
        double end = impulse.Pivots[4].Price;
        bool inside = end >= low - PriceMath.Epsilon(end) && end <= high + PriceMath.Epsilon(end);
        return Credit(
            current,
            inside ? Weights.PriorFourth : 0,
            Weights.PriorFourth,
            new FibEvidence("Prior fourth", lesser.Pivots[3].TimeUtc, lesser.Pivots[4].TimeUtc, low, high, 1, inside ? 1 : 0, inside ? 0 : 1));
    }

    private static Pattern CorrectiveChildren(Pattern pattern)
    {
        if (pattern.Children.Count < 2 || pattern.Children[0].Children.Count == 0 || pattern.Children[1].Children.Count == 0)
            return pattern;

        bool zigzagA = IsZigzag(pattern.Children[0].Family);
        bool flatA = IsFlat(pattern.Children[0].Family);
        bool zigzagB = IsZigzag(pattern.Children[1].Family);
        bool flatB = IsFlat(pattern.Children[1].Family);
        if (!(zigzagA || flatA) || !(zigzagB || flatB))
            return pattern;

        bool alternates = (flatA && zigzagB) || (zigzagA && flatB);
        return Credit(
            pattern,
            alternates ? Weights.CorrectiveAlternation : 0,
            Weights.CorrectiveAlternation,
            new FibEvidence("Corrective alternation", pattern.Children[0].End.TimeUtc, pattern.Children[1].End.TimeUtc, 0, 0, 1, alternates ? 1 : 0, alternates ? 0 : 1));
    }

    private static Pattern WithThrust(Pattern triangle, double tick, double atr)
    {
        double high = triangle.Pivots.Skip(1).Max(pivot => pivot.Price);
        double low = triangle.Pivots.Skip(1).Min(pivot => pivot.Price);
        double width = high - low;
        double half = Math.Max(2 * (tick > 0 ? tick : 0.01), atr > 0 ? 0.1 * atr : 0);
        double sign = triangle.Direction == WaveDirection.Bullish ? 1 : -1;
        double center = triangle.End.Price + (sign * width);
        FibEvidence[] zone =
        [
            new("Triangle thrust", triangle.End.TimeUtc, triangle.End.TimeUtc, triangle.End.Price, center - half, width, center, half),
            new("Triangle thrust", triangle.End.TimeUtc, triangle.End.TimeUtc, triangle.End.Price, center + half, width, center, half),
        ];
        return triangle with { Fibs = triangle.Fibs.Concat(zone).ToArray() };
    }

    public static FibEvidence? Cluster(IReadOnlyList<FibEvidence> fibs, double tolerance)
    {
        FibEvidence? left = null;
        FibEvidence? right = null;
        double closest = double.PositiveInfinity;
        for (int i = 0; i < fibs.Count; i++)
        {
            if (!IsPriceLevel(fibs[i].Name))
                continue;
            for (int j = i + 1; j < fibs.Count; j++)
            {
                if (!IsPriceLevel(fibs[j].Name))
                    continue;
                bool sameProjection = fibs[i].FromTime == fibs[j].FromTime
                    && fibs[i].FromPrice == fibs[j].FromPrice
                    && fibs[i].ExpectedRatio == fibs[j].ExpectedRatio;
                if (sameProjection)
                    continue;
                double gap = Math.Abs(fibs[i].LevelPrice - fibs[j].LevelPrice);
                if (gap <= tolerance && gap < closest)
                {
                    closest = gap;
                    left = fibs[i];
                    right = fibs[j];
                }
            }
        }

        if (left == null || right == null)
            return null;

        double mid = (left.LevelPrice + right.LevelPrice) / 2;
        return new FibEvidence("Fib cluster", left.FromTime, right.ToTime, left.LevelPrice, mid, right.LevelPrice, mid, closest);
    }

    public static bool IsPriceLevel(string name) =>
        name is "Wave 2 of wave 1"
            or "Wave 4 of wave 3"
            or "Wave 3 extension of wave 1"
            or "Wave 5 versus wave 1"
            or "Wave 5 net travel"
            or "Equality of wave 1 and wave 5"
            or "Equality of wave 3 and wave 5"
            or "C of A"
            or "B of A"
            or "Y of W";

    private static Pattern UndoCredit(Pattern pattern, string name, double extraDenominator, bool currentCredit)
    {
        int index = -1;
        for (int i = pattern.Fibs.Count - 1; i >= 0; i--)
        {
            if (pattern.Fibs[i].Name == name)
            {
                index = i;
                break;
            }
        }

        if (index < 0)
            return pattern;

        FibEvidence fib = pattern.Fibs[index];
        double earned = currentCredit ? extraDenominator * fib.ActualRatio : extraDenominator;
        FibEvidence[] fibs = pattern.Fibs.Where((_, at) => at != index).ToArray();
        if (pattern.Family == PatternFamily.Impulse && pattern.GuidelineDenominator - extraDenominator > 0)
        {
            double denominator = pattern.GuidelineDenominator - extraDenominator;
            double raw = pattern.Score - earned;
            double normalized = denominator <= 0
                ? 0
                : Math.Clamp((100 * (raw + pattern.GuidelinePenalty) / denominator) - pattern.GuidelinePenalty, 0, 100);
            return pattern with
            {
                Score = raw,
                NormalizedScore = normalized,
                GuidelineDenominator = denominator,
                Fibs = fibs,
            };
        }

        double denominatorAfter = pattern.GuidelineDenominator;
        double earnedAfter = denominatorAfter > 0
            ? (pattern.NormalizedScore + pattern.GuidelinePenalty) / 100.0 * denominatorAfter
            : 0;
        double denominatorBefore = denominatorAfter - extraDenominator;
        double earnedBefore = earnedAfter - earned;
        double normalizedBefore = denominatorBefore <= 0
            ? 0
            : Math.Clamp((100 * earnedBefore / denominatorBefore) - pattern.GuidelinePenalty, 0, 100);
        return pattern with
        {
            Score = Math.Round(normalizedBefore, 2),
            NormalizedScore = normalizedBefore,
            GuidelineDenominator = denominatorBefore,
            Fibs = fibs,
        };
    }

    private static Pattern WithoutNamedFibs(Pattern pattern, string name)
    {
        if (pattern.Fibs.All(fib => fib.Name != name))
            return pattern;
        return pattern with { Fibs = pattern.Fibs.Where(fib => fib.Name != name).ToArray() };
    }

    private static Pattern Credit(Pattern pattern, double earned, double extraDenominator, FibEvidence fib)
    {
        IReadOnlyList<FibEvidence> fibs = pattern.Fibs.Concat([fib]).ToArray();
        if (pattern.Family == PatternFamily.Impulse && pattern.GuidelineDenominator > 0)
        {
            double denominator = pattern.GuidelineDenominator + extraDenominator;
            double raw = pattern.Score + earned;
            double normalized = denominator <= 0
                ? 0
                : Math.Clamp((100 * (raw + pattern.GuidelinePenalty) / denominator) - pattern.GuidelinePenalty, 0, 100);
            return pattern with
            {
                Score = raw,
                NormalizedScore = normalized,
                GuidelineDenominator = denominator,
                Fibs = fibs,
            };
        }

        double previousDenominator = pattern.GuidelineDenominator;
        double previousEarned = previousDenominator > 0
            ? (pattern.NormalizedScore + pattern.GuidelinePenalty) / 100.0 * previousDenominator
            : 0;
        double denominatorNext = previousDenominator + extraDenominator;
        double normalizedNext = denominatorNext <= 0
            ? 0
            : Math.Clamp((100 * (previousEarned + earned) / denominatorNext) - pattern.GuidelinePenalty, 0, 100);
        return pattern with
        {
            Score = Math.Round(normalizedNext, 2),
            NormalizedScore = normalizedNext,
            GuidelineDenominator = denominatorNext,
            Fibs = fibs,
        };
    }

    private static bool FifthIsExtended(Pattern impulse)
    {
        if (impulse.Pivots.Count < 6)
            return false;
        int sign = PriceMath.Sign(impulse.Direction);
        double wave1 = (impulse.Pivots[1].Price - impulse.Pivots[0].Price) * sign;
        double wave3 = (impulse.Pivots[3].Price - impulse.Pivots[2].Price) * sign;
        double wave5 = (impulse.Pivots[5].Price - impulse.Pivots[4].Price) * sign;
        return GuidelineMath.Extended(wave5, wave1, wave3)
            && !GuidelineMath.Extended(wave1, wave3, wave5)
            && !GuidelineMath.Extended(wave3, wave1, wave5);
    }

    private static bool ReachesWave2(Pattern corrective, Pattern impulse)
    {
        double low = Math.Min(impulse.Pivots[1].Price, impulse.Pivots[2].Price);
        double high = Math.Max(impulse.Pivots[1].Price, impulse.Pivots[2].Price);
        double correctiveLow = corrective.Pivots.Min(pivot => pivot.Price);
        double correctiveHigh = corrective.Pivots.Max(pivot => pivot.Price);
        return correctiveLow <= high && correctiveHigh >= low;
    }

    private static FibEvidence RetraceFib(Pattern corrective, Pattern impulse) =>
        new(
            "Extended fifth retrace",
            impulse.Pivots[1].TimeUtc,
            corrective.End.TimeUtc,
            impulse.Pivots[2].Price,
            impulse.Pivots[1].Price,
            1,
            1,
            0);

    private static string? Mode(Pattern pattern)
    {
        if (IsZigzag(pattern.Family))
            return "sharp";
        if (IsFlat(pattern.Family) || IsTriangle(pattern.Family) || pattern.Family is PatternFamily.DoubleThree or PatternFamily.TripleThree)
            return "sideways";
        return null;
    }

    private static bool IsZigzag(PatternFamily family) =>
        family is PatternFamily.Zigzag or PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag;

    private static bool IsFlat(PatternFamily family) =>
        family is PatternFamily.RegularFlat or PatternFamily.ExpandedFlat or PatternFamily.RunningFlat;

    private static bool IsTriangle(PatternFamily family) =>
        family is PatternFamily.ContractingTriangle or PatternFamily.BarrierTriangle or PatternFamily.ExpandingTriangle;
}
