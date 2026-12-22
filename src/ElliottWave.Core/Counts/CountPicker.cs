using System.Globalization;

namespace ElliottWave;

/// <summary>
/// Names the Count choices from the stored lattice. It does not rescan.
/// </summary>
public static class CountPicker
{
    public static IReadOnlyList<string> Choices(CountSet counts)
    {
        ArgumentNullException.ThrowIfNull(counts);
        var choices = new List<string> { "Preferred", "Alternate" };
        string? primaryId = counts.Primary is null ? null : LatticeMember.StableId(counts.Primary);
        string? alternateId = counts.Alternate is null ? null : LatticeMember.StableId(counts.Alternate);
        foreach (LatticeMember member in counts.Members)
        {
            if (member.Id == primaryId || member.Id == alternateId)
                continue;
            choices.Add(Name(member));
        }

        return choices;
    }

    public static string Name(LatticeMember member) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{member.Degree} {member.Family} {member.NormalizedScore:0.##}");

    public static string ConsensusStatus(CountSet counts, Pattern? shown, double lastPrice, double latestAtr)
    {
        if (shown is null)
            return "";
        DegreeSummaryRow? row = DegreeSummary.Rows(counts, lastPrice, latestAtr)
            .FirstOrDefault(item => string.Equals(item.Degree, shown.Degree, StringComparison.Ordinal));
        if (row is null)
            return "";
        return row.Trend == "Split" ? $", {row.Trend}, Split" : $", {row.Trend}, agrees";
    }
}
