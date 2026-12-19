namespace ElliottWave;

public static class PatternRank
{
    public static int FamilyOrder(PatternFamily family) => family switch
    {
        PatternFamily.Impulse => 0,
        PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal => 1,
        PatternFamily.Zigzag => 2,
        PatternFamily.DoubleZigzag => 3,
        PatternFamily.TripleZigzag => 4,
        PatternFamily.RegularFlat => 5,
        PatternFamily.ExpandedFlat => 6,
        PatternFamily.RunningFlat => 7,
        PatternFamily.ContractingTriangle or PatternFamily.BarrierTriangle or PatternFamily.ExpandingTriangle => 8,
        PatternFamily.DoubleThree => 9,
        PatternFamily.TripleThree => 10,
        _ => 20,
    };

    public static List<Pattern> TakeBest(IReadOnlyList<Pattern> patterns, int width)
    {
        if (patterns.Count <= width)
            return patterns.ToList();

        return patterns
            .GroupBy(pattern => (pattern.Origin.Sequence, pattern.End.Sequence, pattern.Family))
            .SelectMany(group => group.OrderByDescending(pattern => pattern.NormalizedScore).Take(width))
            .ToList();
    }

    public static CountSet Choose(IReadOnlyList<Pattern> found) => Choose(found, double.NaN, -1);

    public static CountSet Choose(
        IReadOnlyList<Pattern> found,
        double lastPrice,
        int latestSwingBar,
        double latestSwingPrice,
        BiasMode bias,
        Pattern? higherTimeframe)
    {
        CountSet plain = Choose(found, lastPrice, latestSwingBar, latestSwingPrice);
        if (bias == BiasMode.Off || higherTimeframe is null)
            return plain;
        ImpliedTrend preferred = bias == BiasMode.AgainstHigherTimeframe
            ? Trend.Opposite(Trend.Of(higherTimeframe))
            : Trend.Of(higherTimeframe);
        if (preferred == ImpliedTrend.Neutral)
            return plain;

        List<Pattern> alive = found
            .Where(count => !FailedHard(count) && !LiveRules.Touched(count, lastPrice))
            .ToList();
        ImpliedTrend other = Trend.Opposite(preferred);
        List<Pattern> matching = alive.Where(count => Trend.Of(count) == preferred).ToList();
        List<Pattern> opposite = alive.Where(count => Trend.Of(count) == other).ToList();
        if (matching.Count == 0 && opposite.Count == 0)
            return plain;
        if (matching.Count == 0)
            return Directional(opposite, alive, latestSwingBar, latestSwingPrice, plain.Notice);

        int latest = latestSwingBar >= 0 ? latestSwingBar : alive.Max(count => count.End.BarIndex);
        List<Pattern> current = matching.Where(count => EndsOn(count, latest, latestSwingPrice)).ToList();
        Pattern primary = current.Count > 0 ? Best(current, latestEndFirst: false) : Best(matching, latestEndFirst: true);
        Pattern? alternate = opposite.Count == 0
            ? null
            : opposite.Any(count => EndsOn(count, latest, latestSwingPrice))
                ? Best(opposite.Where(count => EndsOn(count, latest, latestSwingPrice)).ToList(), latestEndFirst: false)
                : Best(opposite, latestEndFirst: true);
        return new CountSet(primary, alternate, plain.Notice);
    }

    private static CountSet Directional(
        List<Pattern> directional,
        List<Pattern> alive,
        int latestSwingBar,
        double latestSwingPrice,
        string? notice)
    {
        int latest = latestSwingBar >= 0 ? latestSwingBar : alive.Max(count => count.End.BarIndex);
        List<Pattern> current = directional.Where(count => EndsOn(count, latest, latestSwingPrice)).ToList();
        Pattern primary = current.Count > 0 ? Best(current, latestEndFirst: false) : Best(directional, latestEndFirst: true);
        return new CountSet(primary, null, notice);
    }

    public static CountSet Choose(IReadOnlyList<Pattern> found, double lastPrice, int latestSwingBar, double latestSwingPrice = double.NaN)
    {
        ArgumentNullException.ThrowIfNull(found);
        List<Pattern> alive = found
            .Where(count => !FailedHard(count) && !LiveRules.Touched(count, lastPrice))
            .ToList();
        if (alive.Count == 0)
            return CountSet.Empty;

        int latest = latestSwingBar >= 0 ? latestSwingBar : alive.Max(count => count.End.BarIndex);
        List<Pattern> current = alive.Where(count => EndsOn(count, latest, latestSwingPrice)).ToList();
        Pattern primary = current.Count > 0 ? Best(current, latestEndFirst: false) : Best(alive, latestEndFirst: true);

        Pattern? alternate = alive
            .Where(count => StructurallyDifferent(count, primary))
            .OrderByDescending(count => count.End.BarIndex == latest)
            .ThenByDescending(count => count.NormalizedScore)
            .ThenBy(count => count.Origin.BarIndex)
            .ThenBy(count => FamilyOrder(count.Family))
            .FirstOrDefault();

        return new CountSet(primary, alternate);
    }

    public static bool StructurallyDifferent(Pattern candidate, Pattern primary)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(primary);
        if (candidate.Family != primary.Family)
            return true;
        if (OneBarShift(candidate, primary))
            return false;

        return PivotChanges(candidate, primary) >= 2;
    }

    private static bool EndsOn(Pattern count, int latestBar, double latestPrice)
    {
        if (count.End.BarIndex != latestBar)
            return false;
        if (!double.IsFinite(latestPrice))
            return true;
        return Math.Abs(count.End.Price - latestPrice) <= PriceMath.Epsilon(latestPrice);
    }

    private static bool OneBarShift(Pattern candidate, Pattern primary)
    {
        if (candidate.Pivots.Count != primary.Pivots.Count)
            return false;

        bool moved = false;
        for (int i = 0; i < candidate.Pivots.Count; i++)
        {
            int delta = Math.Abs(candidate.Pivots[i].BarIndex - primary.Pivots[i].BarIndex);
            if (delta > 1)
                return false;
            if (delta == 1)
                moved = true;
        }

        return moved;
    }

    private static Pattern Best(IReadOnlyList<Pattern> candidates, bool latestEndFirst)
    {
        return latestEndFirst
            ? candidates
                .OrderByDescending(count => count.End.BarIndex)
                .ThenByDescending(count => count.NormalizedScore)
                .ThenBy(count => count.Origin.BarIndex)
                .ThenBy(count => FamilyOrder(count.Family))
                .First()
            : candidates
                .OrderByDescending(count => count.NormalizedScore)
                .ThenBy(count => count.Origin.BarIndex)
                .ThenBy(count => FamilyOrder(count.Family))
                .First();
    }

    private static bool FailedHard(Pattern pattern) =>
        pattern.Rules.Any(rule => rule.Required && !rule.Passed);

    private static int PivotChanges(Pattern candidate, Pattern primary)
    {
        int shared = Math.Min(candidate.Pivots.Count, primary.Pivots.Count);
        int changes = Math.Abs(candidate.Pivots.Count - primary.Pivots.Count);
        for (int i = 0; i < shared; i++)
        {
            if (candidate.Pivots[i].BarIndex != primary.Pivots[i].BarIndex)
                changes++;
        }

        return changes;
    }
}
