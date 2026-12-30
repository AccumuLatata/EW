namespace ElliottWave;

public sealed record CountSet(
    Pattern? Primary,
    Pattern? Alternate,
    string? Notice = null,
    Pattern? Context = null,
    IReadOnlyList<Pattern>? ContextChain = null,
    IReadOnlyList<LatticeMember>? Lattice = null,
    IReadOnlyList<FamilyVerdict>? Alternatives = null,
    ManualCheck? Manual = null,
    HeldCount? Held = null,
    Pattern? HeldPattern = null,
    bool HoldNeedsReview = false,
    string? HoldReviewRule = null,
    IReadOnlyList<Scenario>? Scenarios = null,
    Pattern? ScenarioPattern = null,
    bool ScenarioHeld = false,
    string? SelectedScenarioId = null)
{
    public static CountSet Empty { get; } = new(null, null);

    public IReadOnlyList<LatticeMember> Members => Lattice ?? [];

    public IReadOnlyList<FamilyVerdict> SpanFamilies => Alternatives ?? [];

    public Pattern? Choose(CountSlot slot) => slot switch
    {
        CountSlot.Primary => Primary,
        CountSlot.Alternate => Alternate,
        _ => Primary,
    };

    public Pattern? Choose(string? choice)
    {
        if (string.IsNullOrWhiteSpace(choice) || choice is "Primary" or "Preferred")
            return Primary;
        if (choice == "Alternate")
            return Alternate;
        LatticeMember? byId = Find(choice);
        if (byId is not null)
            return byId.Count;
        return Members.FirstOrDefault(member => string.Equals(CountPicker.Name(member), choice, StringComparison.Ordinal))?.Count;
    }

    /// <summary>The count the chart paints. A hold replaces the proposal choice and leaves Primary stored.</summary>
    public Pattern? Shown(string? choice) => ScenarioPattern ?? (Held is not null ? HeldPattern : Choose(choice));

    public Pattern? Shown(CountSlot slot) => ScenarioPattern ?? (Held is not null ? HeldPattern : Choose(slot));

    public CountSlot SlotOf(string? choice) =>
        choice == "Alternate" ? CountSlot.Alternate : CountSlot.Primary;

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
