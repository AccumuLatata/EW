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
}

public enum CountSlot
{
    Primary,
    Alternate,
}
