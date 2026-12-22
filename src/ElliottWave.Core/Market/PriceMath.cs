namespace ElliottWave;

internal static class PriceMath
{
    public static double Epsilon(double scale) => Math.Max(1e-8, Math.Abs(scale) * 1e-9);

    public static bool Greater(double left, double right) => left > right + Epsilon(right);

    public static bool Less(double left, double right) => left < right - Epsilon(right);

    public static int Sign(WaveDirection direction) => direction == WaveDirection.Bullish ? 1 : -1;

    public static double Directed(double from, double to, WaveDirection direction) =>
        (to - from) * Sign(direction);

    public static double Length(double from, double to)
    {
        if (MeasureScale.Log && from > 0 && to > 0)
            return Math.Abs(Math.Log(to) - Math.Log(from));
        return Math.Abs(to - from);
    }

    public static double Retrace(double start, double end, double reaction)
    {
        double wave = Length(start, end);
        return wave > 0 ? Length(end, reaction) / wave : double.NaN;
    }

    public static double Multiple(double partFrom, double partTo, double baseFrom, double baseTo)
    {
        double basis = Length(baseFrom, baseTo);
        return basis > 0 ? Length(partFrom, partTo) / basis : double.NaN;
    }

    public static double RetraceLevel(double start, double end, double ratio)
    {
        if (MeasureScale.Log && start > 0 && end > 0)
            return end * Math.Pow(start / end, ratio);
        return end - ((end - start) * ratio);
    }

    public static double ExtensionLevel(double from, double baseFrom, double baseTo, double ratio)
    {
        if (MeasureScale.Log && from > 0 && baseFrom > 0 && baseTo > 0)
            return from * Math.Pow(baseTo / baseFrom, ratio);
        return from + ((baseTo - baseFrom) * ratio);
    }
}
