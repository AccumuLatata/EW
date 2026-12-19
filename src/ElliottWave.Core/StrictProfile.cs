namespace ElliottWave;

public enum AnalysisProfile
{
    Orthodox,
    Strict,
}

public static class StrictProfile
{
    public static List<Pattern> Apply(IReadOnlyList<Pattern> patterns, AnalysisRequest request)
    {
        ArgumentNullException.ThrowIfNull(patterns);
        ArgumentNullException.ThrowIfNull(request);
        if (request.Profile != AnalysisProfile.Strict)
            return patterns.ToList();

        var kept = new List<Pattern>(patterns.Count);
        foreach (Pattern pattern in patterns)
        {
            if (!Reject(pattern, request))
                kept.Add(pattern);
        }

        return kept;
    }

    private static bool Reject(Pattern pattern, AnalysisRequest request)
    {
        if (request.StrictS1 && DeepWave4(pattern))
            return true;
        if (request.StrictS2 && OddWave2(pattern))
            return true;
        if (request.StrictS3 && ShortC(pattern))
            return true;
        if (request.StrictS4 && pattern.Family == PatternFamily.Impulse && pattern.Truncated)
            return true;
        if (request.StrictS5 && ShortWave3(pattern))
            return true;
        return false;
    }

    private static bool DeepWave4(Pattern pattern)
    {
        if (pattern.Family != PatternFamily.Impulse || pattern.Pivots.Count < 5)
            return false;
        double wave3 = Travel(pattern, 2, 3);
        double retrace = Travel(pattern, 4, 3);
        return wave3 > 0 && retrace / wave3 > 0.5;
    }

    private static bool OddWave2(Pattern pattern)
    {
        if (pattern.Family != PatternFamily.Impulse || pattern.Pivots.Count < 3)
            return false;
        double wave1 = Travel(pattern, 0, 1);
        double retrace = Travel(pattern, 2, 1);
        if (wave1 <= 0)
            return false;
        double ratio = retrace / wave1;
        return ratio < 0.382 || ratio > 0.786;
    }

    private static bool ShortC(Pattern pattern)
    {
        if (pattern.Family != PatternFamily.Zigzag || pattern.Pivots.Count < 4)
            return false;
        double endA = pattern.Pivots[1].Price;
        double endC = pattern.Pivots[3].Price;
        int sign = pattern.Direction == WaveDirection.Bullish ? 1 : -1;
        return !PriceMath.Greater(endC * sign, endA * sign);
    }

    private static bool ShortWave3(Pattern pattern)
    {
        if (pattern.Family != PatternFamily.Impulse || pattern.Pivots.Count < 4)
            return false;
        double wave1 = Travel(pattern, 0, 1);
        double wave3 = Travel(pattern, 2, 3);
        return wave1 > 0 && wave3 / wave1 < 1.618;
    }

    private static double Travel(Pattern pattern, int from, int to)
    {
        int sign = pattern.Direction == WaveDirection.Bullish ? 1 : -1;
        return (pattern.Pivots[to].Price - pattern.Pivots[from].Price) * sign;
    }
}
