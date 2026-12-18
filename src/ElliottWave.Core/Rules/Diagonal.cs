namespace ElliottWave;

public static class Diagonal
{
    public const double ExpandingPenalty = 10;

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
        double penalty = expanding ? ExpandingPenalty : 0;
        double score = Math.Clamp(0 - penalty, 0, 100);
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
            [],
            []);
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
