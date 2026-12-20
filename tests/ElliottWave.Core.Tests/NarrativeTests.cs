using System.Globalization;
using Xunit;

namespace ElliottWave.Tests;

public class NarrativeTests
{
    [Fact]
    public void Narrative_names_primary_alternate_invalidation_and_next_wave()
    {
        Bar[] bars = Points([400, 340, 370, 280, 310, 240, 280, 255, 300]);
        var cache = new AnalysisCache();
        cache.OnBarClose(bars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute), "TEST", "1m");
        Assert.NotNull(cache.Counts.Primary);

        ChartScene scene = cache.Scene(CountSlot.Primary, new SceneOptions(false, false, true));
        string text = scene.Reasoning ?? "";
        IReadOnlyList<string> sentences = CountNarrative.Sentences(cache.Counts, CountSlot.Primary);
        Assert.Contains(sentences[0], text, StringComparison.Ordinal);
        Assert.Contains(FamilyWords(cache.Counts.Primary.Family), sentences[0], StringComparison.Ordinal);
        if (cache.Counts.Alternate is Pattern alternate)
            Assert.Contains(FamilyWords(alternate.Family), text, StringComparison.Ordinal);
        else
            Assert.Contains("No diverse alternate", text, StringComparison.Ordinal);
        Assert.Contains(cache.Counts.Primary.InvalidationPrice.ToString("0.########", CultureInfo.InvariantCulture), text, StringComparison.Ordinal);
        Assert.Contains("next", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Panel_matches_the_chart_narrative()
    {
        SharedCounts.Clear();
        Bar[] bars = Points([400, 340, 370, 280, 310, 240, 280, 255, 300]);
        var cache = new AnalysisCache();
        cache.OnBarClose(bars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute), "TEST", "1m");
        SharedCounts.Publish("TEST", "1m", cache.Counts, CountSlot.Primary, cache.LastAtr);

        ChartScene scene = cache.Scene(CountSlot.Primary, new SceneOptions(false, false, true));
        IReadOnlyList<string> sentences = CountNarrative.Sentences(cache.Counts, CountSlot.Primary);
        IReadOnlyList<PanelRow> rows = PanelChecklist.Rows(SharedCounts.Read("TEST", "1m")!);
        string[] panel = rows.Where(row => row.Kind == "Narrative").Select(row => row.Text).ToArray();

        Assert.Equal(4, sentences.Count);
        Assert.Equal(sentences, panel);
        foreach (string sentence in sentences)
            Assert.Contains(sentence, scene.Reasoning ?? "", StringComparison.Ordinal);
    }

    private static string FamilyWords(PatternFamily family) => family switch
    {
        PatternFamily.BarrierTriangle => "barrier triangle",
        PatternFamily.DoubleZigzag => "double zigzag",
        PatternFamily.TripleZigzag => "triple zigzag",
        PatternFamily.ContractingTriangle => "contracting triangle",
        PatternFamily.ExpandingTriangle => "expanding triangle",
        PatternFamily.ContractingDiagonal => "contracting diagonal",
        PatternFamily.ExpandingDiagonal => "expanding diagonal",
        PatternFamily.RegularFlat => "regular flat",
        PatternFamily.ExpandedFlat => "expanded flat",
        PatternFamily.RunningFlat => "running flat",
        PatternFamily.DoubleThree => "double three",
        PatternFamily.TripleThree => "triple three",
        _ => family.ToString().ToLowerInvariant(),
    };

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
