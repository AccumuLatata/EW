namespace ElliottWave;

public enum PatternFamily
{
    Impulse,
    Zigzag,
    DoubleZigzag,
    TripleZigzag,
    RegularFlat,
    ExpandedFlat,
    RunningFlat,
    ContractingTriangle,
    BarrierTriangle,
    ExpandingTriangle,
    ContractingDiagonal,
    ExpandingDiagonal,
    DoubleThree,
    TripleThree,
}

public enum PatternPhase
{
    Complete,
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
    Connector,
}

public enum PivotStatus
{
    Developing,
    Confirmed,
}

/// <summary>Ending versus leading is a structure label on a contracting or expanding diagonal, not a separate family.</summary>
public enum DiagonalStyle
{
    Unassigned,
    Ending,
    Leading,
}

/// <summary>
/// One Elliott pattern. PR-04 adds triangles and sideways combinations. Running is a flag on a triangle, not a separate boundary class.
/// </summary>
public sealed record Pattern(
    PatternFamily Family,
    WaveDirection Direction,
    string Degree,
    IReadOnlyList<Swing> Pivots,
    IReadOnlyList<Pattern> Children,
    PatternPhase Phase,
    PivotStatus Status,
    bool Truncated,
    double Score,
    double NormalizedScore,
    double InvalidationPrice,
    string InvalidationRule,
    IReadOnlyList<RuleCheck> Rules,
    IReadOnlyList<FibEvidence> Fibs,
    IReadOnlyList<ChannelEvidence> Channels,
    bool Running = false,
    DiagonalStyle Style = DiagonalStyle.Unassigned,
    double GuidelineDenominator = 0,
    double GuidelinePenalty = 0,
    double? LimitPrice = null,
    string LimitRule = "",
    bool VisitDeveloping = false,
    double VisitAtr = double.NaN)
{
    public const string UnassignedDegree = "Unassigned";

    public Swing Origin => Pivots[0];

    public Swing End => Pivots[^1];

    public bool LastPivotDeveloping => Status == PivotStatus.Developing;

    public bool SamePivots(Pattern other)
    {
        if (Pivots.Count != other.Pivots.Count || Direction != other.Direction || Family != other.Family)
            return false;

        for (int i = 0; i < Pivots.Count; i++)
        {
            if (Pivots[i].BarIndex != other.Pivots[i].BarIndex)
                return false;
        }

        return true;
    }
}
