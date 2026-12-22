namespace ElliottWave;

/// <summary>
/// Scores an in-progress phase with the guidelines that the printed pivots can measure.
/// A complete shape uses the same scorer as the finished pattern.
/// </summary>
public static class PhaseScore
{
    public static Pattern Apply(Pattern phase, IReadOnlyList<Bar> bars)
    {
        ArgumentNullException.ThrowIfNull(phase);
        ArgumentNullException.ThrowIfNull(bars);

        if (phase.Family == PatternFamily.Impulse && phase.Pivots.Count == 6)
        {
            ImpulseInspection inspection = Impulse.Inspect(phase.Direction, phase.Pivots);
            if (inspection.IsValid)
            {
                ScoredImpulse scored = ImpulseScorer.Score(phase.Direction, phase.Pivots, inspection, bars);
                double normalized = scored.Denominator <= 0
                    ? 0
                    : Math.Clamp((100 * (scored.Score + scored.Penalty) / scored.Denominator) - scored.Penalty, 0, 100);
                return phase with
                {
                    Score = scored.Score,
                    NormalizedScore = normalized,
                    Fibs = scored.Fibs,
                    Channels = scored.Channels,
                    GuidelineDenominator = scored.Denominator,
                    GuidelinePenalty = scored.Penalty,
                };
            }
        }

        if (phase.Pivots.Count == 4 && phase.Family is PatternFamily.Zigzag or PatternFamily.RegularFlat or PatternFamily.ExpandedFlat or PatternFamily.RunningFlat)
        {
            Pattern? shaped = Corrective.Monowaves(phase.Direction, phase.Pivots)
                .FirstOrDefault(candidate => candidate.Family == phase.Family);
            if (shaped is not null)
                return phase with
                {
                    Score = shaped.Score,
                    NormalizedScore = shaped.NormalizedScore,
                    Fibs = shaped.Fibs,
                    Channels = shaped.Channels,
                    GuidelineDenominator = shaped.GuidelineDenominator,
                    GuidelinePenalty = shaped.GuidelinePenalty,
                };
        }

        if (phase.Pivots.Count == 6 && PatternPositions.IsTriangle(phase))
        {
            Pattern? triangle = Triangle.Classify(phase.Direction, phase.Pivots);
            if (triangle is not null && triangle.Family == phase.Family)
                return phase with
                {
                    Score = triangle.Score,
                    NormalizedScore = triangle.NormalizedScore,
                    Fibs = triangle.Fibs,
                    Channels = triangle.Channels,
                    GuidelineDenominator = triangle.GuidelineDenominator,
                    GuidelinePenalty = triangle.GuidelinePenalty,
                };
        }

        if (phase.Pivots.Count == 6 && phase.Family is PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal)
        {
            Pattern? diagonal = Diagonal.Classify(phase.Direction, phase.Pivots);
            if (diagonal is not null && diagonal.Family == phase.Family)
                return phase with
                {
                    Score = diagonal.Score,
                    NormalizedScore = diagonal.NormalizedScore,
                    Fibs = diagonal.Fibs,
                    Channels = diagonal.Channels,
                    GuidelineDenominator = diagonal.GuidelineDenominator,
                    GuidelinePenalty = diagonal.GuidelinePenalty,
                };
        }

        return Partial(phase);
    }

    private static Pattern Partial(Pattern phase)
    {
        var fibs = new List<FibEvidence>();
        double earned = 0;
        double denom = 0;
        IReadOnlyList<Swing> pivots = phase.Pivots;
        int sign = PriceMath.Sign(phase.Direction);

        if (phase.Family == PatternFamily.Impulse || phase.Family is PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal)
        {
            if (pivots.Count >= 3)
                AddRetrace(fibs, ref earned, ref denom, "Wave 2 of wave 1", pivots[0], pivots[1], pivots[2], sign, Weights.Wave2Fib, 0.382, 0.500, 0.618, 0.786);
            if (pivots.Count >= 4)
                AddExtension(fibs, ref earned, ref denom, "Wave 3 extension of wave 1", pivots[0], pivots[1], pivots[2], pivots[3], sign, Weights.Wave3Extension);
            if (pivots.Count >= 5)
                AddRetrace(fibs, ref earned, ref denom, "Wave 4 of wave 3", pivots[2], pivots[3], pivots[4], sign, Weights.Wave4Fib, 0.236, 0.382, 0.500);
        }
        else if (pivots.Count >= 3)
        {
            AddRetrace(fibs, ref earned, ref denom, "B of A", pivots[0], pivots[1], pivots[2], sign, Weights.CorrectiveC, 0.382, 0.500, 0.618, 0.786, logLength: false);
            if (pivots.Count >= 4)
                AddExtension(fibs, ref earned, ref denom, "C of A", pivots[0], pivots[1], pivots[2], pivots[3], sign, Weights.CorrectiveC);
        }

        double normalized = denom <= 0 ? 0 : Math.Clamp(100 * earned / denom, 0, 100);
        return phase with
        {
            Score = Math.Round(earned, 2),
            NormalizedScore = Math.Round(normalized, 2),
            Fibs = fibs,
            GuidelineDenominator = denom,
        };
    }

    private static void AddRetrace(
        List<FibEvidence> fibs,
        ref double earned,
        ref double denom,
        string name,
        Swing origin,
        Swing end,
        Swing retrace,
        int sign,
        double weight,
        double ideal0,
        double ideal1,
        double ideal2,
        double ideal3 = double.NaN,
        bool logLength = true)
    {
        double[] ideals = double.IsFinite(ideal3) ? [ideal0, ideal1, ideal2, ideal3] : [ideal0, ideal1, ideal2];
        double wave = (end.Price - origin.Price) * sign;
        if (wave <= 0)
            return;

        bool log = logLength && MeasureScale.Log;
        double actual = log
            ? PriceMath.Retrace(origin.Price, end.Price, retrace.Price)
            : ((end.Price - retrace.Price) * sign) / wave;
        (double ideal, double deviation) = GuidelineMath.Nearest(actual, ideals);
        double credit = GuidelineMath.Proximity(deviation);
        earned += credit * weight;
        denom += weight;
        double level = log
            ? PriceMath.RetraceLevel(origin.Price, end.Price, ideal)
            : end.Price - (sign * ideal * wave);
        fibs.Add(new FibEvidence(name, origin.TimeUtc, retrace.TimeUtc, end.Price, level, ideal, actual, deviation));
    }

    private static void AddExtension(
        List<FibEvidence> fibs,
        ref double earned,
        ref double denom,
        string name,
        Swing origin,
        Swing end,
        Swing start,
        Swing finish,
        int sign,
        double weight)
    {
        double wave = (end.Price - origin.Price) * sign;
        if (wave <= 0)
            return;

        double actual = MeasureScale.Log
            ? PriceMath.Multiple(start.Price, finish.Price, origin.Price, end.Price)
            : ((finish.Price - start.Price) * sign) / wave;
        (double ideal, double deviation) = GuidelineMath.Nearest(actual, 0.618, 1.000, 1.618, 2.618);
        double credit = GuidelineMath.Proximity(deviation);
        earned += credit * weight;
        denom += weight;
        double level = PriceMath.ExtensionLevel(start.Price, origin.Price, end.Price, ideal);
        fibs.Add(new FibEvidence(name, start.TimeUtc, finish.TimeUtc, start.Price, level, ideal, actual, deviation));
    }
}
