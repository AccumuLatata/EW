namespace ElliottWave;

/// <summary>Names whether the shown count is still a proposal. H-03 labels only the empty hold.</summary>
public static class HoldLabel
{
    public const string Proposal = "Proposal";

    public static string? Name(CountSet counts)
    {
        ArgumentNullException.ThrowIfNull(counts);
        return counts.Held is null ? Proposal : null;
    }
}
