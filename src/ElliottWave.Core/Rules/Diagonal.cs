namespace ElliottWave;

public static class Diagonal
{
    public const double ExpandingPenalty = Weights.ExpandingDiagonalPenalty;

    public static Pattern? Classify(WaveDirection direction, IReadOnlyList<Swing> pivots)
    {
        if (pivots.Count != 6)
            return null;

        Swing origin = pivots[0];
        Swing end1 = pivots[1];
        Swing end2 = pivots[2];
        Swing end3 = pivots[3];
        Swing end4 = pivots[4];
        Swing end5 = pivots[5];
        int sign = PriceMath.Sign(direction);
        double wave1 = (end1.Price - origin.Price) * sign;
        double wave2 = (end1.Price - end2.Price) * sign;
        double wave3 = (end3.Price - end2.Price) * sign;
        double wave4 = (end3.Price - end4.Price) * sign;
        double wave5 = (end5.Price - end4.Price) * sign;
        if (wave1 <= 0 || wave2 <= 0 || wave3 <= 0 || wave4 <= 0 || wave5 <= 0)
            return null;
        if (!HoldsOrigin(direction, origin, end2) || !Overlaps(direction, origin, end1, end4))
            return null;
        if (!Exceeds(direction, end3.Price, end1.Price) || Shortest(wave1, wave3, wave5, origin.Price, end2.Price, end4.Price))
            return null;

        bool converges = Apex(end1, end3, end2, end4) > Math.Max(end3.X, end4.X);
        bool diverges = Apex(end1, end3, end2, end4) < Math.Min(end1.X, end2.X);
        bool contracting = converges && wave3 < wave1 && wave5 < wave3 && wave4 < wave2;
        bool expanding = diverges && wave3 > wave1 && wave5 > wave3 && wave4 > wave2;
        if (!contracting && !expanding)
            return null;

        PatternFamily family = contracting ? PatternFamily.ContractingDiagonal : PatternFamily.ExpandingDiagonal;
        bool throwOver = ThrowOver(direction, end1, end3, end5);
        double award = throwOver ? Weights.ThrowOver : 0;
        double penalty = (expanding ? ExpandingPenalty : 0) + GuidelineMath.RightLook([wave1, wave3, wave5], wave2, wave4);
        double score = Math.Clamp((100 * award / Weights.ThrowOver) - penalty, 0, 100);
        var boundary = new TrendLine(end1.X, end1.Price, end3.X, end3.Price);
        ChannelEvidence throwLine = new(
            "Throw-over",
            new ChannelLine("1-3 boundary", end1.TimeUtc, end1.Price, end3.TimeUtc, end3.Price, end1.BarIndex, end3.BarIndex),
            new ChannelLine("1-3 boundary extended", end3.TimeUtc, end3.Price, end5.TimeUtc, boundary.PriceAt(end5.X), end3.BarIndex, end5.BarIndex),
            throwOver ? 0 : 1);
        return new Pattern(
            family,
            direction,
            Pattern.UnassignedDegree,
            pivots.ToArray(),
            [],
            PatternPhase.Complete,
            end5.IsDeveloping ? PivotStatus.Developing : PivotStatus.Confirmed,
            false,
            score,
            score,
            origin.Price,
            "Wave 2 does not pass the start of wave 1.",
            [new RuleCheck(family.ToString(), true, true, expanding ? "Expanding diagonal penalty 10." : "Contracting diagonal.")],
            [new FibEvidence("Throw-over", end4.TimeUtc, end5.TimeUtc, end4.Price, end5.Price, 1, throwOver ? 1 : 0, throwOver ? 0 : 1)],
            [throwLine],
            GuidelineDenominator: Weights.ThrowOver,
            GuidelinePenalty: penalty);
    }

    private static bool ThrowOver(WaveDirection direction, Swing wave1, Swing wave3, Swing wave5)
    {
        var boundary = new TrendLine(wave1.X, wave1.Price, wave3.X, wave3.Price);
        double line = boundary.PriceAt(wave5.X);
        return direction == WaveDirection.Bullish
            ? wave5.Price > line + PriceMath.Epsilon(line)
            : wave5.Price < line - PriceMath.Epsilon(line);
    }

    private static bool HoldsOrigin(WaveDirection direction, Swing origin, Swing wave2) =>
        direction == WaveDirection.Bullish
            ? PriceMath.Greater(wave2.Price, origin.Price)
            : PriceMath.Less(wave2.Price, origin.Price);

    private static bool Overlaps(WaveDirection direction, Swing origin, Swing wave1, Swing wave4)
    {
        bool belowWave1 = direction == WaveDirection.Bullish
            ? !PriceMath.Greater(wave4.Price, wave1.Price)
            : !PriceMath.Less(wave4.Price, wave1.Price);
        bool beyondOrigin = direction == WaveDirection.Bullish
            ? PriceMath.Less(wave4.Price, origin.Price)
            : PriceMath.Greater(wave4.Price, origin.Price);
        return belowWave1 && !beyondOrigin;
    }

    private static bool Exceeds(WaveDirection direction, double wave3, double wave1) =>
        direction == WaveDirection.Bullish
            ? PriceMath.Greater(wave3, wave1)
            : PriceMath.Less(wave3, wave1);

    private static bool Shortest(double wave1, double wave3, double wave5, double start1, double start3, double start5)
    {
        bool priceShortest = !PriceMath.Greater(wave3, wave1) && !PriceMath.Greater(wave3, wave5);
        bool percentShortest = !PriceMath.Greater(Percent(wave3, start3), Percent(wave1, start1))
            && !PriceMath.Greater(Percent(wave3, start3), Percent(wave5, start5));
        return priceShortest || percentShortest;
    }

    private static double Percent(double length, double start) =>
        Math.Abs(start) < 1e-12 ? length : length / Math.Abs(start);

    private static double Apex(Swing start1, Swing end1, Swing start2, Swing end2)
    {
        double dx1 = end1.X - start1.X;
        double dx2 = end2.X - start2.X;
        if (Math.Abs(dx1) < 1e-9 || Math.Abs(dx2) < 1e-9)
            return double.NaN;

        double slope1 = (end1.Price - start1.Price) / dx1;
        double slope2 = (end2.Price - start2.Price) / dx2;
        double delta = slope1 - slope2;
        if (Math.Abs(delta) < 1e-12)
            return double.NaN;

        return (start2.Price - (slope2 * start2.X) - start1.Price + (slope1 * start1.X)) / delta;
    }
}
