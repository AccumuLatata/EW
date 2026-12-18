namespace ElliottWave;

/// <summary>Shared guideline arithmetic. A guideline never invalidates a count.</summary>
public static class GuidelineMath
{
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
    /// A non-longest actionary leg longer than 2.618 times the median pays the right-look penalty, capped at 15.
    /// </summary>
    public static double RightLook(params double[] lengths)
    {
        if (lengths.Length < 4)
            return 0;

        double[] ordered = lengths.OrderBy(length => length).ToArray();
        double median = ordered.Length % 2 == 1
            ? ordered[ordered.Length / 2]
            : (ordered[ordered.Length / 2 - 1] + ordered[ordered.Length / 2]) / 2;
        double longest = ordered[^1];
        if (median <= 0)
            return 0;

        double penalty = 0;
        foreach (double length in lengths)
        {
            if (length >= longest)
                continue;
            double multiple = length / median;
            if (multiple > Weights.RightLookMultiple)
                penalty += (multiple - Weights.RightLookMultiple) * 10;
        }

        return Math.Min(Weights.RightLookPenalty, penalty);
    }

    public static double DeepWave4(double retrace) =>
        retrace > 0.50 ? Math.Min(Weights.DeepWave4Penalty, (retrace - 0.50) * 40) : 0;
}
