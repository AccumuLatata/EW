namespace ElliottWave;

/// <summary>Wilder ATR, with a simple average until the length is filled.</summary>
public static class Atr
{
    public static double[] Wilder(IReadOnlyList<Bar> bars, int length)
    {
        ArgumentNullException.ThrowIfNull(bars);
        if (length < 1)
            throw new ArgumentOutOfRangeException(nameof(length));

        var atr = new double[bars.Count];
        if (bars.Count == 0)
            return atr;

        atr[0] = bars[0].High - bars[0].Low;
        for (int i = 1; i < bars.Count; i++)
        {
            double trueRange = Math.Max(
                bars[i].High - bars[i].Low,
                Math.Max(
                    Math.Abs(bars[i].High - bars[i - 1].Close),
                    Math.Abs(bars[i].Low - bars[i - 1].Close)));

            atr[i] = i < length
                ? ((atr[i - 1] * i) + trueRange) / (i + 1)
                : ((atr[i - 1] * (length - 1)) + trueRange) / length;
        }

        return atr;
    }

    public static Func<int, double> Reversal(IReadOnlyList<Bar> bars, int length, double multiple)
    {
        if (multiple <= 0)
            throw new ArgumentOutOfRangeException(nameof(multiple));

        double[] atr = Wilder(bars, length);
        return index =>
        {
            if (atr.Length == 0)
                return 0;
            int clamped = Math.Clamp(index, 0, atr.Length - 1);
            return atr[clamped] * multiple;
        };
    }
}
