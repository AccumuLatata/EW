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

        var accepted = new Dictionary<(int Origin, int End), HashSet<PatternFamily>>();
        Remember(chosen.Primary, accepted);
        if (chosen.Alternate is Pattern alternate)
            Remember(alternate, accepted);
        foreach (LatticeMember member in chosen.Members)
            Remember(member.Count, accepted);
        foreach (Pattern pattern in found)
            Remember(pattern, accepted);

        var verdicts = new List<FamilyVerdict>();
        foreach (((int origin, int end), HashSet<PatternFamily> families) in accepted)
            verdicts.AddRange(ForSpan(bars, swings, families, maxSwingStep, origin, end));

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

    private static void Remember(Pattern count, Dictionary<(int Origin, int End), HashSet<PatternFamily>> accepted)
    {
        (int Origin, int End) span = (count.Origin.BarIndex, count.End.BarIndex);
        if (!accepted.TryGetValue(span, out HashSet<PatternFamily>? families))
        {
            families = [];
            accepted[span] = families;
        }

        families.Add(count.Family);
        foreach (Pattern child in count.Children)
            Remember(child, accepted);
    }

    private static List<FamilyVerdict> ForSpan(
        IReadOnlyList<Bar> bars,
        IReadOnlyList<Swing> swings,
        HashSet<PatternFamily> accepted,
        int maxSwingStep,
        int origin,
        int end)
    {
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
            {
                (PatternFamily family, string rule) = DiagonalFailure(direction, pivots);
                rejected.Add((family, rule));
            }
            if (Triangle.Classify(direction, pivots) is null)
                rejected.Add((PatternFamily.ContractingTriangle, TriangleRule(direction, pivots)));
        });
        Walk(swings, maxSwingStep, 4, origin, end, pivots =>
        {
            WaveDirection direction = pivots[0].Kind == SwingKind.Low ? WaveDirection.Bullish : WaveDirection.Bearish;
            if (Corrective.Monowaves(direction, pivots).Any(pattern => pattern.Family == PatternFamily.Zigzag))
                return;
            string? rule = ZigzagRule(direction, pivots);
            if (rule is not null)
                rejected.Add((PatternFamily.Zigzag, rule));
        });
        return rejected;
    }

    private static (PatternFamily Family, string Rule) DiagonalFailure(WaveDirection direction, IReadOnlyList<Swing> pivots)
    {
        int sign = PriceMath.Sign(direction);
        double wave1 = (pivots[1].Price - pivots[0].Price) * sign;
        double wave2 = (pivots[1].Price - pivots[2].Price) * sign;
        double wave3 = (pivots[3].Price - pivots[2].Price) * sign;
        double wave4 = (pivots[3].Price - pivots[4].Price) * sign;
        double wave5 = (pivots[5].Price - pivots[4].Price) * sign;
        if (wave1 <= 0 || wave2 <= 0 || wave3 <= 0 || wave4 <= 0 || wave5 <= 0)
            return (PatternFamily.ContractingDiagonal, "Pivot sequence");

        bool wave2Holds = direction == WaveDirection.Bullish
            ? PriceMath.Greater(pivots[2].Price, pivots[0].Price)
            : PriceMath.Less(pivots[2].Price, pivots[0].Price);
        if (!wave2Holds)
            return (PatternFamily.ContractingDiagonal, "Wave 2 of a diagonal does not pass the start of wave 1");

        bool overlap = direction == WaveDirection.Bullish
            ? !PriceMath.Greater(pivots[4].Price, pivots[1].Price)
            : !PriceMath.Less(pivots[4].Price, pivots[1].Price);
        bool beyondOrigin = direction == WaveDirection.Bullish
            ? PriceMath.Less(pivots[4].Price, pivots[0].Price)
            : PriceMath.Greater(pivots[4].Price, pivots[0].Price);
        if (!overlap || beyondOrigin)
            return (PatternFamily.ContractingDiagonal, "Wave 4's pivot enters the price span of wave 1");

        bool wave3Beyond = direction == WaveDirection.Bullish
            ? PriceMath.Greater(pivots[3].Price, pivots[1].Price)
            : PriceMath.Less(pivots[3].Price, pivots[1].Price);
        if (!wave3Beyond)
            return (PatternFamily.ContractingDiagonal, "A contracting diagonal has converging boundaries through waves 1–3 and 2–4");

        bool priceShortest = !PriceMath.Greater(wave3, wave1) && !PriceMath.Greater(wave3, wave5);
        double percent1 = Percent(wave1, pivots[0].Price);
        double percent3 = Percent(wave3, pivots[2].Price);
        double percent5 = Percent(wave5, pivots[4].Price);
        bool percentShortest = !PriceMath.Greater(percent3, percent1) && !PriceMath.Greater(percent3, percent5);
        if (priceShortest || percentShortest)
            return (PatternFamily.ContractingDiagonal, "Wave 3 of a diagonal is never the shortest of waves 1, 3, and 5");

        bool expandingLengths = wave3 > wave1 && wave5 > wave3 && wave4 > wave2;
        if (expandingLengths)
            return (PatternFamily.ExpandingDiagonal, "An expanding diagonal has diverging boundaries and the mirror length rules");
        return (PatternFamily.ContractingDiagonal, "A contracting diagonal has converging boundaries through waves 1–3 and 2–4");
    }

    private static double Percent(double length, double start) =>
        Math.Abs(start) < 1e-12 ? length : length / Math.Abs(start);

    private static string TriangleRule(WaveDirection direction, IReadOnlyList<Swing> pivots)
    {
        bool cPassesA = direction == WaveDirection.Bullish
            ? PriceMath.Greater(pivots[3].Price, pivots[1].Price)
            : PriceMath.Less(pivots[3].Price, pivots[1].Price);
        bool dPassesB = direction == WaveDirection.Bullish
            ? PriceMath.Less(pivots[4].Price, pivots[2].Price)
            : PriceMath.Greater(pivots[4].Price, pivots[2].Price);
        if (cPassesA || dPassesB)
            return "Contracting triangle: C does not pass the end of A, D does not pass the end of B, and E does not pass the end of C";
        return "Contracting triangle: boundaries through A–C and B–D converge";
    }

    private static string? ZigzagRule(WaveDirection direction, IReadOnlyList<Swing> pivots)
    {
        bool beyondOrigin = direction == WaveDirection.Bullish
            ? PriceMath.Less(pivots[2].Price, pivots[0].Price)
            : PriceMath.Greater(pivots[2].Price, pivots[0].Price);
        if (beyondOrigin)
            return "Wave B does not pass the start of wave A";
        return null;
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
        WaveDirection direction = swings[chosen[0]].Kind == SwingKind.Low ? WaveDirection.Bullish : WaveDirection.Bearish;
        for (int index = previous + 1; index <= last; index += 2)
        {
            if (!ImpulseScanner.LegIsExtreme(swings, direction, depth, previous, index))
                continue;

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
