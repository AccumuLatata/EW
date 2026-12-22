namespace ElliottWave;

/// <summary>Shared guideline arithmetic. A guideline never invalidates a count.</summary>
public static class GuidelineMath
{
    public static double Length(double from, double to, bool logScale)
    {
        if (logScale && from > 0 && to > 0)
            return Math.Abs(Math.Log(to) - Math.Log(from));
        return Math.Abs(to - from);
    }

    public static double Proximity(double deviation, double full = Weights.FibFullCredit, double zero = Weights.FibZeroCredit)
    {
        if (!double.IsFinite(deviation))
            return 0;
        if (deviation <= full)
            return 1;
        if (deviation >= zero)
            return 0;
        return 1 - ((deviation - full) / (zero - full));
    }

    public static (double Ideal, double Deviation) Nearest(double actual, params double[] ideals)
    {
        double best = ideals[0];
        double deviation = double.IsFinite(actual) ? Math.Abs(actual - best) : double.PositiveInfinity;
        if (!double.IsFinite(actual))
            return (best, deviation);

        for (int i = 1; i < ideals.Length; i++)
        {
            if (!double.IsFinite(ideals[i]))
                continue;
            double next = Math.Abs(actual - ideals[i]);
            if (next < deviation)
            {
                deviation = next;
                best = ideals[i];
            }
        }

        return (best, deviation);
    }

    public static bool Extended(double length, double otherA, double otherB) =>
        length >= Weights.ExtensionMultiple * Math.Min(otherA, otherB) - 1e-9;

    public static bool WithinFullCredit(double left, double right)
    {
        double scale = Math.Max(left, right);
        return scale > 0 && Math.Abs(left - right) / scale <= Weights.FibFullCredit;
    }

    /// <summary>
    /// The median and the longest leg come from the actionary lengths. A corrective leg, and any actionary leg that is not the longest, pays when it is longer than 2.618 times that median. The total is capped at 15.
    /// </summary>
    public static double RightLook(IReadOnlyList<double> actionary, params double[] otherLegs)
    {
        if (actionary.Count == 0)
            return 0;

        double[] ordered = actionary.OrderBy(length => length).ToArray();
        double median = ordered.Length % 2 == 1
            ? ordered[ordered.Length / 2]
            : (ordered[(ordered.Length / 2) - 1] + ordered[ordered.Length / 2]) / 2;
        double longest = ordered[^1];
        if (median <= 0)
            return 0;

        double penalty = 0;
        foreach (double length in actionary)
        {
            if (length >= longest)
                continue;
            penalty += RightLookCharge(length, median);
        }

        foreach (double length in otherLegs)
            penalty += RightLookCharge(length, median);

        return Math.Min(Weights.RightLookPenalty, penalty);
    }

    private static double RightLookCharge(double length, double median)
    {
        double multiple = length / median;
        return multiple > Weights.RightLookMultiple ? (multiple - Weights.RightLookMultiple) * 10 : 0;
    }

    public static double DeepWave4(double retrace) =>
        retrace > 0.50 ? Math.Min(Weights.DeepWave4Penalty, (retrace - 0.50) * 40) : 0;
}
