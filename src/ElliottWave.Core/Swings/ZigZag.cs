namespace ElliottWave;

/// <summary>
/// Reversal zigzag. A pivot is confirmed when price moves back through it by at least the reversal distance.
/// The final extreme is returned as a developing swing so the current leg can be counted.
/// </summary>
public static class ZigZag
{
    public static IReadOnlyList<Swing> Detect(IReadOnlyList<Bar> bars, double reversal)
    {
        if (reversal <= 0)
            throw new ArgumentOutOfRangeException(nameof(reversal), "Reversal must be positive.");

        return Detect(bars, _ => reversal);
    }

    public static IReadOnlyList<Swing> Detect(IReadOnlyList<Bar> bars, Func<int, double> reversalAt)
    {
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(reversalAt);

        var swings = new List<Swing>();
        if (bars.Count == 0)
            return swings;

        int lowIndex = 0;
        int highIndex = 0;
        int direction = 0;
        int extremeIndex = 0;
        double extremePrice = bars[0].High;

        for (int i = 1; i < bars.Count; i++)
        {
            double reversal = reversalAt(i);
            Bar bar = bars[i];
            if (direction == 0)
            {
                if (bar.High > bars[highIndex].High)
                    highIndex = i;
                if (bar.Low < bars[lowIndex].Low)
                    lowIndex = i;

                if (reversal <= 0)
                    continue;

                double rise = bar.High - bars[lowIndex].Low;
                double drop = bars[highIndex].High - bar.Low;
                if (rise >= reversal && rise >= drop)
                {
                    Add(swings, bars[lowIndex], SwingKind.Low, developing: false);
                    direction = 1;
                    extremeIndex = i;
                    extremePrice = bar.High;
                }
                else if (drop >= reversal)
                {
                    Add(swings, bars[highIndex], SwingKind.High, developing: false);
                    direction = -1;
                    extremeIndex = i;
                    extremePrice = bar.Low;
                }

                continue;
            }

            if (reversal <= 0)
            {
                if (direction > 0 && bar.High >= extremePrice)
                {
                    extremePrice = bar.High;
                    extremeIndex = i;
                }
                else if (direction < 0 && bar.Low <= extremePrice)
                {
                    extremePrice = bar.Low;
                    extremeIndex = i;
                }

                continue;
            }

            if (direction > 0)
            {
                if (bar.High >= extremePrice)
                {
                    extremePrice = bar.High;
                    extremeIndex = i;
                }

                if (extremePrice - bar.Low >= reversal)
                {
                    Add(swings, bars[extremeIndex], SwingKind.High, developing: false);
                    direction = -1;
                    extremePrice = bar.Low;
                    extremeIndex = i;
                }
            }
            else
            {
                if (bar.Low <= extremePrice)
                {
                    extremePrice = bar.Low;
                    extremeIndex = i;
                }

                if (bar.High - extremePrice >= reversal)
                {
                    Add(swings, bars[extremeIndex], SwingKind.Low, developing: false);
                    direction = 1;
                    extremePrice = bar.High;
                    extremeIndex = i;
                }
            }
        }

        if (direction > 0)
            Add(swings, bars[extremeIndex], SwingKind.High, developing: true);
        else if (direction < 0)
            Add(swings, bars[extremeIndex], SwingKind.Low, developing: true);

        return swings;
    }

    private static void Add(List<Swing> swings, Bar bar, SwingKind kind, bool developing)
    {
        if (swings.Count > 0 && swings[^1].BarIndex == bar.Index)
            return;

        double price = kind == SwingKind.High ? bar.High : bar.Low;
        swings.Add(new Swing(swings.Count, bar.Index, bar.TimeUtc, price, kind, developing));
    }
}
