namespace ElliottWave;

/// <summary>
/// Applies later bars to a stored hold. H-02 returns the stored record unchanged.
/// </summary>
public static class HeldCountUpdater
{
    public static HeldCount Update(HeldCount stored, IReadOnlyList<Bar> bars)
    {
        ArgumentNullException.ThrowIfNull(stored);
        ArgumentNullException.ThrowIfNull(bars);
        return stored;
    }
}
