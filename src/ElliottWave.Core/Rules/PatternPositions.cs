namespace ElliottWave;

/// <summary>
/// The only place that says where a triangle, and later a diagonal, may sit.
/// </summary>
public enum WaveSlot
{
    Whole,
    Wave1,
    Wave2,
    Wave3,
    Wave4,
    Wave5,
    WaveA,
    WaveB,
    WaveC,
    WaveD,
    WaveE,
    LastActionary,
    FinalX,
}

public static class PatternPositions
{
    public static bool TriangleAllowed(WaveSlot slot) =>
        slot is WaveSlot.Whole
            or WaveSlot.Wave4
            or WaveSlot.WaveB
            or WaveSlot.WaveE
            or WaveSlot.LastActionary
            or WaveSlot.FinalX;

    public static bool LeadingDiagonalAllowed(WaveSlot slot) =>
        slot is WaveSlot.Wave1 or WaveSlot.WaveA;

    public static bool EndingDiagonalAllowed(WaveSlot slot) =>
        slot is WaveSlot.Wave5 or WaveSlot.WaveC;

    public static bool CombinationAllows(IReadOnlyList<Pattern> actionary, Pattern? finalX)
    {
        int triangles = actionary.Count(IsTriangle) + (finalX is not null && IsTriangle(finalX) ? 1 : 0);
        if (triangles > 1)
            return false;
        if (triangles == 0)
            return true;

        bool lastActionary = actionary.Count > 0 && IsTriangle(actionary[^1]);
        bool xIsTriangle = finalX is not null && IsTriangle(finalX);
        if (lastActionary && !TriangleAllowed(WaveSlot.LastActionary))
            return false;
        if (xIsTriangle && !TriangleAllowed(WaveSlot.FinalX))
            return false;

        for (int i = 0; i < actionary.Count - 1; i++)
        {
            if (IsTriangle(actionary[i]))
                return false;
        }

        return lastActionary || xIsTriangle;
    }

    public static bool IsTriangle(Pattern pattern) =>
        pattern.Family is PatternFamily.ContractingTriangle
            or PatternFamily.BarrierTriangle
            or PatternFamily.ExpandingTriangle;
}
