namespace ElliottWave;

/// <summary>Names whether the shown count is a proposal or a hold.</summary>
public static class HoldLabel
{
    public const string Proposal = "Proposal";

    public const string Held = "Held";

    public static string? Name(CountSet counts)
    {
        ArgumentNullException.ThrowIfNull(counts);
        return counts.Held is null ? Proposal : Held;
    }
}
