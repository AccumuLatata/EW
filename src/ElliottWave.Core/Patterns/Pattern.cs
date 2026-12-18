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
}

public enum PatternPhase
{
    Complete,
}

public enum PivotStatus
{
    Developing,
    Confirmed,
}

/// <summary>
/// One Elliott pattern. PR-03 carries a completed impulse, zigzag, double or triple zigzag, or flat, with no children.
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
    IReadOnlyList<ChannelEvidence> Channels)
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
