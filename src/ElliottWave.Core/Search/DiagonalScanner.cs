namespace ElliottWave;

public static class DiagonalScanner
{
    public static List<Pattern> Find(IReadOnlyList<Swing> swings, int maxSwingStep)
    {
        ArgumentNullException.ThrowIfNull(swings);
        var found = new List<Pattern>();
        Collect(swings, WaveDirection.Bullish, maxSwingStep, found);
        Collect(swings, WaveDirection.Bearish, maxSwingStep, found);
        return found;
    }

    private static void Collect(
        IReadOnlyList<Swing> swings,
        WaveDirection direction,
        int maxSwingStep,
        List<Pattern> found)
    {
        SwingKind first = direction == WaveDirection.Bullish ? SwingKind.Low : SwingKind.High;
        var chosen = new int[6];
        for (int origin = 0; origin < swings.Count; origin++)
        {
            if (swings[origin].Kind != first)
                continue;

            chosen[0] = origin;
            Walk(swings, direction, maxSwingStep, chosen, depth: 1, previous: origin, found);
        }
    }

    private static void Walk(
        IReadOnlyList<Swing> swings,
        WaveDirection direction,
        int maxSwingStep,
        int[] chosen,
        int depth,
        int previous,
        List<Pattern> found)
    {
        int last = Math.Min(swings.Count - 1, previous + maxSwingStep);
        for (int index = previous + 1; index <= last; index += 2)
        {
            if (!ImpulseScanner.LegIsExtreme(swings, direction, depth, previous, index))
                continue;

            chosen[depth] = index;
            if (depth == 5)
            {
                Swing[] pivots =
                [
                    swings[chosen[0]], swings[chosen[1]], swings[chosen[2]],
                    swings[chosen[3]], swings[chosen[4]], swings[chosen[5]],
                ];
                Pattern? diagonal = Diagonal.Classify(direction, pivots);
                if (diagonal is not null)
                    found.Add(diagonal);
            }
            else
            {
                Walk(swings, direction, maxSwingStep, chosen, depth + 1, index, found);
            }
        }
    }
}
