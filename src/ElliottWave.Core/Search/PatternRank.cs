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

    public static CountSet Choose(IReadOnlyList<Pattern> found, double lastPrice, int latestSwingBar)
    {
        ArgumentNullException.ThrowIfNull(found);
        List<Pattern> alive = found
            .Where(count => !FailedHard(count) && !LiveRules.Touched(count, lastPrice))
            .ToList();
        if (alive.Count == 0)
            return CountSet.Empty;

        int latest = latestSwingBar >= 0 ? latestSwingBar : alive.Max(count => count.End.BarIndex);
        List<Pattern> current = alive.Where(count => count.End.BarIndex == latest).ToList();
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

        return PivotChanges(candidate, primary) >= 2;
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
