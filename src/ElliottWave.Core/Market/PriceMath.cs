namespace ElliottWave;

internal static class PriceMath
{
    public static double Epsilon(double scale) => Math.Max(1e-8, Math.Abs(scale) * 1e-9);

    public static bool Greater(double left, double right) => left > right + Epsilon(right);

    public static bool Less(double left, double right) => left < right - Epsilon(right);

    public static int Sign(WaveDirection direction) => direction == WaveDirection.Bullish ? 1 : -1;

    public static double Directed(double from, double to, WaveDirection direction) =>
        (to - from) * Sign(direction);
}
