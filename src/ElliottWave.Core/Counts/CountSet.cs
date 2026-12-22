namespace ElliottWave;

public sealed record CountSet(
    Pattern? Primary,
    Pattern? Alternate,
    string? Notice = null,
    Pattern? Context = null,
    IReadOnlyList<Pattern>? ContextChain = null,
    IReadOnlyList<LatticeMember>? Lattice = null)
{
    public static CountSet Empty { get; } = new(null, null);

    public IReadOnlyList<LatticeMember> Members => Lattice ?? [];

    public Pattern? Choose(CountSlot slot) => slot switch
    {
        CountSlot.Primary => Primary,
        CountSlot.Alternate => Alternate,
        _ => Primary,
    };

    public LatticeMember? Find(string id)
    {
        if (string.IsNullOrEmpty(id))
            return null;
        return Members.FirstOrDefault(member => member.Id == id);
    }

    public CountSet RelabelLattice()
    {
        if (Lattice is null || Lattice.Count == 0)
            return this;

        LatticeMember[] assigned = Lattice
            .Select(member => LatticeMember.From(DegreeMeasure.Assign(member.Count)))
            .ToArray();
        return SyncLatticeCounts(this with { Lattice = assigned });
    }

    public CountSet SyncLatticeCounts()
    {
        return SyncLatticeCounts(this);
    }

    private static CountSet SyncLatticeCounts(CountSet counts)
    {
        if (counts.Lattice is null || counts.Lattice.Count == 0)
            return counts;

        LatticeMember[] synced = counts.Lattice
            .Select(member =>
            {
                if (counts.Primary is Pattern primary && SameCount(member.Count, primary))
                    return LatticeMember.From(primary);
                if (counts.Alternate is Pattern alternate && SameCount(member.Count, alternate))
                    return LatticeMember.From(alternate);
                return member;
            })
            .ToArray();
        return counts with { Lattice = synced };
    }

    private static bool SameCount(Pattern left, Pattern right) =>
        left.Family == right.Family
        && left.Origin.BarIndex == right.Origin.BarIndex
        && left.End.BarIndex == right.End.BarIndex
        && left.SamePivots(right);
}

public enum CountSlot
{
    Primary,
    Alternate,
}
