using Xunit;

namespace ElliottWave.Tests;

public class ReasoningPanelTests
{
    [Fact]
    public void Panel_matches_the_indicator_result()
    {
        SharedCounts.Clear();
        Bar[] bars = [Bar.Point(0, 100), Bar.Point(1, 120), Bar.Point(2, 110), Bar.Point(3, 160), Bar.Point(4, 145), Bar.Point(5, 175)];
        var request = new AnalysisRequest(3, 0.4, 50, 5, 1);
        var indicator = new AnalysisCache();
        indicator.OnBarClose(bars, request, "ES", "1m");
        SharedCounts.Publish("ES", "1m", indicator.Counts, CountSlot.Primary);
        int indicatorCalls = indicator.AnalyzeCalls;

        Pattern? fromPanel = CountShare.ForPanel("ES", "1m", bars, request, out int panelCalls);
        Pattern? fromIndicator = indicator.Counts.Primary;

        Assert.NotNull(fromIndicator);
        Assert.NotNull(fromPanel);
        Assert.Equal(0, panelCalls);
        Assert.Equal(indicatorCalls, indicator.AnalyzeCalls);
        Assert.Equal(fromIndicator.InvalidationPrice, fromPanel.InvalidationPrice);
        Assert.Equal(fromIndicator.NormalizedScore, fromPanel.NormalizedScore);
        Assert.Equal(fromIndicator.Rules.Select(rule => rule.Rule), fromPanel.Rules.Select(rule => rule.Rule));

        IReadOnlyList<PanelRow> rows = PanelChecklist.Rows(fromPanel);
        Assert.Contains(rows, row => row.Kind == "Summary" && row.Text.Contains(fromPanel.Family.ToString(), StringComparison.Ordinal));
        Assert.Contains(rows, row => row.Kind == "Hard");
        Assert.Equal(
            fromIndicator.Rules.Where(rule => rule.Required).Select(rule => rule.Rule),
            rows.Where(row => row.Kind == "Hard").Select(row => row.Text.EndsWith(" fail", StringComparison.Ordinal) ? row.Text[..^5] : row.Text[..^5]));
    }

    [Fact]
    public void Selected_row_emphasizes_the_stored_fib()
    {
        SharedCounts.Clear();
        Bar[] bars = [Bar.Point(0, 100), Bar.Point(1, 120), Bar.Point(2, 110), Bar.Point(3, 160), Bar.Point(4, 145), Bar.Point(5, 175)];
        var cache = new AnalysisCache();
        cache.OnBarClose(bars, new AnalysisRequest(3, 0.4, 50, 5, 1), "ES", "1m");
        SharedCounts.Publish("ES", "1m", cache.Counts, CountSlot.Primary);
        EvidenceSelection? selection = PanelChecklist.Rows(cache.Counts.Primary).FirstOrDefault(row => row.Selection is not null)?.Selection;
        Assert.NotNull(selection);
        SharedCounts.Select("ES", "1m", selection);
        int calls = cache.AnalyzeCalls;

        ChartScene scene = cache.Scene(CountSlot.Primary, new SceneOptions(true, true, false), emphasis: SharedCounts.Read("ES", "1m")!.Selection);
        Assert.Equal(calls, cache.AnalyzeCalls);
        Assert.Contains(scene.Lines, line => line.Emphasized && line.Kind == selection.Kind && line.Label.Contains(selection.Name, StringComparison.Ordinal));
    }
}
