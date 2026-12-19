namespace ElliottWave;

public static class PriceText
{
    public static string Format(double tickSize)
    {
        double tick = tickSize > 0 ? tickSize : 0.01;
        int decimals = 0;
        double probe = tick;
        while (decimals < 8 && Math.Abs(probe - Math.Round(probe)) >= 1e-8)
        {
            probe *= 10;
            decimals++;
        }

        return decimals == 0 ? "0" : "0." + new string('0', decimals);
    }
}
