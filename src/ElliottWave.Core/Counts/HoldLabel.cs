namespace ElliottWave;

/// <summary>Names whether the shown count is a proposal or a hold.</summary>
public static class HoldLabel
{
    public const string Proposal = "Proposal";

    public const string Held = "Held";

    public const string NeedsReview = "Held, needs review";

    public const string Complete = "Held, complete";

    public const string Scenario = "Scenario";

    public static string? Name(CountSet counts)
    {
        ArgumentNullException.ThrowIfNull(counts);
        if (counts.ScenarioPattern is not null && !counts.ScenarioHeld)
            return Scenario;
        if (counts.Held is null)
            return Proposal;
        if (counts.HoldNeedsReview)
            return NeedsReview;
        if (counts.HeldPattern is Pattern held
            && held.Phase == PatternPhase.Complete
            && held.Status == PivotStatus.Confirmed
            && !held.End.IsDeveloping)
            return Complete;
        return Held;
    }
}
