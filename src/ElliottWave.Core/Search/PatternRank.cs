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

    public static List<Pattern> TakeBestFromStart(IReadOnlyList<Pattern> patterns, int width)
    {
        if (patterns.Count <= width)
            return patterns.ToList();

        return patterns
            .GroupBy(pattern => (pattern.Origin.Sequence, pattern.Family))
            .SelectMany(group => group
                .OrderByDescending(pattern => pattern.NormalizedScore)
                .ThenByDescending(pattern => pattern.End.BarIndex)
                .Take(width))
            .ToList();
    }

    public static List<Pattern> TakeBest(IReadOnlyList<Pattern> patterns, int width)
    {
        if (patterns.Count <= width)
            return patterns.ToList();

        return patterns
            .GroupBy(pattern => (pattern.Origin.Sequence, pattern.End.Sequence, pattern.Family))
            .SelectMany(group => group.OrderByDescending(pattern => pattern.NormalizedScore).Take(width))
            .ToList();
    }

    public static CountSet Choose(IReadOnlyList<Pattern> found)
    {
        if (found.Count == 0)
            return CountSet.Empty;

        Pattern primary = found
            .OrderByDescending(count => count.End.BarIndex)
            .ThenByDescending(count => count.NormalizedScore)
            .ThenBy(count => count.Origin.BarIndex)
            .ThenBy(count => FamilyOrder(count.Family))
            .First();

        Pattern? alternate = found
            .Where(count => !count.SamePivots(primary))
            .OrderByDescending(count => count.End.BarIndex == primary.End.BarIndex)
            .ThenByDescending(count => count.NormalizedScore)
            .ThenBy(count => count.Origin.BarIndex)
            .ThenBy(count => FamilyOrder(count.Family))
            .FirstOrDefault();

        return new CountSet(primary, alternate);
    }
}
