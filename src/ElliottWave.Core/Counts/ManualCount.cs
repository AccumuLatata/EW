namespace ElliottWave;

public readonly record struct ManualPivot(DateTime TimeUtc, SwingKind Kind, double Price = double.NaN);

public sealed record ManualCheck(
    bool Passed,
    PatternFamily Family,
    string FailedRule,
    Pattern? Count);

/// <summary>
/// Checks a hand-marked count against the catalog. Pivots must be bar extremes.
/// </summary>
public static class ManualCount
{
    public static ManualCheck Check(
        IReadOnlyList<Bar> bars,
        PatternFamily family,
        IReadOnlyList<ManualPivot> pivots)
    {
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(pivots);
        if (pivots.Count == 0)
            return new ManualCheck(false, family, "Pivot sequence", null);

        var swings = new List<Swing>(pivots.Count);
        int previous = -1;
        for (int i = 0; i < pivots.Count; i++)
        {
            Bar? bar = Find(bars, pivots[i].TimeUtc);
            if (bar is not Bar found || found.Index <= previous)
                return new ManualCheck(false, family, "Pivot sequence", null);

            double price = pivots[i].Kind == SwingKind.High ? found.High : found.Low;
            if (double.IsFinite(pivots[i].Price) && !IsBarExtreme(found, pivots[i].Kind, pivots[i].Price))
                return new ManualCheck(false, family, "Pivot is not a bar extreme", null);

            swings.Add(new Swing(i, found.Index, found.TimeUtc, price, pivots[i].Kind, false));
            previous = found.Index;
        }

        WaveDirection direction = swings[0].Kind == SwingKind.Low ? WaveDirection.Bullish : WaveDirection.Bearish;
        Pattern? count = Build(bars, family, direction, swings, out string failed);
        if (count is null)
            return new ManualCheck(false, family, failed, null);
        return new ManualCheck(true, family, "", count);
    }

    public static bool IsBarExtreme(Bar bar, SwingKind kind, double price)
    {
        double extreme = kind == SwingKind.High ? bar.High : bar.Low;
        return Math.Abs(extreme - price) <= PriceMath.Epsilon(extreme);
    }

    private static Pattern? Build(
        IReadOnlyList<Bar> bars,
        PatternFamily family,
        WaveDirection direction,
        IReadOnlyList<Swing> swings,
        out string failed)
    {
        failed = "Pivot sequence";
        if (family == PatternFamily.Impulse)
        {
            string? rule = ImpulseScanner.FailedRule(bars, direction, swings);
            if (rule is not null)
            {
                failed = rule;
                return null;
            }

            return ImpulseScanner.Accept(bars, direction, swings);
        }

        if (family is PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal)
        {
            Pattern? diagonal = Diagonal.Classify(direction, swings);
            if (diagonal is null || diagonal.Family != family)
            {
                failed = DiagonalFailure(direction, swings, family);
                return null;
            }

            return diagonal;
        }

        if (family is PatternFamily.Zigzag or PatternFamily.RegularFlat or PatternFamily.ExpandedFlat or PatternFamily.RunningFlat)
        {
            Pattern? match = Corrective.Monowaves(direction, swings).FirstOrDefault(pattern => pattern.Family == family);
            if (match is null)
            {
                failed = CorrectiveFailure(direction, swings, family);
                return null;
            }

            return match;
        }

        if (family is PatternFamily.ContractingTriangle or PatternFamily.BarrierTriangle or PatternFamily.ExpandingTriangle)
        {
            Pattern? triangle = Triangle.Classify(direction, swings);
            if (triangle is null || triangle.Family != family)
            {
                failed = TriangleFailure(direction, swings);
                return null;
            }

            return triangle;
        }

        if (family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree)
        {
            Pattern? combination = Combination(bars, family, swings);
            if (combination is null)
            {
                failed = CombinationFailure(direction, swings, family);
                return null;
            }

            return combination;
        }

        failed = family.ToString();
        return null;
    }

    private static Pattern? Combination(
        IReadOnlyList<Bar> bars,
        PatternFamily family,
        IReadOnlyList<Swing> swings)
    {
        int step = Math.Max(1, swings.Count);
        List<Pattern> found = CorrectiveScanner.Find(bars, swings, step);
        if (family is PatternFamily.DoubleThree or PatternFamily.TripleThree)
            found.AddRange(TriangleScanner.Find(swings, step, found));

        return found.FirstOrDefault(pattern =>
            pattern.Family == family
            && pattern.Origin.BarIndex == swings[0].BarIndex
            && pattern.End.BarIndex == swings[^1].BarIndex
            && pattern.Pivots.Count == swings.Count);
    }

    private static string CombinationFailure(WaveDirection direction, IReadOnlyList<Swing> pivots, PatternFamily family)
    {
        int expected = family is PatternFamily.TripleZigzag or PatternFamily.TripleThree ? 12 : 8;
        if (pivots.Count != expected)
            return "Pivot sequence";

        bool xBreaks = direction == WaveDirection.Bullish
            ? PriceMath.Less(pivots[4].Price, pivots[0].Price)
            : PriceMath.Greater(pivots[4].Price, pivots[0].Price);
        if (family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag && xBreaks)
            return "Wave X of a double or triple zigzag does not pass the origin of W";
        if (family == PatternFamily.DoubleZigzag)
            return "A double zigzag is two zigzags joined by one corrective X, labeled W-X-Y";
        if (family == PatternFamily.TripleZigzag)
            return "A triple zigzag is three zigzags joined by two corrective X waves, labeled W-X-Y-X-Z";
        if (family == PatternFamily.DoubleThree)
            return "A double three is a sideways W-X-Y";
        return "A triple three is a sideways W-X-Y-X-Z";
    }

    private static string DiagonalFailure(WaveDirection direction, IReadOnlyList<Swing> pivots, PatternFamily family)
    {
        if (pivots.Count != 6)
            return "Pivot sequence";

        int sign = PriceMath.Sign(direction);
        double wave1 = (pivots[1].Price - pivots[0].Price) * sign;
        double wave2 = (pivots[1].Price - pivots[2].Price) * sign;
        double wave3 = (pivots[3].Price - pivots[2].Price) * sign;
        double wave4 = (pivots[3].Price - pivots[4].Price) * sign;
        double wave5 = (pivots[5].Price - pivots[4].Price) * sign;
        if (wave1 <= 0 || wave2 <= 0 || wave3 <= 0 || wave4 <= 0 || wave5 <= 0)
            return "Pivot sequence";

        bool wave2Holds = direction == WaveDirection.Bullish
            ? PriceMath.Greater(pivots[2].Price, pivots[0].Price)
            : PriceMath.Less(pivots[2].Price, pivots[0].Price);
        if (!wave2Holds)
            return "Wave 2 of a diagonal does not pass the start of wave 1";

        bool overlap = direction == WaveDirection.Bullish
            ? !PriceMath.Greater(pivots[4].Price, pivots[1].Price)
            : !PriceMath.Less(pivots[4].Price, pivots[1].Price);
        bool beyondOrigin = direction == WaveDirection.Bullish
            ? PriceMath.Less(pivots[4].Price, pivots[0].Price)
            : PriceMath.Greater(pivots[4].Price, pivots[0].Price);
        if (!overlap || beyondOrigin)
            return "Wave 4's pivot enters the price span of wave 1";

        bool wave3Beyond = direction == WaveDirection.Bullish
            ? PriceMath.Greater(pivots[3].Price, pivots[1].Price)
            : PriceMath.Less(pivots[3].Price, pivots[1].Price);
        if (!wave3Beyond)
            return "A contracting diagonal has converging boundaries through waves 1–3 and 2–4";

        bool priceShortest = !PriceMath.Greater(wave3, wave1) && !PriceMath.Greater(wave3, wave5);
        double percent1 = Percent(wave1, pivots[0].Price);
        double percent3 = Percent(wave3, pivots[2].Price);
        double percent5 = Percent(wave5, pivots[4].Price);
        bool percentShortest = !PriceMath.Greater(percent3, percent1) && !PriceMath.Greater(percent3, percent5);
        if (priceShortest || percentShortest)
            return "Wave 3 of a diagonal is never the shortest of waves 1, 3, and 5";

        if (family == PatternFamily.ExpandingDiagonal)
            return "An expanding diagonal has diverging boundaries and the mirror length rules";
        return "A contracting diagonal has converging boundaries through waves 1–3 and 2–4";
    }

    private static string CorrectiveFailure(WaveDirection direction, IReadOnlyList<Swing> pivots, PatternFamily family)
    {
        if (pivots.Count != 4)
            return "Pivot sequence";

        bool beyondOrigin = direction == WaveDirection.Bullish
            ? PriceMath.Less(pivots[2].Price, pivots[0].Price)
            : PriceMath.Greater(pivots[2].Price, pivots[0].Price);
        if (family == PatternFamily.Zigzag && beyondOrigin)
            return "Wave B does not pass the start of wave A";
        if (family != PatternFamily.Zigzag)
            return "Wave B does not pass the start of wave A";
        return "Pivot sequence";
    }

    private static string TriangleFailure(WaveDirection direction, IReadOnlyList<Swing> pivots)
    {
        if (pivots.Count != 6)
            return "Pivot sequence";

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

    private static double Percent(double length, double start) =>
        Math.Abs(start) < 1e-12 ? length : length / Math.Abs(start);

    private static Bar? Find(IReadOnlyList<Bar> bars, DateTime time)
    {
        foreach (Bar bar in bars)
        {
            if (bar.TimeUtc == time)
                return bar;
        }

        return null;
    }
}
