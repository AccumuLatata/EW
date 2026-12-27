using Xunit;

namespace ElliottWave.Tests;

[Collection("SharedCounts")]
public class WaveTreeTests
{
    [Fact]
    public void Selecting_a_wave_filters_the_checklist()
    {
        double[] nested =
        [
            100, 130, 110, 170, 140, 190,
            170, 180, 150,
            180, 160, 250, 200, 300,
            270, 285, 240,
            280, 250, 360, 310, 400,
        ];
        Bar[] bars = nested.Select((price, index) =>
        {
            DateTime time = new DateTime(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc).AddMinutes(index);
            return new Bar(index, time, price, price, price, price, 1);
        }).ToArray();
        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute));
        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternFamily.Impulse, counts.Primary.Family);
        Assert.True(counts.Primary.Children.Count >= 2);

        SharedCounts.Clear();
        SharedCounts.Publish("TEST", "1m", counts, CountSlot.Primary);
        IReadOnlyList<PanelRow> open = PanelChecklist.Rows(SharedCounts.Read("TEST", "1m")!);
        string[] openHard = open.Where(row => row.Kind == "Hard").Select(row => row.Text).ToArray();
        Assert.Equal(
            counts.Primary.Children.Select((child, index) =>
                string.Create(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"Wave {index + 1} {child.Family} {child.Phase} {child.NormalizedScore:0.##}")),
            open.Where(row => row.Kind == WaveTree.Kind).Select(row => row.Text));
        Assert.Equal(
            counts.Primary.Rules.Where(rule => rule.Required).Select(rule => rule.Rule + (rule.Passed ? " pass" : " fail")),
            openHard);

        SharedCounts.Select("TEST", "1m", WaveTree.Select(1));
        IReadOnlyList<PanelRow> filtered = PanelChecklist.Rows(SharedCounts.Read("TEST", "1m")!);
        Pattern wave1 = counts.Primary.Children[0];
        Pattern wave2 = counts.Primary.Children[1];
        string[] filteredRules = filtered.Where(row => row.Kind == "Hard").Select(row => row.Text).ToArray();
        Assert.Equal(
            wave1.Rules.Where(rule => rule.Required).Select(rule => rule.Rule + (rule.Passed ? " pass" : " fail")),
            filteredRules);
        foreach (RuleCheck rule in wave2.Rules.Where(rule => rule.Required && wave1.Rules.All(own => own.Rule != rule.Rule || own.Passed != rule.Passed)))
            Assert.DoesNotContain(rule.Rule + (rule.Passed ? " pass" : " fail"), filteredRules);

        ChartScene scene = SceneBuilder.Build(
            counts.Primary,
            new SceneOptions(false, false, false),
            emphasis: WaveTree.Select(1),
            counts: counts,
            bars: bars);
        Assert.Contains(scene.Lines, line => line.Kind == StrokeKind.Impulse && line.Emphasized && line.Label == "1");
        Assert.DoesNotContain(scene.Lines, line => line.Kind == StrokeKind.Impulse && line.Emphasized && line.Label == "2");
        Assert.Equal(1, WaveTree.WaveAtBar(counts.Primary, wave1.End.BarIndex));
        Assert.Equal(2, WaveTree.WaveAtBar(counts.Primary, wave2.End.BarIndex));
        Assert.Equal(
            open.Where(row => row.Kind is "Summary" or "Hard" or "Guideline" or "Channel" or "Invalidation" or "Limit" or "Target").Select(row => row.Kind + " " + row.Text),
            PanelChecklist.Rows(SharedCounts.Read("TEST", "1m")! with { Selection = null })
                .Where(row => row.Kind is "Summary" or "Hard" or "Guideline" or "Channel" or "Invalidation" or "Limit" or "Target")
                .Select(row => row.Kind + " " + row.Text));
    }
}
