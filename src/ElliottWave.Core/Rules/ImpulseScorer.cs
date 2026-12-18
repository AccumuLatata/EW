namespace ElliottWave;

/// <summary>
/// Guideline score. Fibonacci ratios and channels change the score. They never invalidate a count.
/// </summary>
public static class ImpulseScorer
{
    public const double Wave2Weight = 30;
    public const double Wave4Weight = 25;
    public const double Wave3Weight = 20;
    public const double Wave5Weight = 15;
    public const double AlternationWeight = 10;
    public const double ChannelWeight = 15;

    private static readonly double[] Wave2Ideals = [0.500, 0.618, 0.786];
    private static readonly double[] Wave4Ideals = [0.236, 0.382];
    private static readonly double[] Wave3Ideals = [1.618, 2.618, 4.236];
    private static readonly double[] Wave5Ideals = [0.618, 1.000, 1.618];

    public static ScoredImpulse Score(WaveDirection direction, IReadOnlyList<Swing> pivots, ImpulseInspection inspection)
    {
        Swing p0 = pivots[0];
        Swing p1 = pivots[1];
        Swing p2 = pivots[2];
        Swing p3 = pivots[3];
        Swing p4 = pivots[4];
        Swing p5 = pivots[5];
        double sign = PriceMath.Sign(direction);

        var fibs = new List<FibEvidence>();
        double score = 0;

        score += Wave2Weight * AddRetracement(
            fibs,
            "Wave 2 of wave 1",
            p0,
            p1,
            p2,
            inspection.Wave2Retrace,
            Wave2Ideals,
            sign);

        score += Wave4Weight * AddRetracement(
            fibs,
            "Wave 4 of wave 3",
            p2,
            p3,
            p4,
            inspection.Wave4Retrace,
            Wave4Ideals,
            sign);

        double wave3Multiple = inspection.Wave1 > 0 ? inspection.Wave3 / inspection.Wave1 : double.NaN;
        score += Wave3Weight * AddExtension(
            fibs,
            "Wave 3 extension of wave 1",
            p2,
            p3,
            inspection.Wave1 * sign,
            wave3Multiple,
            Wave3Ideals);

        double wave5Multiple = inspection.Wave1 > 0 ? inspection.Wave5 / inspection.Wave1 : double.NaN;
        score += Wave5Weight * AddExtension(
            fibs,
            "Wave 5 versus wave 1",
            p4,
            p5,
            inspection.Wave1 * sign,
            wave5Multiple,
            Wave5Ideals);

        double alternationGap = Math.Abs(inspection.Wave2Retrace - inspection.Wave4Retrace);
        score += AlternationWeight * Clamp01((alternationGap - 0.05) / 0.15);

        if (inspection.Wave4Retrace > 0.50)
            score -= Math.Min(15, (inspection.Wave4Retrace - 0.50) * 40);
        if (inspection.Truncated)
            score -= 8;

        double scale = Math.Abs(p3.Price - p0.Price);
        var channels = new List<ChannelEvidence>();
        score += ChannelWeight * AddChannel(
            channels,
            "Base channel",
            p0,
            p2,
            p1,
            p4,
            p5,
            measureParallel: false,
            scale);
        score += ChannelWeight * AddChannel(
            channels,
            "Wave 2-4 channel",
            p2,
            p4,
            p3,
            p5,
            p5,
            measureParallel: true,
            scale);

        return new ScoredImpulse(Math.Round(score, 2), fibs, channels);
    }

    private static double AddRetracement(
        List<FibEvidence> fibs,
        string name,
        Swing start,
        Swing end,
        Swing reaction,
        double actual,
        double[] ideals,
        double sign)
    {
        (_, double deviation) = Nearest(actual, ideals);
        double span = (end.Price - start.Price) * sign;
        foreach (double ratio in ideals)
        {
            double level = end.Price - (span * ratio * sign);
            fibs.Add(new FibEvidence(
                name,
                end.TimeUtc,
                reaction.TimeUtc,
                end.Price,
                level,
                ratio,
                actual,
                Math.Abs(actual - ratio)));
        }

        return Proximity(deviation);
    }

    private static double AddExtension(
        List<FibEvidence> fibs,
        string name,
        Swing origin,
        Swing reaction,
        double span,
        double actual,
        double[] ideals)
    {
        (_, double deviation) = Nearest(actual, ideals);
        foreach (double ratio in ideals)
        {
            fibs.Add(new FibEvidence(
                name,
                origin.TimeUtc,
                reaction.TimeUtc,
                origin.Price,
                origin.Price + (span * ratio),
                ratio,
                actual,
                Math.Abs(actual - ratio)));
        }

        return Proximity(deviation);
    }

    private static double AddChannel(
        List<ChannelEvidence> channels,
        string name,
        Swing lineStart,
        Swing lineEnd,
        Swing parallelThrough,
        Swing measured,
        Swing drawTo,
        bool measureParallel,
        double scale)
    {
        var baseline = new TrendLine(lineStart.X, lineStart.Price, lineEnd.X, lineEnd.Price);
        TrendLine parallel = baseline.Through(parallelThrough.X, parallelThrough.Price);
        TrendLine target = measureParallel ? parallel : baseline;
        double miss = Math.Abs(measured.Price - target.PriceAt(measured.X));
        double deviation = scale > PriceMath.Epsilon(scale) ? miss / scale : 1;

        channels.Add(new ChannelEvidence(
            name,
            Line(name + " base", baseline, lineStart, drawTo),
            Line(name + " parallel", parallel, parallelThrough, drawTo),
            deviation));

        return Proximity(deviation, full: 0.02, zero: 0.15);
    }

    private static ChannelLine Line(string name, TrendLine line, Swing from, Swing to) =>
        new(name, from.TimeUtc, line.PriceAt(from.X), to.TimeUtc, line.PriceAt(to.X));

    private static (double Ideal, double Deviation) Nearest(double actual, double[] ideals)
    {
        if (!double.IsFinite(actual))
            return (ideals[0], double.PositiveInfinity);

        double best = ideals[0];
        double deviation = Math.Abs(actual - best);
        for (int i = 1; i < ideals.Length; i++)
        {
            double next = Math.Abs(actual - ideals[i]);
            if (next < deviation)
            {
                deviation = next;
                best = ideals[i];
            }
        }

        return (best, deviation);
    }

    private static double Proximity(double deviation, double full = 0.03, double zero = 0.12)
    {
        if (!double.IsFinite(deviation))
            return 0;
        if (deviation <= full)
            return 1;
        if (deviation >= zero)
            return 0;
        return 1 - ((deviation - full) / (zero - full));
    }

    private static double Clamp01(double value) => Math.Clamp(value, 0, 1);
}

public sealed record ScoredImpulse(
    double Score,
    IReadOnlyList<FibEvidence> Fibs,
    IReadOnlyList<ChannelEvidence> Channels);

internal readonly record struct TrendLine(double X1, double Y1, double X2, double Y2)
{
    public double PriceAt(double x)
    {
        double dx = X2 - X1;
        if (Math.Abs(dx) < 1e-9)
            return Y1;
        return Y1 + ((Y2 - Y1) / dx * (x - X1));
    }

    public TrendLine Through(double x, double y)
    {
        double offset = y - PriceAt(x);
        return new TrendLine(X1, Y1 + offset, X2, Y2 + offset);
    }
}
