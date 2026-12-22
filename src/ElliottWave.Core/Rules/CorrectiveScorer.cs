namespace ElliottWave;

public static class CorrectiveScorer
{
    public readonly record struct Scored(
        double Earned,
        double Denominator,
        IReadOnlyList<FibEvidence> Fibs,
        IReadOnlyList<ChannelEvidence> Channels,
        double Penalty = 0)
    {
        public double Normalized => Denominator <= 0 ? 0 : Math.Clamp((100 * Earned / Denominator) - Penalty, 0, 100);

        public double Score => Math.Round(Normalized, 2);

        public static Scored Sum(Scored left, Scored right) => new(
            left.Earned + right.Earned,
            left.Denominator + right.Denominator,
            left.Fibs.Concat(right.Fibs).ToArray(),
            left.Channels.Concat(right.Channels).ToArray(),
            left.Penalty + right.Penalty);
    }

    public static Scored YVersusW(Pattern w, Pattern y)
    {
        int sign = PriceMath.Sign(w.Direction);
        double waveW = (w.End.Price - w.Origin.Price) * sign;
        double ratio = MeasureScale.Log
            ? PriceMath.Multiple(y.Origin.Price, y.End.Price, w.Origin.Price, w.End.Price)
            : waveW > 0 ? ((y.End.Price - y.Origin.Price) * sign) / waveW : double.NaN;
        var fibs = new List<FibEvidence>();
        double denominator = 0;
        double earned = Fib(fibs, "Y of W", y.Origin, y.End, w.Origin.Price, w.End.Price, waveW, ratio, sign, Weights.YVersusW, ref denominator, 0.618, 1.0);
        return new Scored(earned, denominator, fibs, []);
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
        double ratio = MeasureScale.Log
            ? PriceMath.Multiple(endB.Price, endC.Price, origin.Price, endA.Price)
            : waveA > 0 ? waveC / waveA : double.NaN;
        bool cBeyondA = direction == WaveDirection.Bullish
            ? PriceMath.Greater(endC.Price, endA.Price)
            : PriceMath.Less(endC.Price, endA.Price);

        var fibs = new List<FibEvidence>();
        var channels = new List<ChannelEvidence>();
        double earned = 0;
        double denominator = 0;

        if (family == PatternFamily.Zigzag)
        {
            denominator += Weights.CBeyondA;
            earned += cBeyondA ? Weights.CBeyondA : 0;
            earned += Fib(fibs, "C of A", endB, endC, origin.Price, endA.Price, waveA, ratio, sign, Weights.CorrectiveC, ref denominator, 0.618, 1.0, 1.618);
        }
        else if (family is PatternFamily.RegularFlat or PatternFamily.ExpandedFlat or PatternFamily.RunningFlat)
        {
            earned += Fib(fibs, "C of A", endB, endC, origin.Price, endA.Price, waveA, ratio, sign, Weights.CorrectiveC, ref denominator, 1.0, 1.618);
            if (family == PatternFamily.ExpandedFlat)
                earned += ExpandedB(fibs, origin, endA, endB, waveA, sign, ref denominator);
        }

        earned += Time(fibs, origin, endA, endB, endC, ref denominator);
        earned += Channel(channels, origin, endB, endA, endC, waveA, Weights.Channel, ref denominator);
        double waveB = Math.Abs(endA.Price - endB.Price);
        double penalty = GuidelineMath.RightLook([Math.Abs(waveA), Math.Abs(waveC)], waveB);
        return new Scored(earned, denominator, fibs, channels, penalty);
    }

    private static double Fib(
        List<FibEvidence> fibs,
        string name,
        Swing from,
        Swing to,
        double baseFrom,
        double baseTo,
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
            double level = MeasureScale.Log
                ? PriceMath.ExtensionLevel(from.Price, baseFrom, baseTo, ideal)
                : from.Price + (waveA * ideal * sign);
            fibs.Add(new FibEvidence(
                name,
                from.TimeUtc,
                to.TimeUtc,
                from.Price,
                level,
                ideal,
                actual,
                Math.Abs(actual - ideal)));
        }

        return weight * Proximity(deviation);
    }

    private static double ExpandedB(
        List<FibEvidence> fibs,
        Swing origin,
        Swing endA,
        Swing endB,
        double waveA,
        int sign,
        ref double denominator)
    {
        double waveB = (endA.Price - endB.Price) * sign;
        double ratio = MeasureScale.Log
            ? PriceMath.Multiple(endA.Price, endB.Price, origin.Price, endA.Price)
            : waveA > 0 ? waveB / waveA : double.NaN;
        return Fib(fibs, "B of A", endA, endB, endA.Price, origin.Price, waveA, ratio, -sign, Weights.ExpandedFlatB, ref denominator, 1.236, 1.382);
    }

    private static double Time(List<FibEvidence> fibs, Swing origin, Swing endA, Swing endB, Swing endC, ref double denominator)
    {
        double barsA = endA.X - origin.X;
        double barsC = endC.X - endB.X;
        double ratio = barsA > 0 ? barsC / barsA : double.NaN;
        denominator += Weights.TimeRatio;
        double[] ideals = [0.618, 1, 1.618];
        double deviation = double.IsFinite(ratio) ? ideals.Min(ideal => Math.Abs(ratio - ideal)) : double.PositiveInfinity;
        foreach (double ideal in ideals)
        {
            fibs.Add(new FibEvidence(
                "Time of A and C",
                endA.TimeUtc,
                endC.TimeUtc,
                endA.Price,
                endC.Price,
                ideal,
                ratio,
                Math.Abs(ratio - ideal)));
        }

        return Weights.TimeRatio * Proximity(deviation);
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
        new(name, from.TimeUtc, line.PriceAt(from.X), to.TimeUtc, line.PriceAt(to.X), from.BarIndex, to.BarIndex);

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
