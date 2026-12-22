namespace ElliottWave;

public static class PatternRank
{
    public const double CoverageScoreFloor = 40;
    public const double ChildScoreShare = 0.30;
    public const double FrequencyPenalty = 4;
    public const int LatticeCap = 12;

    public static double RankingScore(Pattern pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        double score = pattern.Children.Count == 0
            ? pattern.NormalizedScore
            : ((1 - ChildScoreShare) * pattern.NormalizedScore) + (ChildScoreShare * pattern.Children.Average(child => child.NormalizedScore));
        return IsRare(pattern.Family) ? score - FrequencyPenalty : score;
    }

    private static bool IsRare(PatternFamily family) =>
        family is PatternFamily.TripleZigzag or PatternFamily.ExpandingTriangle or PatternFamily.ExpandingDiagonal or PatternFamily.TripleThree;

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
            .SelectMany(group => group.OrderByDescending(RankingScore).Take(width))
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
        return WithLattice(new CountSet(primary, alternate, plain.Notice), found, lastPrice, latestSwingBar, latestSwingPrice);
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
        return WithLattice(new CountSet(primary, null, notice), alive, double.NaN, latestSwingBar, latestSwingPrice);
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
            .ThenByDescending(RankingScore)
            .ThenBy(count => count.Origin.BarIndex)
            .ThenBy(count => FamilyOrder(count.Family))
            .FirstOrDefault();

        return WithLattice(new CountSet(primary, alternate), found, lastPrice, latestSwingBar, latestSwingPrice);
    }

    public static CountSet AttachLattice(
        CountSet chosen,
        IReadOnlyList<Pattern> found,
        double lastPrice,
        int latestSwingBar,
        double latestSwingPrice = double.NaN) =>
        WithLattice(chosen, found, lastPrice, latestSwingBar, latestSwingPrice);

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
        IReadOnlyList<Pattern> ranked = latestEndFirst ? candidates : PreferCoveringMotive(candidates);
        return latestEndFirst
            ? ranked
                .OrderByDescending(count => count.End.BarIndex)
                .ThenByDescending(RankingScore)
                .ThenBy(count => count.Origin.BarIndex)
                .ThenBy(count => FamilyOrder(count.Family))
                .First()
            : ranked
                .OrderByDescending(RankingScore)
                .ThenBy(count => count.Origin.BarIndex)
                .ThenBy(count => FamilyOrder(count.Family))
                .First();
    }

    // COUNT-6. A corrective covered by a motive on the same latest swing drops out.
    // COUNT-1 then decides among what remains. A motive below the floor does not suppress anything.
    private static List<Pattern> PreferCoveringMotive(IReadOnlyList<Pattern> candidates)
    {
        List<Pattern> sameSpan = candidates
            .Where(motive => candidates.Any(corrective => SameSpanCovers(motive, corrective)))
            .ToList();
        List<Pattern> kept = candidates
            .Where(candidate => IsMotive(candidate.Family) || !candidates.Any(motive => Covers(motive, candidate)))
            .Where(candidate => IsMotive(candidate.Family) || !sameSpan.Any(motive =>
                motive.End.BarIndex == candidate.End.BarIndex && motive.Origin.BarIndex <= candidate.Origin.BarIndex))
            .ToList();
        return kept.Count == 0 ? candidates.ToList() : kept;
    }

    private static bool Covers(Pattern motive, Pattern corrective)
    {
        if (!IsMotive(motive.Family) || IsMotive(corrective.Family))
            return false;
        if (motive.NormalizedScore < CoverageScoreFloor)
            return false;
        if (motive.End.BarIndex != corrective.End.BarIndex)
            return false;

        if (SameSpanCovers(motive, corrective))
            return true;

        if (motive.Origin.BarIndex >= corrective.Origin.BarIndex)
            return false;

        foreach (Swing pivot in corrective.Pivots)
        {
            if (!motive.Pivots.Any(item => SamePivot(item, pivot)))
                return false;
        }

        return true;
    }

    private static bool SameSpanCovers(Pattern motive, Pattern corrective)
    {
        if (!IsMotive(motive.Family) || IsMotive(corrective.Family))
            return false;
        if (motive.NormalizedScore < CoverageScoreFloor || motive.Children.Count == 0)
            return false;
        return corrective.Origin.BarIndex == motive.Origin.BarIndex
            && corrective.End.BarIndex == motive.End.BarIndex;
    }

    private static bool IsMotive(PatternFamily family) =>
        family is PatternFamily.Impulse or PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal;

    private static bool SamePivot(Swing left, Swing right) =>
        left.BarIndex == right.BarIndex
        && Math.Abs(left.Price - right.Price) <= PriceMath.Epsilon(right.Price);

    private static CountSet WithLattice(
        CountSet chosen,
        IReadOnlyList<Pattern> found,
        double lastPrice,
        int latestSwingBar,
        double latestSwingPrice)
    {
        if (chosen.Primary is null)
            return chosen with { Lattice = [] };

        List<Pattern> alive = found
            .Where(count => !FailedHard(count) && !LiveRules.Touched(count, lastPrice))
            .ToList();
        return chosen with { Lattice = BuildLattice(alive, chosen.Primary, chosen.Alternate, latestSwingBar, latestSwingPrice) };
    }

    public static IReadOnlyList<LatticeMember> BuildLattice(
        IReadOnlyList<Pattern> alive,
        Pattern primary,
        Pattern? alternate,
        int latestSwingBar,
        double latestSwingPrice)
    {
        var picked = new List<Pattern>();
        AddLattice(picked, primary);
        if (alternate is not null)
            AddLattice(picked, alternate);

        int latest = latestSwingBar >= 0
            ? latestSwingBar
            : alive.Count == 0 ? -1 : alive.Max(count => count.End.BarIndex);
        foreach (Pattern candidate in Ranked(alive.Where(count => EndsOn(count, latest, latestSwingPrice))))
            AddLattice(picked, candidate);

        foreach (string degree in alive.Select(count => count.Degree).Distinct(StringComparer.Ordinal).OrderBy(DegreeIndex).ThenBy(degree => degree, StringComparer.Ordinal))
        {
            Pattern? best = Ranked(alive.Where(count =>
                    count.Phase == PatternPhase.Complete
                    && string.Equals(count.Degree, degree, StringComparison.Ordinal)))
                .FirstOrDefault();
            if (best is not null)
                AddLattice(picked, best);
        }

        return picked.Select(LatticeMember.From).ToArray();
    }

    private static IEnumerable<Pattern> Ranked(IEnumerable<Pattern> patterns) =>
        patterns
            .OrderByDescending(RankingScore)
            .ThenBy(count => count.Origin.BarIndex)
            .ThenBy(count => FamilyOrder(count.Family))
            .ThenBy(count => count.End.BarIndex)
            .ThenBy(LatticeMember.StableId, StringComparer.Ordinal);

    private static void AddLattice(List<Pattern> picked, Pattern candidate)
    {
        if (picked.Any(existing => SameLatticeCount(existing, candidate)))
            return;
        if (picked.Count >= LatticeCap)
            return;
        picked.Add(candidate);
    }

    private static bool SameLatticeCount(Pattern left, Pattern right) =>
        left.Family == right.Family
        && left.Origin.BarIndex == right.Origin.BarIndex
        && left.End.BarIndex == right.End.BarIndex
        && left.SamePivots(right);

    private static int DegreeIndex(string degree)
    {
        int index = Array.IndexOf(Degree.SmallestToLargest, degree);
        return index < 0 ? int.MaxValue : index;
    }

    private static bool FailedHard(Pattern pattern) =>
        pattern.Rules.Any(rule => rule.Required && !rule.Passed)
        || pattern.Children.Any(FailedHard);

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
