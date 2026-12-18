namespace ElliottWave;

/// <summary>
/// Orthodox impulse rules from Frost and Prechter.
/// Wave 2 cannot retrace 100% or more of wave 1.
/// Wave 3 is never the shortest of waves 1, 3, and 5, in price and in percent.
/// Wave 4 cannot enter wave 1 price territory. Diagonals, which allow overlap, are not this pattern.
/// A fifth-wave truncation stays valid.
/// </summary>
public static class Impulse
{
    public static ImpulseInspection Inspect(WaveDirection direction, IReadOnlyList<Swing> pivots)
    {
        ArgumentNullException.ThrowIfNull(pivots);
        if (pivots.Count != 6)
            throw new ArgumentException("An impulse is inspected on six pivots.", nameof(pivots));

        double sign = PriceMath.Sign(direction);
        Swing p0 = pivots[0];
        Swing p1 = pivots[1];
        Swing p2 = pivots[2];
        Swing p3 = pivots[3];
        Swing p4 = pivots[4];
        Swing p5 = pivots[5];

        double wave1 = (p1.Price - p0.Price) * sign;
        double wave3 = (p3.Price - p2.Price) * sign;
        double wave5 = (p5.Price - p4.Price) * sign;
        double wave2Retrace = wave1 > 0 ? ((p1.Price - p2.Price) * sign) / wave1 : double.NaN;
        double wave4Retrace = wave3 > 0 ? ((p3.Price - p4.Price) * sign) / wave3 : double.NaN;

        var rules = new List<RuleCheck>
        {
            Directions(direction, pivots),
            Wave2Holds(direction, p0, p2, wave2Retrace),
            Wave3BeyondWave1(direction, p1, p3),
            Wave3NotShortest(wave1, wave3, wave5, p0.Price, p2.Price, p4.Price),
            NoOverlap(direction, p1, p4),
            Wave5Progress(direction, p3, p5),
        };

        bool truncated = !PriceMath.Greater((p5.Price - p3.Price) * sign, 0);
        bool valid = rules.Where(rule => rule.Required).All(rule => rule.Passed)
            && wave1 > 0 && wave3 > 0 && wave5 > 0;

        double invalidation = p0.Price;
        string invalidationRule = direction == WaveDirection.Bullish
            ? "A print through the start of wave 1 removes this impulse."
            : "A print through the start of wave 1 removes this impulse.";

        return new ImpulseInspection(
            valid,
            truncated,
            wave1,
            wave3,
            wave5,
            wave2Retrace,
            wave4Retrace,
            invalidation,
            invalidationRule,
            rules);
    }

    private static RuleCheck Directions(WaveDirection direction, IReadOnlyList<Swing> pivots)
    {
        SwingKind even = direction == WaveDirection.Bullish ? SwingKind.Low : SwingKind.High;
        SwingKind odd = direction == WaveDirection.Bullish ? SwingKind.High : SwingKind.Low;
        bool kinds = true;
        bool ordered = true;
        for (int i = 0; i < pivots.Count; i++)
        {
            kinds &= pivots[i].Kind == (i % 2 == 0 ? even : odd);
            if (i > 0)
                ordered &= pivots[i].BarIndex > pivots[i - 1].BarIndex;
        }

        bool passed = kinds && ordered;
        return new RuleCheck(
            "Pivot sequence",
            passed,
            true,
            passed
                ? "Pivots alternate and move forward."
                : "Pivots must alternate high and low and move forward in time.");
    }

    private static RuleCheck Wave2Holds(WaveDirection direction, Swing origin, Swing wave2, double retrace)
    {
        bool passed = direction == WaveDirection.Bullish
            ? PriceMath.Greater(wave2.Price, origin.Price)
            : PriceMath.Less(wave2.Price, origin.Price);

        string detail = passed
            ? $"Wave 2 retraced {Percent(retrace)} and held beyond the start of wave 1."
            : "Wave 2 retraced 100% or more of wave 1.";
        return new RuleCheck("Wave 2 never passes the start of wave 1", passed, true, detail);
    }

    private static RuleCheck Wave3BeyondWave1(WaveDirection direction, Swing wave1End, Swing wave3End)
    {
        bool passed = direction == WaveDirection.Bullish
            ? PriceMath.Greater(wave3End.Price, wave1End.Price)
            : PriceMath.Less(wave3End.Price, wave1End.Price);

        return new RuleCheck(
            "Wave 3 exceeds the end of wave 1",
            passed,
            true,
            passed
                ? "Wave 3 took out the end of wave 1."
                : "Wave 3 failed to exceed wave 1, so this is not an impulse.");
    }

    private static RuleCheck Wave3NotShortest(
        double wave1,
        double wave3,
        double wave5,
        double start1,
        double start3,
        double start5)
    {
        bool priceShortest = !PriceMath.Greater(wave3, wave1) && !PriceMath.Greater(wave3, wave5);
        double percent1 = PercentMove(wave1, start1);
        double percent3 = PercentMove(wave3, start3);
        double percent5 = PercentMove(wave5, start5);
        bool percentShortest = !PriceMath.Greater(percent3, percent1) && !PriceMath.Greater(percent3, percent5);
        bool passed = wave1 > 0 && wave3 > 0 && wave5 > 0 && !priceShortest && !percentShortest;

        string detail = passed
            ? $"Wave 3 is {wave3 / wave1:0.###} x wave 1 in price and is not the shortest leg."
            : "Wave 3 is the shortest of waves 1, 3, and 5 in price or in percent.";
        return new RuleCheck("Wave 3 is never the shortest of waves 1, 3, and 5", passed, true, detail);
    }

    private static RuleCheck NoOverlap(WaveDirection direction, Swing wave1End, Swing wave4End)
    {
        bool passed = direction == WaveDirection.Bullish
            ? PriceMath.Greater(wave4End.Price, wave1End.Price)
            : PriceMath.Less(wave4End.Price, wave1End.Price);

        return new RuleCheck(
            "Wave 4 does not enter wave 1 price territory",
            passed,
            true,
            passed
                ? "Wave 4 held clear of wave 1."
                : "Wave 4 overlapped wave 1. Overlap belongs to a diagonal, not an impulse.");
    }

    private static RuleCheck Wave5Progress(WaveDirection direction, Swing wave3End, Swing wave5End)
    {
        bool exceeded = direction == WaveDirection.Bullish
            ? PriceMath.Greater(wave5End.Price, wave3End.Price)
            : PriceMath.Less(wave5End.Price, wave3End.Price);

        return new RuleCheck(
            "Wave 5 exceeds wave 3",
            exceeded,
            false,
            exceeded
                ? "Wave 5 made a new extreme."
                : "Wave 5 truncated. A truncation is allowed when the other impulse rules hold.");
    }

    private static double PercentMove(double length, double startPrice)
    {
        double basis = Math.Abs(startPrice);
        return basis < 1e-12 ? length : length / basis;
    }

    public static string Percent(double ratio) =>
        double.IsFinite(ratio) ? ratio.ToString("0.0%", System.Globalization.CultureInfo.InvariantCulture) : "n/a";
}

public sealed record ImpulseInspection(
    bool IsValid,
    bool Truncated,
    double Wave1,
    double Wave3,
    double Wave5,
    double Wave2Retrace,
    double Wave4Retrace,
    double InvalidationPrice,
    string InvalidationRule,
    IReadOnlyList<RuleCheck> Rules);
