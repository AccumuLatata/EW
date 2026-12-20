namespace ElliottWave;

public static class Triangle
{
    public static Pattern? Classify(WaveDirection direction, IReadOnlyList<Swing> pivots)
    {
        if (pivots.Count != 6)
            return null;

        Swing origin = pivots[0];
        Swing endA = pivots[1];
        Swing endB = pivots[2];
        Swing endC = pivots[3];
        Swing endD = pivots[4];
        Swing endE = pivots[5];
        int sign = PriceMath.Sign(direction);
        if ((endA.Price - origin.Price) * sign <= 0)
            return null;

        bool cPassesA = Passes(direction, endC.Price, endA.Price);
        bool dPassesB = Passes(Opposite(direction), endD.Price, endB.Price);
        bool ePassesC = Passes(direction, endE.Price, endC.Price);
        bool bExceedsOrigin = Passes(Opposite(direction), endB.Price, origin.Price);

        double high = pivots.Skip(1).Max(pivot => pivot.Price);
        double low = pivots.Skip(1).Min(pivot => pivot.Price);
        double height = high - low;
        if (height <= PriceMath.Epsilon(high))
            return null;

        bool flatAC = Math.Abs(endC.Price - endA.Price) <= 0.25 * height;
        bool flatBD = Math.Abs(endD.Price - endB.Price) <= 0.25 * height;
        bool converges = Converges(endA, endC, endB, endD);
        bool diverges = Diverges(endA, endC, endB, endD);

        PatternFamily? family = null;
        if (diverges && cPassesA && dPassesB && ePassesC)
            family = PatternFamily.ExpandingTriangle;
        else if (flatAC != flatBD && converges)
            family = PatternFamily.BarrierTriangle;
        else if (converges && !cPassesA && !dPassesB && !ePassesC)
            family = PatternFamily.ContractingTriangle;

        if (family is null)
            return null;

        var boundary = Boundaries(endA, endC, endB, endD, endE);
        bool eMisses = EMisses(endA, endC, endE);
        double earned = eMisses ? Weights.TriangleE : 0;
        double rightLook = GuidelineMath.RightLook(
            [Math.Abs(endA.Price - origin.Price), Math.Abs(endC.Price - endB.Price), Math.Abs(endE.Price - endD.Price)],
            Math.Abs(endB.Price - endA.Price),
            Math.Abs(endD.Price - endC.Price));
        double score = Math.Clamp((100 * earned / Weights.TriangleE) - rightLook, 0, 100);
        return new Pattern(
            family.Value,
            direction,
            Pattern.UnassignedDegree,
            pivots.ToArray(),
            [],
            PatternPhase.Complete,
            endE.IsDeveloping ? PivotStatus.Developing : PivotStatus.Confirmed,
            false,
            score,
            score,
            origin.Price,
            "",
            [new RuleCheck(family.Value.ToString(), true, true, bExceedsOrigin ? "Running." : "Boundaries hold.")],
            [new FibEvidence("Triangle E", endC.TimeUtc, endE.TimeUtc, endC.Price, endE.Price, 1, eMisses ? 1 : 0, eMisses ? 0 : 1)],
            [boundary],
            bExceedsOrigin,
            GuidelineDenominator: Weights.TriangleE,
            GuidelinePenalty: rightLook);
    }

    private static bool EMisses(Swing endA, Swing endC, Swing endE)
    {
        var boundary = new TrendLine(endA.X, endA.Price, endC.X, endC.Price);
        double line = boundary.PriceAt(endE.X);
        return Math.Abs(endE.Price - line) > PriceMath.Epsilon(line);
    }

    private static bool Passes(WaveDirection direction, double price, double limit) =>
        direction == WaveDirection.Bullish
            ? PriceMath.Greater(price, limit)
            : PriceMath.Less(price, limit);

    private static WaveDirection Opposite(WaveDirection direction) =>
        direction == WaveDirection.Bullish ? WaveDirection.Bearish : WaveDirection.Bullish;

    private static bool Converges(Swing endA, Swing endC, Swing endB, Swing endD) =>
        Intersection(endA, endC, endB, endD) > Math.Max(endC.X, endD.X);

    private static bool Diverges(Swing endA, Swing endC, Swing endB, Swing endD) =>
        Intersection(endA, endC, endB, endD) < Math.Min(endA.X, endB.X);

    private static double Intersection(Swing start1, Swing end1, Swing start2, Swing end2)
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

    private static ChannelEvidence Boundaries(Swing endA, Swing endC, Swing endB, Swing endD, Swing endE)
    {
        var ac = new TrendLine(endA.X, endA.Price, endC.X, endC.Price);
        var bd = new TrendLine(endB.X, endB.Price, endD.X, endD.Price);
        return new ChannelEvidence(
            "Triangle boundaries",
            new ChannelLine("A-C", endA.TimeUtc, endA.Price, endE.TimeUtc, ac.PriceAt(endE.X), endA.BarIndex, endE.BarIndex),
            new ChannelLine("B-D", endB.TimeUtc, endB.Price, endE.TimeUtc, bd.PriceAt(endE.X), endB.BarIndex, endE.BarIndex),
            0);
    }
}
