namespace ElliottWave;

/// <summary>
/// Guideline score for a completed impulse. Hard rules stay in <see cref="Impulse"/>.
/// A deep wave 4 lowers this score and stays valid.
/// </summary>
public static class ImpulseScorer
{
    public const double Wave2Weight = Weights.Wave2Fib;
    public const double Wave4Weight = Weights.Wave4Fib;
    public const double Wave3Weight = Weights.Wave3Extension;
    public const double Wave5Weight = Weights.Wave5Relation;
    public const double AlternationWeight = Weights.AlternationDepth;
    public const double ChannelWeight = Weights.Channel;

    private static readonly double[] Wave2Ideals = [0.382, 0.500, 0.618, 0.786];
    private static readonly double[] Wave4Ideals = [0.236, 0.382];
    private static readonly double[] Wave3Ideals = [1.618, 2.618, 4.236];
    private static readonly double[] Wave5Ideals = [0.618, 1.000, 1.618];

    public static ScoredImpulse Score(
        WaveDirection direction,
        IReadOnlyList<Swing> pivots,
        ImpulseInspection inspection,
        IReadOnlyList<Bar>? bars = null)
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
        double denominator = Wave2Weight + Wave4Weight + Wave3Weight + Wave5Weight
            + AlternationWeight + (ChannelWeight * 3) + Weights.OneExtension + Weights.TimeRatio;

        double wave2Retrace = MeasureScale.Log ? PriceMath.Retrace(p0.Price, p1.Price, p2.Price) : inspection.Wave2Retrace;
        double wave4Retrace = MeasureScale.Log ? PriceMath.Retrace(p2.Price, p3.Price, p4.Price) : inspection.Wave4Retrace;
        score += Wave2Weight * AddRetracement(fibs, "Wave 2 of wave 1", p0, p1, p2, wave2Retrace, Wave2Ideals);
        score += Wave4Weight * AddRetracement(fibs, "Wave 4 of wave 3", p2, p3, p4, wave4Retrace, Wave4Ideals);

        double wave3Multiple = MeasureScale.Log
            ? PriceMath.Multiple(p2.Price, p3.Price, p0.Price, p1.Price)
            : inspection.Wave1 > 0 ? inspection.Wave3 / inspection.Wave1 : double.NaN;
        score += Wave3Weight * AddExtension(fibs, "Wave 3 extension of wave 1", p0, p1, p2, p3, wave3Multiple, Wave3Ideals);

        score += Wave5Weight * AddWave5(fibs, p0, p1, p3, p4, p5, inspection.Wave5, sign);

        double alternationGap = Math.Abs(inspection.Wave2Retrace - inspection.Wave4Retrace);
        score += AlternationWeight * Clamp01((alternationGap - 0.05) / 0.15);

        double penalty = GuidelineMath.DeepWave4(wave4Retrace);
        if (inspection.Truncated)
            penalty += Weights.TruncationPenalty;

        double scale = Math.Abs(p3.Price - p0.Price);
        var channels = new List<ChannelEvidence>();
        score += ChannelWeight * AddChannel(channels, "Base channel", p0, p2, p1, p3, p5, measureParallel: true, scale);
        score += ChannelWeight * AddChannel(channels, "Wave 4 channel", p1, p3, p2, p4, p5, measureParallel: true, scale);

        double elliott = AddChannel(channels, "Elliott channel", p2, p4, p3, p5, p5, measureParallel: true, scale);
        double slope1 = Slope(p0, p1);
        double slope3 = Slope(p2, p3);
        if (Math.Abs(slope1) > 1e-12 && Math.Abs(slope3) >= 2 * Math.Abs(slope1))
        {
            double steep = AddChannel(channels, "Elliott channel through wave 1", p2, p4, p1, p5, p5, measureParallel: true, scale);
            elliott = Math.Max(elliott, steep);
        }

        score += ChannelWeight * elliott;
        score += AddEquality(fibs, inspection, p4, p5, sign, ref denominator);
        score += Weights.OneExtension * (ExactlyOneExtension(inspection) ? 1 : 0);
        score += AddTime(fibs, p0, p1, p2, p3, p4, p5);
        score += AddVolume(fibs, bars, p0, p1, p2, p3, p4, p5, ref denominator);
        score += AddMomentum(fibs, bars, inspection, p2, p3, p4, p5, ref denominator);

        double rightLook = GuidelineMath.RightLook(
            [inspection.Wave1, inspection.Wave3, inspection.Wave5],
            inspection.Wave2Retrace * inspection.Wave1,
            inspection.Wave4Retrace * inspection.Wave3);
        penalty += rightLook;
        score -= penalty;

        return new ScoredImpulse(Math.Round(score, 2), denominator, penalty, fibs, channels);
    }

    private static double AddEquality(
        List<FibEvidence> fibs,
        ImpulseInspection inspection,
        Swing start,
        Swing end,
        double sign,
        ref double denominator)
    {
        bool wave3 = GuidelineMath.Extended(inspection.Wave3, inspection.Wave1, inspection.Wave5);
        bool wave1 = GuidelineMath.Extended(inspection.Wave1, inspection.Wave3, inspection.Wave5);
        if (!wave3 && !wave1)
            return 0;

        denominator += Weights.Equality;
        double reference = wave3 ? inspection.Wave1 : inspection.Wave3;
        double compared = inspection.Wave5;
        double ratio = reference > 0 ? compared / reference : double.NaN;
        (double ideal, double deviation) = Nearest(ratio, [1.0]);
        fibs.Add(new FibEvidence(
            wave3 ? "Equality of wave 1 and wave 5" : "Equality of wave 3 and wave 5",
            start.TimeUtc,
            end.TimeUtc,
            start.Price,
            start.Price + (reference * sign),
            ideal,
            ratio,
            deviation));
        return Weights.Equality * Proximity(deviation);
    }

    private static bool ExactlyOneExtension(ImpulseInspection inspection)
    {
        bool one = GuidelineMath.Extended(inspection.Wave1, inspection.Wave3, inspection.Wave5);
        bool three = GuidelineMath.Extended(inspection.Wave3, inspection.Wave1, inspection.Wave5);
        bool five = GuidelineMath.Extended(inspection.Wave5, inspection.Wave1, inspection.Wave3);
        return (one ? 1 : 0) + (three ? 1 : 0) + (five ? 1 : 0) == 1;
    }

    private static double AddTime(List<FibEvidence> fibs, Swing p0, Swing p1, Swing p2, Swing p3, Swing p4, Swing p5)
    {
        double w1 = p1.X - p0.X;
        double w3 = p3.X - p2.X;
        double w5 = p5.X - p4.X;
        double ratio13 = w1 > 0 ? w3 / w1 : double.NaN;
        double ratio15 = w1 > 0 ? w5 / w1 : double.NaN;
        double[] ideals = [0.618, 1, 1.618];
        double best = Math.Max(Proximity(Nearest(ratio13, ideals).Deviation), Proximity(Nearest(ratio15, ideals).Deviation));
        foreach (double ideal in ideals)
        {
            fibs.Add(new FibEvidence(
                "Time of waves 1 and 3",
                p0.TimeUtc,
                p3.TimeUtc,
                p0.Price,
                p3.Price,
                ideal,
                ratio13,
                Math.Abs(ratio13 - ideal)));
            fibs.Add(new FibEvidence(
                "Time of waves 1 and 5",
                p0.TimeUtc,
                p5.TimeUtc,
                p0.Price,
                p5.Price,
                ideal,
                ratio15,
                Math.Abs(ratio15 - ideal)));
        }

        return Weights.TimeRatio * best;
    }

    private static double AddVolume(
        List<FibEvidence> fibs,
        IReadOnlyList<Bar>? bars,
        Swing p0,
        Swing p1,
        Swing p2,
        Swing p3,
        Swing p4,
        Swing p5,
        ref double denominator)
    {
        if (bars == null)
            return 0;

        double v1 = SumVolume(bars, p0, p1);
        double v3 = SumVolume(bars, p2, p3);
        double v5 = SumVolume(bars, p4, p5);
        if (v1 <= 0 && v3 <= 0 && v5 <= 0)
            return 0;

        denominator += Weights.Volume;
        bool peak = v3 > v1 && v3 > v5;
        fibs.Add(new FibEvidence(
            "Wave 3 volume",
            p2.TimeUtc,
            p3.TimeUtc,
            v1,
            v3,
            1,
            v5,
            peak ? 0 : 1));
        return peak ? Weights.Volume : 0;
    }

    private static double SumVolume(IReadOnlyList<Bar> bars, Swing start, Swing end)
    {
        double sum = 0;
        for (int i = BarSpan.LowerBound(bars, start.BarIndex + 1); i < bars.Count && bars[i].Index <= end.BarIndex; i++)
            sum += bars[i].Volume;

        return sum;
    }

    private static double AddMomentum(
        List<FibEvidence> fibs,
        IReadOnlyList<Bar>? bars,
        ImpulseInspection inspection,
        Swing p2,
        Swing p3,
        Swing p4,
        Swing p5,
        ref double denominator)
    {
        if (bars == null || p3.BarIndex - p2.BarIndex < 3 || p5.BarIndex - p4.BarIndex < 3)
            return 0;

        double slope3 = CloseSlope(bars, p2, p3);
        double slope5 = CloseSlope(bars, p4, p5);
        if (!double.IsFinite(slope3) || !double.IsFinite(slope5))
            return 0;

        denominator += Weights.Momentum;
        bool divergence = !inspection.Truncated && Math.Abs(slope5) < Math.Abs(slope3);
        fibs.Add(new FibEvidence(
            "Wave 5 momentum",
            p4.TimeUtc,
            p5.TimeUtc,
            slope3,
            slope5,
            slope3,
            slope5,
            divergence ? 0 : 1));
        return divergence ? Weights.Momentum : 0;
    }

    private static double CloseSlope(IReadOnlyList<Bar> bars, Swing start, Swing end)
    {
        Bar? first = BarSpan.Find(bars, start.BarIndex);
        Bar? last = BarSpan.Find(bars, end.BarIndex);

        if (first == null || last == null || end.BarIndex == start.BarIndex)
            return double.NaN;
        return (last.Value.Close - first.Value.Close) / (end.BarIndex - start.BarIndex);
    }

    private static double AddWave5(
        List<FibEvidence> fibs,
        Swing origin,
        Swing wave1End,
        Swing wave3,
        Swing start,
        Swing end,
        double wave5Length,
        double sign)
    {
        double wave1 = PriceMath.Length(origin.Price, wave1End.Price);
        double ratio = MeasureScale.Log
            ? PriceMath.Multiple(start.Price, end.Price, origin.Price, wave1End.Price)
            : wave1 > 0 ? wave5Length / wave1 : double.NaN;
        double net = PriceMath.Length(origin.Price, wave3.Price);
        double netIdeal = wave1 > 0 ? (0.618 * net) / wave1 : double.NaN;
        (double ideal, double deviation) = Nearest(ratio, [Wave5Ideals[0], Wave5Ideals[1], Wave5Ideals[2], netIdeal]);
        foreach (double drawn in Wave5Ideals)
        {
            fibs.Add(new FibEvidence(
                "Wave 5 versus wave 1",
                start.TimeUtc,
                end.TimeUtc,
                start.Price,
                PriceMath.ExtensionLevel(start.Price, origin.Price, wave1End.Price, drawn),
                drawn,
                ratio,
                Math.Abs(ratio - drawn)));
        }

        double netLevel = MeasureScale.Log && start.Price > 0 && origin.Price > 0 && wave3.Price > 0
            ? start.Price * Math.Pow(wave3.Price / origin.Price, 0.618)
            : start.Price + (sign * 0.618 * Math.Abs(wave3.Price - origin.Price));
        fibs.Add(new FibEvidence(
            "Wave 5 net travel",
            origin.TimeUtc,
            end.TimeUtc,
            start.Price,
            netLevel,
            0.618,
            netIdeal,
            Math.Abs(ratio - netIdeal)));
        return Proximity(deviation);
    }

    private static double Slope(Swing start, Swing end)
    {
        double width = end.X - start.X;
        return Math.Abs(width) < 1e-9 ? 0 : (end.Price - start.Price) / width;
    }

    private static double AddRetracement(
        List<FibEvidence> fibs,
        string name,
        Swing start,
        Swing end,
        Swing reaction,
        double actual,
        double[] ideals)
    {
        (_, double deviation) = Nearest(actual, ideals);
        foreach (double ratio in ideals)
        {
            double level = PriceMath.RetraceLevel(start.Price, end.Price, ratio);
            fibs.Add(new FibEvidence(name, end.TimeUtc, reaction.TimeUtc, end.Price, level, ratio, actual, Math.Abs(actual - ratio)));
        }

        return Proximity(deviation);
    }

    private static double AddExtension(
        List<FibEvidence> fibs,
        string name,
        Swing wave1Start,
        Swing wave1End,
        Swing origin,
        Swing reaction,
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
                PriceMath.ExtensionLevel(origin.Price, wave1Start.Price, wave1End.Price, ratio),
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

        return Proximity(deviation, full: Weights.ChannelFullCredit, zero: Weights.ChannelZeroCredit);
    }

    private static ChannelLine Line(string name, TrendLine line, Swing from, Swing to) =>
        new(name, from.TimeUtc, line.PriceAt(from.X), to.TimeUtc, line.PriceAt(to.X), from.BarIndex, to.BarIndex);

    private static (double Ideal, double Deviation) Nearest(double actual, double[] ideals)
    {
        if (!double.IsFinite(actual) || ideals.Length == 0)
            return (ideals.Length == 0 ? double.NaN : ideals[0], double.PositiveInfinity);

        double best = double.NaN;
        double deviation = double.PositiveInfinity;
        foreach (double ideal in ideals)
        {
            if (!double.IsFinite(ideal))
                continue;
            double next = Math.Abs(actual - ideal);
            if (next < deviation)
            {
                deviation = next;
                best = ideal;
            }
        }

        return (best, deviation);
    }

    private static double Proximity(double deviation, double full = Weights.FibFullCredit, double zero = Weights.FibZeroCredit)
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
    double Denominator,
    double Penalty,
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
