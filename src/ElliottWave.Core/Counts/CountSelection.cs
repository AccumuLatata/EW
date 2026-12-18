namespace ElliottWave;

public sealed record CountSelection(ImpulseCount? Primary, ImpulseCount? Alternate)
{
    public static CountSelection Empty { get; } = new(null, null);

    public ImpulseCount? Choose(CountSlot slot) => slot switch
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
