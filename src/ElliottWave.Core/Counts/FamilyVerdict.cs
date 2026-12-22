namespace ElliottWave;

/// <summary>
/// One family the search accepted or rejected on a stored span. The panel reads this.
/// </summary>
public sealed record FamilyVerdict(
    int OriginBar,
    int EndBar,
    PatternFamily Family,
    bool Accepted,
    string FailedRule);
