using Xunit;

namespace ElliottWave.Tests;

[Collection("SharedCounts")]
public class ProposalLabelTests
{
    [Fact]
    public void Proposal_status_names_the_automatic_count()
    {
        Bar[] bars = Points([100, 120, 110, 160, 145, 175]);
        var cache = new AnalysisCache();
        cache.OnBarClose(bars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute), "TEST", "1m");
        Assert.NotNull(cache.Counts.Primary);
        Assert.Null(cache.Counts.Held);
        Assert.Equal("Proposal", HoldLabel.Name(cache.Counts));

        IReadOnlyList<string> sentences = CountNarrative.Sentences(cache.Counts, CountSlot.Primary);
        Assert.StartsWith("Proposal.", sentences[0], StringComparison.Ordinal);
        Assert.Contains("Preferred reading:", sentences[0], StringComparison.Ordinal);
        Assert.StartsWith("Alternate reading:", sentences[1], StringComparison.Ordinal);
        Assert.StartsWith("Invalidation", sentences[2], StringComparison.Ordinal);
        Assert.StartsWith("Next:", sentences[3], StringComparison.Ordinal);

        SharedCounts.Clear();
        SharedCounts.Publish("TEST", "1m", cache.Counts, CountSlot.Primary);
        PanelRow series = PanelChecklist.Rows(SharedCounts.Read("TEST", "1m")!).Single(row => row.Kind == "Series");
        Assert.Equal("Proposal TEST 1m", series.Text);

        int calls = cache.AnalyzeCalls;
        Pattern? alternate = cache.Counts.Choose(CountSlot.Alternate);
        Assert.Equal(calls, cache.AnalyzeCalls);
        Assert.Equal(cache.Counts.Primary.Family, ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute)).Primary!.Family);
        Assert.Equal(2, cache.Counts.Primary.Origin.BarIndex);
        Assert.Equal(5, cache.Counts.Primary.End.BarIndex);
        _ = alternate;

        string indicator = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ElliottWave.Quantower", "ElliottWaveIndicator.cs")));
        Assert.Contains("HoldLabel.Name(cache.Counts)", indicator, StringComparison.Ordinal);
        Assert.Contains("hold}{count.Degree}", indicator, StringComparison.Ordinal);
    }

    private static Bar[] Points(double[] prices)
    {
        var bars = new Bar[prices.Length];
        DateTime time = new(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc);
        for (int i = 0; i < prices.Length; i++)
        {
            bars[i] = new Bar(i, time, prices[i], prices[i], prices[i], prices[i], 1);
            time = time.AddMinutes(1);
        }

        return bars;
    }
}
