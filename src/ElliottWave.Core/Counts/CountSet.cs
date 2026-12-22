namespace ElliottWave;

public sealed record CountSet(Pattern? Primary, Pattern? Alternate, string? Notice = null, Pattern? Context = null, IReadOnlyList<Pattern>? ContextChain = null)
{
    public static CountSet Empty { get; } = new(null, null);

    public Pattern? Choose(CountSlot slot) => slot switch
    {
        CountSlot.Primary => Primary,
        CountSlot.Alternate => Alternate,
        _ => Primary,
    };
}

public enum CountSlot
{
    Primary,
    Alternate,
}
