using System.Globalization;

namespace ElliottWave;

public sealed record PanelRow(
    string Kind,
    string Text,
    EvidenceSelection? Selection,
    string? ScenarioId = null,
    string? Command = null);

/// <summary>
/// Formats the rule detail the analyzer already stored. It does not score or validate.
/// </summary>
public static class PanelChecklist
{
    public static IReadOnlyList<PanelRow> Rows(Pattern? count, double latestAtr = double.NaN)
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
            if (group.Key == "Triangle thrust")
            {
                rows.Add(new PanelRow("Guideline", Thrust(group.ToArray()), new EvidenceSelection(StrokeKind.Fibonacci, group.Key, group.First().ExpectedRatio)));
                continue;
            }

            FibEvidence nearest = group.MinBy(fib => fib.Deviation)!;
            rows.Add(new PanelRow(
                "Guideline",
                Guideline(nearest),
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

        bool drewThrust = false;
        foreach (ChartLine target in SceneBuilder.Targets(count, latestAtr))
        {
            double low = Math.Min(target.Price1, target.Price2);
            double high = Math.Max(target.Price1, target.Price2);
            drewThrust |= target.Label == "Triangle thrust";
            rows.Add(new PanelRow(
                "Target",
                string.Create(CultureInfo.InvariantCulture, $"{target.Label} {low:0.########} to {high:0.########}"),
                null));
        }

        FibEvidence[] storedThrust = count.Fibs.Where(fib => fib.Name == "Triangle thrust").ToArray();
        if (!drewThrust && storedThrust.Length >= 2)
        {
            double low = storedThrust.Min(fib => fib.LevelPrice);
            double high = storedThrust.Max(fib => fib.LevelPrice);
            rows.Add(new PanelRow(
                "Target",
                string.Create(CultureInfo.InvariantCulture, $"Triangle thrust {low:0.########} to {high:0.########}"),
                null));
        }

        return rows;
    }

    public static IReadOnlyList<PanelRow> Rows(SharedCount shared)
    {
        ArgumentNullException.ThrowIfNull(shared);
        var rows = new List<PanelRow>();
        foreach (string sentence in CountNarrative.SentencesFor(shared.Counts, shared.Slot, shared.LatticeId, shared.PriceFormat))
            rows.Add(new PanelRow("Narrative", sentence, null));
        string series = shared.Symbol + " " + shared.Period;
        if (HoldLabel.Name(shared.Counts) is string proposal)
            series = proposal + " " + series;
        rows.Add(new PanelRow("Series", series, null));
        rows.Add(new PanelRow("Command", PanelCommands.HoldShown, null, Command: PanelCommands.HoldShown));
        rows.Add(new PanelRow("Command", PanelCommands.ReleaseHold, null, Command: PanelCommands.ReleaseHold));
        rows.Add(new PanelRow("Command", PanelCommands.SaveScenario, null, Command: PanelCommands.SaveScenario));
        rows.Add(new PanelRow("Command", PanelCommands.HoldScenario, null, Command: PanelCommands.HoldScenario));
        if (!string.IsNullOrEmpty(shared.FrameNotice))
            rows.Add(new PanelRow("Frame", shared.FrameNotice, null));
        foreach (Scenario scenario in shared.Counts.Scenarios ?? [])
            rows.Add(new PanelRow("Scenario", ScenarioBook.Label(scenario), null, scenario.Id));
        foreach (ChangeEvent item in shared.ChangeLog ?? [])
            rows.Add(new PanelRow("Change", ChangeLog.Label(item), null));
        foreach (DegreeSummaryRow summary in DegreeSummary.Rows(shared.Counts, shared.LastPrice, shared.LastAtr))
            rows.Add(new PanelRow("SummaryDegree", DegreeSummary.Format(summary, shared.PriceFormat), null));
        Pattern? count = shared.Counts.ScenarioPattern ?? (shared.Counts.Held is not null
            ? shared.Counts.HeldPattern
            : string.IsNullOrWhiteSpace(shared.LatticeId) ? shared.Counts.Choose(shared.Slot) : shared.Counts.Choose(shared.LatticeId));
        if (count is not null)
        {
            IReadOnlyList<string> sentences = CountNarrative.SentencesFor(shared.Counts, shared.Slot, shared.LatticeId, shared.PriceFormat);
            rows.Add(new PanelRow("Phase", $"{count.Degree} {count.Family}, phase {count.Phase}.", null));
            rows.Add(new PanelRow("LearnerInvalidation", sentences.Count == 4 ? sentences[2] : "Invalidation: none stored.", null));
            rows.Add(new PanelRow("NextWave", sentences.Count == 4 ? sentences[3] : "", null));
        }

        int? wave = WaveTree.SelectedWave(shared.Selection);
        Pattern? checklist = count;
        if (count is not null && wave is int selected && WaveTree.Child(count, selected) is Pattern child)
            checklist = child;
        rows.AddRange(Rows(checklist, shared.LastAtr));
        if (count is not null)
            rows.AddRange(WaveTree.Rows(count));
        if (checklist is not null)
            rows.AddRange(SpanAlternatives.Rows(shared.Counts, checklist));
        if (shared.Counts.Manual is ManualCheck manual)
        {
            rows.Add(new PanelRow(
                "ManualCheck",
                manual.Passed ? "Manual count check pass " + manual.Family : "Manual count check fail " + manual.FailedRule,
                null));
            if (manual.Count is Pattern checkedCount)
            {
                foreach (RuleCheck rule in checkedCount.Rules.Where(rule => rule.Required))
                    rows.Add(new PanelRow("ManualRule", rule.Rule + (rule.Passed ? " pass" : " fail"), null));
                if (double.IsFinite(checkedCount.InvalidationPrice))
                {
                    rows.Add(new PanelRow(
                        "ManualInvalidation",
                        string.Create(CultureInfo.InvariantCulture, $"{checkedCount.InvalidationRule} {checkedCount.InvalidationPrice:0.########}"),
                        null));
                }

                foreach (ChartLine target in SceneBuilder.Targets(checkedCount, shared.LastAtr))
                {
                    double low = Math.Min(target.Price1, target.Price2);
                    double high = Math.Max(target.Price1, target.Price2);
                    rows.Add(new PanelRow(
                        "ManualTarget",
                        string.Create(CultureInfo.InvariantCulture, $"{target.Label} {low:0.########} to {high:0.########}"),
                        null));
                }
            }
        }

        return rows;
    }

    private static string Guideline(FibEvidence fib)
    {
        if (fib.Name == "Wave 3 volume")
            return string.Create(CultureInfo.InvariantCulture, $"Wave 3 volume wave 1 {fib.FromPrice:0.###} wave 3 {fib.LevelPrice:0.###} wave 5 {fib.ActualRatio:0.###} {(fib.Deviation == 0 ? "pass" : "fail")}");
        if (fib.Name == "Wave 5 momentum")
            return string.Create(CultureInfo.InvariantCulture, $"Wave 5 momentum wave 3 slope {fib.FromPrice:0.###} wave 5 slope {fib.LevelPrice:0.###} {(fib.Deviation == 0 ? "pass" : "fail")}");
        if (fib.Name == "Wave 5 net travel")
            return string.Create(CultureInfo.InvariantCulture, $"Wave 5 net travel level {fib.LevelPrice:0.###} ideal {fib.ExpectedRatio:0.###} deviation {fib.Deviation:0.###}");
        if (fib.Name == "Fib cluster")
        {
            double low = Math.Min(fib.FromPrice, fib.ExpectedRatio);
            double high = Math.Max(fib.FromPrice, fib.ExpectedRatio);
            return string.Create(CultureInfo.InvariantCulture, $"Fib cluster {low:0.###} to {high:0.###}");
        }

        if (fib.Name == "Extended fifth retrace")
        {
            double low = Math.Min(fib.FromPrice, fib.LevelPrice);
            double high = Math.Max(fib.FromPrice, fib.LevelPrice);
            return string.Create(CultureInfo.InvariantCulture, $"Extended fifth retrace {low:0.###} to {high:0.###}");
        }
        if (fib.Name is "Alternation of mode" or "Prior fourth" or "Corrective alternation" or "Throw-over" or "Triangle E")
            return $"{fib.Name} {(fib.Deviation == 0 ? "pass" : "fail")}";
        return string.Create(CultureInfo.InvariantCulture, $"{fib.Name} measured {fib.ActualRatio:0.###} ideal {fib.ExpectedRatio:0.###}");
    }

    private static string Thrust(IReadOnlyList<FibEvidence> fibs)
    {
        double low = fibs.Min(fib => fib.LevelPrice);
        double high = fibs.Max(fib => fib.LevelPrice);
        double center = fibs[0].ActualRatio;
        return string.Create(CultureInfo.InvariantCulture, $"Triangle thrust {low:0.###} to {high:0.###} center {center:0.###}");
    }
}
