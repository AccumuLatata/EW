namespace ElliottWave;

public static class Corrective
{
    public const double FlatRetrace = 0.90;

    public static IReadOnlyList<Pattern> Monowaves(WaveDirection direction, IReadOnlyList<Swing> pivots)
    {
        if (pivots.Count != 4 || !Alternates(direction, pivots))
            return [];

        Swing origin = pivots[0];
        Swing endA = pivots[1];
        Swing endB = pivots[2];
        Swing endC = pivots[3];
        int sign = PriceMath.Sign(direction);
        double waveA = (endA.Price - origin.Price) * sign;
        if (waveA <= 0 || (endC.Price - endB.Price) * sign <= 0)
            return [];

        double retrace = (endA.Price - endB.Price) * sign / waveA;
        bool beyondOrigin = direction == WaveDirection.Bullish
            ? PriceMath.Less(endB.Price, origin.Price)
            : PriceMath.Greater(endB.Price, origin.Price);
        bool reachesA = direction == WaveDirection.Bullish
            ? !PriceMath.Less(endC.Price, endA.Price)
            : !PriceMath.Greater(endC.Price, endA.Price);

        var found = new List<Pattern>();
        if (!beyondOrigin)
            found.Add(Build(PatternFamily.Zigzag, direction, pivots, $"B retrace {retrace:0.###}; a touch of the origin holds."));

        if (retrace + 1e-9 >= FlatRetrace)
        {
            PatternFamily family = !beyondOrigin
                ? PatternFamily.RegularFlat
                : reachesA ? PatternFamily.ExpandedFlat : PatternFamily.RunningFlat;
            found.Add(Build(family, direction, pivots, $"B retrace {retrace:0.###}."));
        }

        return found;
    }

    public static Pattern Join(
        PatternFamily family,
        WaveDirection direction,
        IReadOnlyList<Swing> pivots,
        CorrectiveScorer.Scored scored,
        string detail)
    {
        return Build(family, direction, pivots, detail, scored);
    }

    private static Pattern Build(PatternFamily family, WaveDirection direction, IReadOnlyList<Swing> pivots, string detail)
    {
        return Build(family, direction, pivots, detail, CorrectiveScorer.Score(family, direction, pivots));
    }

    private static Pattern Build(
        PatternFamily family,
        WaveDirection direction,
        IReadOnlyList<Swing> pivots,
        string detail,
        CorrectiveScorer.Scored scored)
    {
        return new Pattern(
            family,
            direction,
            Pattern.UnassignedDegree,
            pivots.ToArray(),
            [],
            PatternPhase.Complete,
            pivots[^1].IsDeveloping ? PivotStatus.Developing : PivotStatus.Confirmed,
            false,
            scored.Score,
            scored.Normalized,
            pivots[0].Price,
            family == PatternFamily.Zigzag ? "Wave B does not pass the start of wave A." : "",
            [new RuleCheck(family.ToString(), true, true, detail)],
            scored.Fibs,
            scored.Channels,
            GuidelineDenominator: scored.Denominator,
            GuidelinePenalty: scored.Penalty);
    }

    private static bool Alternates(WaveDirection direction, IReadOnlyList<Swing> pivots)
    {
        SwingKind even = direction == WaveDirection.Bullish ? SwingKind.Low : SwingKind.High;
        SwingKind odd = direction == WaveDirection.Bullish ? SwingKind.High : SwingKind.Low;
        for (int i = 0; i < pivots.Count; i++)
        {
            if (pivots[i].Kind != (i % 2 == 0 ? even : odd))
                return false;
            if (i > 0 && pivots[i].BarIndex <= pivots[i - 1].BarIndex)
                return false;
        }

        return true;
    }
}
