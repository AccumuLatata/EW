namespace ElliottWave;

/// <summary>
/// Drawn invalidation and the undrawn limit, from the catalog table.
/// A still-open count uses the row for its developing phase. A confirmed end uses the complete row.
/// </summary>
public static class LiveRules
{
    public static Pattern Apply(Pattern pattern, double tick, int latestBar)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        (double raw, string rule, double? rawLimit, string limitRule) = Levels(pattern, latestBar);
        double drawn = double.IsFinite(raw) ? RoundOutward(raw, tick, pattern.Direction) : double.NaN;
        double? limit = null;
        if (rawLimit is double cap && double.IsFinite(cap))
            limit = RoundCap(cap, tick, pattern.Direction);

        return pattern with
        {
            InvalidationPrice = drawn,
            InvalidationRule = rule,
            LimitPrice = limit,
            LimitRule = limit is null ? "" : limitRule,
        };
    }

    /// <summary>
    /// Bullish invalidation rounds down and bearish invalidation rounds up,
    /// so the drawn price is the first traded tick that fails the rule.
    /// </summary>
    public static double RoundOutward(double price, double tick, WaveDirection direction)
    {
        if (!(tick > 0) || !double.IsFinite(price))
            return price;

        double steps = price / tick;
        double snapped = direction == WaveDirection.Bullish
            ? Math.Floor(steps + 1e-8) * tick
            : Math.Ceiling(steps - 1e-8) * tick;
        return Math.Round(snapped, 8, MidpointRounding.AwayFromZero);
    }

    public static double RoundCap(double price, double tick, WaveDirection direction)
    {
        WaveDirection opposite = direction == WaveDirection.Bullish ? WaveDirection.Bearish : WaveDirection.Bullish;
        return RoundOutward(price, tick, opposite);
    }

    public static bool Touched(Pattern pattern, double price)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        if (!double.IsFinite(price) || !double.IsFinite(pattern.InvalidationPrice) || pattern.InvalidationRule.Length == 0)
            return false;

        double epsilon = PriceMath.Epsilon(pattern.InvalidationPrice);
        return pattern.Direction == WaveDirection.Bullish
            ? price <= pattern.InvalidationPrice + epsilon
            : price >= pattern.InvalidationPrice - epsilon;
    }

    private static (double Price, string Rule, double? Limit, string LimitRule) Levels(Pattern pattern, int latestBar)
    {
        IReadOnlyList<Swing> pivots = pattern.Pivots;
        if (pivots.Count == 0)
            return (double.NaN, "", null, "");

        bool open = pattern.Phase != PatternPhase.Complete
            || pattern.Status == PivotStatus.Developing
            || pattern.End.IsDeveloping;

        if (pattern.Family == PatternFamily.Impulse)
            return ImpulseLevels(pattern, open);

        if (pattern.Family is PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal)
            return DiagonalLevels(pattern, open);

        if (pattern.Family is PatternFamily.RegularFlat or PatternFamily.ExpandedFlat or PatternFamily.RunningFlat)
            return FlatLevels(pattern, open);

        if (PatternPositions.IsTriangle(pattern))
            return TriangleLevels(pattern, open, latestBar);

        if (pattern.Family is PatternFamily.Zigzag or PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag)
            return (pivots[0].Price, Keep(pattern, pivots[0].Price, "Origin of A"), null, "");

        if (pattern.Family is PatternFamily.DoubleThree or PatternFamily.TripleThree)
            return (pivots[0].Price, Keep(pattern, pivots[0].Price, "Origin of W"), null, "");

        if (!double.IsFinite(pattern.InvalidationPrice))
            return (double.NaN, "", null, "");

        return (pattern.InvalidationPrice, pattern.InvalidationRule, null, "");
    }

    private static (double Price, string Rule, double? Limit, string LimitRule) ImpulseLevels(Pattern pattern, bool open)
    {
        IReadOnlyList<Swing> pivots = pattern.Pivots;
        if (!open)
            return (pivots[0].Price, Keep(pattern, pivots[0].Price, "Origin of wave 1"), null, "");

        if (pivots.Count <= 2)
            return (double.NaN, "", null, "");

        if (pivots.Count == 3)
            return (pivots[0].Price, Keep(pattern, pivots[0].Price, "Origin of wave 1"), null, "");

        if (pivots.Count == 4)
            return (pivots[2].Price, Keep(pattern, pivots[2].Price, "End of wave 2"), null, "");

        double? limit = ShortestThirdLimit(pivots);
        return (
            pivots[1].Price,
            Keep(pattern, pivots[1].Price, "Extreme of wave 1"),
            limit,
            limit is null ? "" : "Wave 5 would make wave 3 the shortest");
    }

    private static (double Price, string Rule, double? Limit, string LimitRule) DiagonalLevels(Pattern pattern, bool open)
    {
        IReadOnlyList<Swing> pivots = pattern.Pivots;
        if (open && pivots.Count <= 2)
            return (double.NaN, "", null, "");

        if (open && pivots.Count == 3)
            return (pivots[0].Price, Keep(pattern, pivots[0].Price, "Origin of wave 1"), null, "");

        double? limit = pattern.Family == PatternFamily.ContractingDiagonal && pivots.Count >= 5
            ? ContractingLimit(pivots)
            : null;
        return (
            pivots[0].Price,
            Keep(pattern, pivots[0].Price, "Origin of wave 1"),
            limit,
            limit is null ? "" : "Contracting wave 5 would exceed wave 3");
    }

    private static (double Price, string Rule, double? Limit, string LimitRule) FlatLevels(Pattern pattern, bool open)
    {
        if (open)
            return (double.NaN, "", null, "");

        IReadOnlyList<Swing> pivots = pattern.Pivots;
        if (pattern.Family == PatternFamily.RegularFlat)
            return (pivots[0].Price, Keep(pattern, pivots[0].Price, "Origin of A"), null, "");

        if (pivots.Count < 3)
            return (double.NaN, "", null, "");

        return (pivots[2].Price, Keep(pattern, pivots[2].Price, "Extreme of B"), null, "");
    }

    private static (double Price, string Rule, double? Limit, string LimitRule) TriangleLevels(Pattern pattern, bool open, int latestBar)
    {
        IReadOnlyList<Swing> pivots = pattern.Pivots;
        if (open)
        {
            if (pivots.Count < 5)
                return (double.NaN, "", null, "");

            double boundary = LineAt(pivots[2], pivots[4], latestBar);
            return (boundary, "B-D boundary", null, "");
        }

        if (pattern.Running && pivots.Count >= 3)
            return (pivots[2].Price, Keep(pattern, pivots[2].Price, "Extreme of B"), null, "");

        return (pivots[0].Price, Keep(pattern, pivots[0].Price, "Origin of A"), null, "");
    }

    private static string Keep(Pattern pattern, double tablePrice, string tableRule)
    {
        if (string.IsNullOrEmpty(pattern.InvalidationRule))
            return tableRule;
        if (Math.Abs(pattern.InvalidationPrice - tablePrice) > PriceMath.Epsilon(tablePrice))
            return tableRule;
        return pattern.InvalidationRule;
    }

    private static double? ShortestThirdLimit(IReadOnlyList<Swing> pivots)
    {
        if (pivots.Count < 5)
            return null;

        double wave1 = Math.Abs(pivots[1].Price - pivots[0].Price);
        double wave3 = Math.Abs(pivots[3].Price - pivots[2].Price);
        if (!(wave1 > wave3 + PriceMath.Epsilon(wave1)))
            return null;

        int sign = pivots[1].Price >= pivots[0].Price ? 1 : -1;
        return pivots[4].Price + (sign * wave3);
    }

    private static double? ContractingLimit(IReadOnlyList<Swing> pivots)
    {
        if (pivots.Count < 5)
            return null;

        double wave3 = Math.Abs(pivots[3].Price - pivots[2].Price);
        int sign = pivots[1].Price >= pivots[0].Price ? 1 : -1;
        return pivots[4].Price + (sign * wave3);
    }

    private static double LineAt(Swing from, Swing to, int barIndex)
    {
        double span = to.BarIndex - from.BarIndex;
        if (Math.Abs(span) < 1e-9)
            return to.Price;

        double t = (barIndex - from.BarIndex) / span;
        return from.Price + (t * (to.Price - from.Price));
    }
}
