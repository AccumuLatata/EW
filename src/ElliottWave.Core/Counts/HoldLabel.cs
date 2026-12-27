namespace ElliottWave;

/// <summary>Names whether the shown count is a proposal or a hold.</summary>
public static class HoldLabel
{
    public const string Proposal = "Proposal";

    public const string Held = "Held";

    public const string NeedsReview = "Held, needs review";

    public static string? Name(CountSet counts)
    {
        ArgumentNullException.ThrowIfNull(counts);
        if (counts.Held is null)
            return Proposal;
        return counts.HoldNeedsReview ? NeedsReview : Held;
    }
}
