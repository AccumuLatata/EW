namespace ElliottWave;

/// <summary>
/// Stores accepted and rejected families for the spans of the selected count.
/// It does not change ranking, the lattice, or hard rules.
/// </summary>
public static class SpanAlternatives
{
    public static CountSet Attach(
        CountSet chosen,
        IReadOnlyList<Bar> bars,
        IReadOnlyList<Swing> swings,
        IReadOnlyList<Pattern> found,
        int maxSwingStep)
    {
        ArgumentNullException.ThrowIfNull(chosen);
        if (chosen.Primary is null)
            return chosen with { Alternatives = [] };

        var spans = new List<(int Origin, int End)>();
        CollectSpans(chosen.Primary, spans);
        if (chosen.Alternate is Pattern alternate)
            CollectSpans(alternate, spans);
        foreach (LatticeMember member in chosen.Members)
            CollectSpans(member.Count, spans);

        var verdicts = new List<FamilyVerdict>();
        foreach ((int origin, int end) in spans.Distinct())
            verdicts.AddRange(ForSpan(bars, swings, found, maxSwingStep, origin, end));

        return chosen with { Alternatives = verdicts };
    }

    public static IReadOnlyList<FamilyVerdict> For(CountSet counts, Pattern count)
    {
        ArgumentNullException.ThrowIfNull(counts);
        ArgumentNullException.ThrowIfNull(count);
        return counts.SpanFamilies
            .Where(item => item.OriginBar == count.Origin.BarIndex && item.EndBar == count.End.BarIndex)
            .ToArray();
    }

    public static IReadOnlyList<PanelRow> Rows(CountSet counts, Pattern count)
    {
        var rows = new List<PanelRow>();
        foreach (FamilyVerdict verdict in For(counts, count))
        {
            string text = verdict.Accepted
                ? "Accepted " + verdict.Family
                : "Rejected " + verdict.Family + ": " + verdict.FailedRule;
            rows.Add(new PanelRow(verdict.Accepted ? "AcceptedFamily" : "RejectedFamily", text, null));
        }

        return rows;
    }

    private static void CollectSpans(Pattern count, List<(int Origin, int End)> spans)
    {
        spans.Add((count.Origin.BarIndex, count.End.BarIndex));
        foreach (Pattern child in count.Children)
            CollectSpans(child, spans);
    }

    private static List<FamilyVerdict> ForSpan(
        IReadOnlyList<Bar> bars,
        IReadOnlyList<Swing> swings,
        IReadOnlyList<Pattern> found,
        int maxSwingStep,
        int origin,
        int end)
    {
        var accepted = found
            .Where(pattern => pattern.Origin.BarIndex == origin && pattern.End.BarIndex == end)
            .Select(pattern => pattern.Family)
            .ToHashSet();
        var verdicts = new List<FamilyVerdict>();
        foreach (PatternFamily family in accepted.OrderBy(family => family.ToString(), StringComparer.Ordinal))
            verdicts.Add(new FamilyVerdict(origin, end, family, true, ""));

        foreach ((PatternFamily family, string rule) in Rejected(bars, swings, maxSwingStep, origin, end))
        {
            if (accepted.Contains(family))
                continue;
            if (verdicts.Any(item => item.Family == family && !item.Accepted))
                continue;
            verdicts.Add(new FamilyVerdict(origin, end, family, false, rule));
        }

        return verdicts;
    }

    private static List<(PatternFamily Family, string Rule)> Rejected(
        IReadOnlyList<Bar> bars,
        IReadOnlyList<Swing> swings,
        int maxSwingStep,
        int origin,
        int end)
    {
        var rejected = new List<(PatternFamily Family, string Rule)>();
        Walk(swings, maxSwingStep, 6, origin, end, pivots =>
        {
            WaveDirection direction = pivots[0].Kind == SwingKind.Low ? WaveDirection.Bullish : WaveDirection.Bearish;
            string? impulse = ImpulseScanner.FailedRule(bars, direction, pivots);
            if (impulse is not null)
                rejected.Add((PatternFamily.Impulse, impulse));
            if (Diagonal.Classify(direction, pivots) is null)
                rejected.Add((PatternFamily.ContractingDiagonal, DiagonalRule(direction, pivots)));
            if (Triangle.Classify(direction, pivots) is null)
                rejected.Add((PatternFamily.ContractingTriangle, "Triangle"));
        });
        Walk(swings, maxSwingStep, 4, origin, end, pivots =>
        {
            WaveDirection direction = pivots[0].Kind == SwingKind.Low ? WaveDirection.Bullish : WaveDirection.Bearish;
            if (Corrective.Monowaves(direction, pivots).Count == 0)
                rejected.Add((PatternFamily.Zigzag, "Wave B does not pass the start of wave A."));
        });
        return rejected;
    }

    private static string DiagonalRule(WaveDirection direction, IReadOnlyList<Swing> pivots)
    {
        if (pivots.Count == 6)
        {
            bool overlap = direction == WaveDirection.Bullish
                ? !PriceMath.Greater(pivots[4].Price, pivots[1].Price)
                : !PriceMath.Less(pivots[4].Price, pivots[1].Price);
            if (!overlap)
                return "Wave 4's pivot enters the price span of wave 1";
        }

        return "ContractingDiagonal";
    }

    private static void Walk(
        IReadOnlyList<Swing> swings,
        int maxSwingStep,
        int pivotCount,
        int originBar,
        int endBar,
        Action<Swing[]> accept)
    {
        int origin = -1;
        int end = -1;
        for (int i = 0; i < swings.Count; i++)
        {
            if (swings[i].BarIndex == originBar)
                origin = i;
            if (swings[i].BarIndex == endBar)
                end = i;
        }

        if (origin < 0 || end <= origin)
            return;

        var chosen = new int[pivotCount];
        chosen[0] = origin;
        WalkFrom(swings, maxSwingStep, chosen, 1, origin, end, accept);
    }

    private static void WalkFrom(
        IReadOnlyList<Swing> swings,
        int maxSwingStep,
        int[] chosen,
        int depth,
        int previous,
        int end,
        Action<Swing[]> accept)
    {
        int last = Math.Min(end, previous + maxSwingStep);
        for (int index = previous + 1; index <= last; index += 2)
        {
            chosen[depth] = index;
            if (depth == chosen.Length - 1)
            {
                if (index != end)
                    continue;
                var pivots = new Swing[chosen.Length];
                for (int i = 0; i < chosen.Length; i++)
                    pivots[i] = swings[chosen[i]];
                accept(pivots);
            }
            else if (index < end)
            {
                WalkFrom(swings, maxSwingStep, chosen, depth + 1, index, end, accept);
            }
        }
    }
}
