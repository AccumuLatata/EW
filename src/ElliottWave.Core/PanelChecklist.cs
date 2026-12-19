using System.Globalization;

namespace ElliottWave;

public sealed record PanelRow(string Kind, string Text, EvidenceSelection? Selection);

/// <summary>
/// Formats the rule detail the analyzer already stored. It does not score or validate.
/// </summary>
public static class PanelChecklist
{
    public static IReadOnlyList<PanelRow> Rows(Pattern? count)
    {
        if (count is null)
            return [new PanelRow("Empty", "No valid count in this window.", null)];

        var rows = new List<PanelRow>
        {
            new(
                "Summary",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{count.Family} {count.Phase} {count.Degree} {count.NormalizedScore:0.##}"),
                null),
        };

        foreach (RuleCheck rule in count.Rules)
        {
            if (!rule.Required)
                continue;
            rows.Add(new PanelRow("Hard", $"{rule.Rule} {(rule.Passed ? "pass" : "fail")}", null));
        }

        foreach (IGrouping<string, FibEvidence> group in count.Fibs.GroupBy(fib => fib.Name))
        {
            FibEvidence nearest = group.MinBy(fib => fib.Deviation)!;
            rows.Add(new PanelRow(
                "Guideline",
                string.Create(CultureInfo.InvariantCulture, $"{nearest.Name} measured {nearest.ActualRatio:0.###} ideal {nearest.ExpectedRatio:0.###}"),
                new EvidenceSelection(StrokeKind.Fibonacci, nearest.Name, nearest.ExpectedRatio)));
        }

        foreach (ChannelEvidence channel in count.Channels)
        {
            rows.Add(new PanelRow(
                "Channel",
                string.Create(CultureInfo.InvariantCulture, $"{channel.Name} deviation {channel.Deviation:0.###}"),
                new EvidenceSelection(StrokeKind.Channel, channel.Name, 0)));
        }

        if (double.IsFinite(count.InvalidationPrice) && count.InvalidationRule.Length > 0)
        {
            rows.Add(new PanelRow(
                "Invalidation",
                string.Create(CultureInfo.InvariantCulture, $"{count.InvalidationRule} {count.InvalidationPrice:0.########}"),
                null));
        }

        if (count.LimitPrice is double limit && count.LimitRule.Length > 0)
        {
            rows.Add(new PanelRow(
                "Limit",
                string.Create(CultureInfo.InvariantCulture, $"{count.LimitRule} {limit:0.########}"),
                null));
        }

        foreach (ChartLine target in SceneBuilder.Targets(count))
        {
            double low = Math.Min(target.Price1, target.Price2);
            double high = Math.Max(target.Price1, target.Price2);
            rows.Add(new PanelRow(
                "Target",
                string.Create(CultureInfo.InvariantCulture, $"{target.Label} {low:0.########} to {high:0.########}"),
                null));
        }

        return rows;
    }
}
