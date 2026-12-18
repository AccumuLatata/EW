namespace ElliottWave;

public static class CorrectiveScorer
{
    public readonly record struct Scored(
        double Earned,
        double Denominator,
        IReadOnlyList<FibEvidence> Fibs,
        IReadOnlyList<ChannelEvidence> Channels)
    {
        public double Normalized => Denominator <= 0 ? 0 : Math.Clamp(100 * Earned / Denominator, 0, 100);

        public double Score => Math.Round(Normalized, 2);

        public static Scored Sum(Scored left, Scored right) => new(
            left.Earned + right.Earned,
            left.Denominator + right.Denominator,
            left.Fibs.Concat(right.Fibs).ToArray(),
            left.Channels.Concat(right.Channels).ToArray());
    }

    public static Scored Score(PatternFamily family, WaveDirection direction, IReadOnlyList<Swing> pivots)
    {
        int sign = PriceMath.Sign(direction);
        Swing origin = pivots[0];
        Swing endA = pivots[1];
        Swing endB = pivots[2];
        Swing endC = pivots[3];
        double waveA = (endA.Price - origin.Price) * sign;
        double waveC = (endC.Price - endB.Price) * sign;
        double ratio = waveA > 0 ? waveC / waveA : double.NaN;
        bool cBeyondA = direction == WaveDirection.Bullish
            ? PriceMath.Greater(endC.Price, endA.Price)
            : PriceMath.Less(endC.Price, endA.Price);

        var fibs = new List<FibEvidence>();
        var channels = new List<ChannelEvidence>();
        double earned = 0;
        double denominator = 0;

        if (family == PatternFamily.Zigzag)
        {
            denominator += 10;
            earned += cBeyondA ? 10 : 0;
            earned += Fib(fibs, endB, endC, waveA, ratio, sign, 15, ref denominator, 0.618, 1.0, 1.618);
        }
        else if (family is PatternFamily.RegularFlat or PatternFamily.ExpandedFlat or PatternFamily.RunningFlat)
        {
            earned += Fib(fibs, endB, endC, waveA, ratio, sign, 15, ref denominator, 1.0, 1.618);
        }

        earned += Channel(channels, origin, endB, endA, endC, waveA, 15, ref denominator);
        return new Scored(earned, denominator, fibs, channels);
    }

    private static double Fib(
        List<FibEvidence> fibs,
        Swing from,
        Swing to,
        double waveA,
        double actual,
        int sign,
        double weight,
        ref double denominator,
        params double[] ideals)
    {
        denominator += weight;
        double deviation = double.IsFinite(actual)
            ? ideals.Min(ideal => Math.Abs(actual - ideal))
            : double.PositiveInfinity;
        foreach (double ideal in ideals)
        {
            fibs.Add(new FibEvidence(
                "C of A",
                from.TimeUtc,
                to.TimeUtc,
                from.Price,
                from.Price + (waveA * ideal * sign),
                ideal,
                actual,
                Math.Abs(actual - ideal)));
        }

        return weight * Proximity(deviation);
    }

    private static double Channel(
        List<ChannelEvidence> channels,
        Swing origin,
        Swing endB,
        Swing endA,
        Swing endC,
        double waveA,
        double weight,
        ref double denominator)
    {
        denominator += weight;
        var baseline = new TrendLine(origin.X, origin.Price, endB.X, endB.Price);
        TrendLine parallel = baseline.Through(endA.X, endA.Price);
        double scale = Math.Abs(waveA);
        double miss = Math.Abs(endC.Price - parallel.PriceAt(endC.X));
        double deviation = scale > PriceMath.Epsilon(scale) ? miss / scale : 1;
        channels.Add(new ChannelEvidence(
            "Corrective channel",
            Line("Corrective channel base", baseline, origin, endC),
            Line("Corrective channel parallel", parallel, endA, endC),
            deviation));
        return weight * Proximity(deviation, full: 0.02, zero: 0.15);
    }

    private static ChannelLine Line(string name, TrendLine line, Swing from, Swing to) =>
        new(name, from.TimeUtc, line.PriceAt(from.X), to.TimeUtc, line.PriceAt(to.X));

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
}
