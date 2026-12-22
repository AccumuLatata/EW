namespace ElliottWave;

/// <summary>
/// DEG-1 measured degree from the largest trending-leg percent travel.
/// </summary>
public static class DegreeMeasure
{
    public static string Of(Pattern pattern)
    {
        double percent = LargestPercent(pattern);
        if (percent < 4) return "Submicro";
        if (percent < 10) return "Micro";
        if (percent < 25) return "Subminuette";
        if (percent < 150) return "Minuette";
        if (percent < 400) return "Minute";
        if (percent < 1000) return "Minor";
        if (percent < 2500) return "Intermediate";
        if (percent < 6000) return "Primary";
        if (percent < 15000) return "Cycle";
        if (percent < 40000) return "Supercycle";
        return "Grand Supercycle";
    }

    public static double LargestPercent(Pattern pattern)
    {
        double largest = 0;
        foreach ((double start, double end) in TrendingLegs(pattern))
        {
            if (Math.Abs(start) <= PriceMath.Epsilon(start))
                continue;
            largest = Math.Max(largest, Math.Abs(end - start) / Math.Abs(start) * 100);
        }

        return largest;
    }

    public static Pattern Assign(Pattern pattern)
    {
        string degree = Of(pattern);
        return Relabel(pattern, degree);
    }

    private static Pattern Relabel(Pattern pattern, string degree)
    {
        string childDegree = Degree.Child(degree);
        IReadOnlyList<Pattern> children = pattern.Children.Count == 0
            ? pattern.Children
            : pattern.Children.Select(child => Relabel(child, childDegree)).ToArray();
        return pattern with { Degree = degree, Children = children };
    }

    private static IEnumerable<(double Start, double End)> TrendingLegs(Pattern pattern)
    {
        IReadOnlyList<Swing> pivots = pattern.Pivots;
        if (pattern.Family is PatternFamily.Impulse or PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal)
        {
            if (pivots.Count >= 2) yield return (pivots[0].Price, pivots[1].Price);
            if (pivots.Count >= 4) yield return (pivots[2].Price, pivots[3].Price);
            if (pivots.Count >= 6) yield return (pivots[4].Price, pivots[5].Price);
            yield break;
        }

        if (PatternPositions.IsTriangle(pattern))
        {
            if (pivots.Count >= 2) yield return (pivots[0].Price, pivots[1].Price);
            if (pivots.Count >= 4) yield return (pivots[2].Price, pivots[3].Price);
            if (pivots.Count >= 6) yield return (pivots[4].Price, pivots[5].Price);
            yield break;
        }

        if (pattern.Family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree)
        {
            if (pattern.Children.Count > 0)
            {
                foreach (Pattern child in pattern.Children)
                    yield return (child.Origin.Price, child.End.Price);
                yield break;
            }

            // Depth 1 combinations can arrive without children. Legs in the pattern direction are the actionary travel.
            for (int i = 1; i < pivots.Count; i++)
            {
                bool withDirection = pattern.Direction == WaveDirection.Bullish
                    ? pivots[i].Price > pivots[i - 1].Price
                    : pivots[i].Price < pivots[i - 1].Price;
                if (withDirection)
                    yield return (pivots[i - 1].Price, pivots[i].Price);
            }

            yield break;
        }

        if (pivots.Count >= 2) yield return (pivots[0].Price, pivots[1].Price);
        if (pivots.Count >= 4) yield return (pivots[2].Price, pivots[3].Price);
    }
}
