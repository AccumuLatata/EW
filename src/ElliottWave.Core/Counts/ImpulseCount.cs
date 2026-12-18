namespace ElliottWave;

/// <summary>
/// A five-wave impulse at the swing degree. Internal 5-3-5 structure is a later degree,
/// so this object is the monowave impulse: six pivots, the hard rules, and the guideline evidence.
/// </summary>
public sealed record ImpulseCount(
    WaveDirection Direction,
    IReadOnlyList<Swing> Pivots,
    bool Truncated,
    bool LastPivotDeveloping,
    double Score,
    double InvalidationPrice,
    string InvalidationRule,
    IReadOnlyList<RuleCheck> Rules,
    IReadOnlyList<FibEvidence> Fibs,
    IReadOnlyList<ChannelEvidence> Channels)
{
    public Swing Origin => Pivots[0];

    public Swing End => Pivots[5];

    public bool SamePivots(ImpulseCount other)
    {
        for (int i = 0; i < 6; i++)
        {
            if (Pivots[i].BarIndex != other.Pivots[i].BarIndex)
                return false;
        }

        return Direction == other.Direction;
    }
}
