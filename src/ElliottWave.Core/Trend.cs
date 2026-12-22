namespace ElliottWave;

public enum BiasMode
{
    Off,
    WithHigherTimeframe,
    AgainstHigherTimeframe,
}

public enum ImpliedTrend
{
    Neutral,
    Up,
    Down,
}

public static class Trend
{
    public static ImpliedTrend Of(Pattern? pattern)
    {
        if (pattern is null)
            return ImpliedTrend.Neutral;
        if (pattern.Family is PatternFamily.ContractingTriangle or PatternFamily.BarrierTriangle or PatternFamily.ExpandingTriangle
            or PatternFamily.DoubleThree or PatternFamily.TripleThree)
            return ImpliedTrend.Neutral;
        if (pattern.Family is PatternFamily.Zigzag or PatternFamily.RegularFlat or PatternFamily.ExpandedFlat or PatternFamily.RunningFlat
            or PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag)
            return pattern.Direction == WaveDirection.Bullish ? ImpliedTrend.Down : ImpliedTrend.Up;
        if (pattern.Family is PatternFamily.Impulse or PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal)
            return pattern.Direction == WaveDirection.Bullish ? ImpliedTrend.Up : ImpliedTrend.Down;
        return ImpliedTrend.Neutral;
    }

    public static ImpliedTrend Opposite(ImpliedTrend trend) => trend switch
    {
        ImpliedTrend.Up => ImpliedTrend.Down,
        ImpliedTrend.Down => ImpliedTrend.Up,
        _ => ImpliedTrend.Neutral,
    };

    public static IReadOnlyList<Bar> WithoutFormingBar(IReadOnlyList<Bar> bars)
    {
        ArgumentNullException.ThrowIfNull(bars);
        return bars.Count == 0 ? bars : bars.Take(bars.Count - 1).ToArray();
    }
}
