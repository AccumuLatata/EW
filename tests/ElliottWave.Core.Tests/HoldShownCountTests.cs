using Xunit;

namespace ElliottWave.Tests;

[Collection("SharedCounts")]
public class HoldShownCountTests
{
    [Fact]
    public void Count_without_invalidation_cannot_be_held()
    {
        Bar[] bars = Points(HeldImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(bars, Depth1(), "TEST", "1m");

        Assert.NotNull(cache.Counts.Primary);
        Assert.Equal(PatternFamily.DoubleZigzag, cache.Counts.Primary.Family);
        Assert.False(double.IsFinite(cache.Counts.Primary.InvalidationPrice));
        Assert.False(cache.TryHoldShown("Primary", "TEST", "1m", bars[^1].TimeUtc));
        Assert.Null(cache.Counts.Held);
        Assert.Equal(HoldAction.NoInvalidation, cache.HoldNotice);
        Assert.Equal("This count has no invalidation.", cache.HoldNotice);
        Assert.Equal(PatternFamily.DoubleZigzag, cache.Counts.Primary.Family);
        Assert.Equal("Proposal", HoldLabel.Name(cache.Counts));
    }

    [Fact]
    public void Held_lattice_impulse_keeps_origin_bar_zero()
    {
        Bar[] prefix = Points(CleanImpulse);
        Bar[] series = Points(HeldImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");

        Pattern lattice = LatticeImpulse(cache.Counts, 0, 5);
        Assert.True(double.IsFinite(lattice.InvalidationPrice));
        Assert.Equal(0, lattice.Pivots[0].BarIndex);
        Assert.Equal(5, lattice.Pivots[^1].BarIndex);
        Assert.Equal(6, lattice.Pivots.Count);
        DateTime[] times = lattice.Pivots.Select(pivot => pivot.TimeUtc).ToArray();
        string degree = lattice.Degree;

        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", prefix[^1].TimeUtc));
        Assert.NotNull(cache.Counts.Held);
        Assert.Equal(PatternFamily.Impulse, cache.Counts.Primary!.Family);
        Assert.Equal(2, cache.Counts.Primary.Origin.BarIndex);

        cache.OnBarClose(series, Depth1(), "TEST", "1m");

        Assert.NotNull(cache.Counts.Held);
        Assert.NotNull(cache.Counts.HeldPattern);
        Assert.Equal(PatternFamily.Impulse, cache.Counts.Held.Family);
        Assert.Equal(degree, cache.Counts.Held.Degree);
        Assert.Equal(degree, cache.Counts.HeldPattern.Degree);
        Assert.Equal(PatternFamily.Impulse, cache.Counts.HeldPattern.Family);
        Assert.Equal(0, cache.Counts.HeldPattern.Origin.BarIndex);
        Assert.Equal(times, cache.Counts.HeldPattern.Pivots.Select(pivot => pivot.TimeUtc).ToArray());
        Assert.Equal(times, cache.Counts.Held!.Tree.Pivots.Select(pivot => pivot.TimeUtc).ToArray());
        Assert.Equal(PatternFamily.DoubleZigzag, cache.Counts.Primary!.Family);
        Assert.Equal(2, cache.Counts.Primary.Origin.BarIndex);
        Assert.Equal(7, cache.Counts.Primary.End.BarIndex);
        Assert.Same(cache.Counts.HeldPattern, cache.Counts.Shown("Primary"));
        Assert.NotSame(cache.Counts.Primary, cache.Counts.Shown("Primary"));

        ChartScene scene = cache.Scene("Primary", SceneOptions.LabelsOnly);
        Assert.Contains(scene.Lines, line => line.Bar1 == 0);
        Assert.DoesNotContain(scene.Lines, line => line.Kind == StrokeKind.Impulse && line.Bar1 == 2 && line.Bar2 == 7);
        IReadOnlyList<string> sentences = CountNarrative.Sentences(cache.Counts, CountSlot.Primary);
        Assert.StartsWith("Held, complete.", sentences[0], StringComparison.Ordinal);
        Assert.Contains("impulse", sentences[0], StringComparison.Ordinal);
        Assert.Equal("Held, complete", HoldLabel.Name(cache.Counts));

        SharedCounts.Clear();
        SharedCounts.Publish("TEST", "1m", cache.Counts, CountSlot.Primary);
        PanelRow seriesRow = PanelChecklist.Rows(SharedCounts.Read("TEST", "1m")!).Single(row => row.Kind == "Series");
        Assert.Equal("Held, complete TEST 1m", seriesRow.Text);
        PanelRow narrative = PanelChecklist.Rows(SharedCounts.Read("TEST", "1m")!).First(row => row.Kind == "Narrative");
        Assert.StartsWith("Held, complete.", narrative.Text, StringComparison.Ordinal);
        Assert.Contains("impulse", narrative.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Held_proposal_primary_keeps_origin_bar_two()
    {
        Bar[] prefix = Points(CleanImpulse);
        Bar[] series = Points(HeldImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");

        Assert.NotNull(cache.Counts.Primary);
        Assert.Equal(2, cache.Counts.Primary.Origin.BarIndex);
        DateTime origin = cache.Counts.Primary.Origin.TimeUtc;
        DateTime[] times = cache.Counts.Primary.Pivots.Select(pivot => pivot.TimeUtc).ToArray();
        string degree = cache.Counts.Primary.Degree;
        Assert.True(cache.TryHoldShown("Primary", "TEST", "1m", prefix[^1].TimeUtc));

        cache.OnBarClose(series, Depth1(), "TEST", "1m");

        Assert.NotNull(cache.Counts.HeldPattern);
        Assert.Equal(PatternFamily.Impulse, cache.Counts.HeldPattern.Family);
        Assert.Equal(degree, cache.Counts.HeldPattern.Degree);
        Assert.Equal(2, cache.Counts.HeldPattern.Origin.BarIndex);
        Assert.Equal(origin, cache.Counts.HeldPattern.Origin.TimeUtc);
        Assert.Equal(times, cache.Counts.Held!.Tree.Pivots.Take(times.Length).Select(pivot => pivot.TimeUtc).ToArray());
        Assert.Equal(PatternFamily.DoubleZigzag, cache.Counts.Primary!.Family);
        Assert.Equal(2, cache.Counts.Primary.Origin.BarIndex);
        Assert.Equal(7, cache.Counts.Primary.End.BarIndex);
        Assert.Same(cache.Counts.HeldPattern, cache.Counts.Shown("Alternate"));
        Assert.StartsWith("Held", HoldLabel.Name(cache.Counts), StringComparison.Ordinal);
        ChartScene scene = cache.Scene("Alternate", SceneOptions.LabelsOnly);
        Assert.Contains(scene.Lines, line => line.Kind == StrokeKind.Impulse && line.Bar1 == 2 && line.Bar2 == 3);
        Assert.DoesNotContain(scene.Lines, line => line.Kind == StrokeKind.Impulse && line.Bar1 == 2 && line.Bar2 == 7);
        IReadOnlyList<string> sentences = CountNarrative.Sentences(cache.Counts, CountSlot.Alternate);
        Assert.StartsWith("Held.", sentences[0], StringComparison.Ordinal);
        Assert.Contains("impulse", sentences[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Proposal_mode_still_reranks()
    {
        CountSet prefix = ElliottWaveAnalyzer.Analyze(Points(CleanImpulse), Depth1());
        CountSet series = ElliottWaveAnalyzer.Analyze(Points(HeldImpulse), Depth1());

        Assert.Null(prefix.Held);
        Assert.Equal(PatternFamily.Impulse, prefix.Primary!.Family);
        Assert.Equal(2, prefix.Primary.Origin.BarIndex);
        Assert.Equal(5, prefix.Primary.End.BarIndex);

        Assert.Null(series.Held);
        Assert.Equal(PatternFamily.DoubleZigzag, series.Primary!.Family);
        Assert.Equal(2, series.Primary.Origin.BarIndex);
        Assert.Equal(7, series.Primary.End.BarIndex);

        var cache = new AnalysisCache();
        cache.OnBarClose(Points(CleanImpulse), Depth1(), "TEST", "1m");
        Assert.True(cache.TryHoldShown("Primary", "TEST", "1m", Points(CleanImpulse)[^1].TimeUtc));
        cache.ReleaseHold();
        cache.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");
        Assert.Null(cache.Counts.Held);
        Assert.Equal(PatternFamily.DoubleZigzag, cache.Counts.Primary!.Family);
        Assert.Equal(7, cache.Counts.Primary.End.BarIndex);
        Assert.Equal("Proposal", HoldLabel.Name(cache.Counts));
    }

    [Fact]
    public void Hold_settings_round_trip_in_core()
    {
        Bar[] bars = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.LoadHoldText("");
        cache.OnBarClose(bars, Depth1(), "TEST", "1m");
        Assert.Null(cache.Counts.Held);
        Assert.Equal("Proposal", HoldLabel.Name(cache.Counts));

        Assert.True(cache.TryHoldShown("Primary", "TEST", "1m", bars[^1].TimeUtc));
        string text = cache.HoldText;
        Assert.True(HeldCount.TryParse(text, out HeldCount? parsed));
        Assert.NotNull(parsed);
        Assert.Equal(cache.Counts.Held!.Id, parsed.Id);
        Assert.Equal(cache.Counts.Held.Tree.Pivots, parsed.Tree.Pivots);

        var restored = new AnalysisCache();
        restored.LoadHoldText(text);
        restored.OnBarClose(bars, Depth1(), "TEST", "1m");
        Assert.NotNull(restored.Counts.Held);
        Assert.Equal(parsed.Id, restored.Counts.Held.Id);
        Assert.Equal(2, restored.Counts.HeldPattern!.Origin.BarIndex);
        Assert.Equal("Held", HoldLabel.Name(restored.Counts));
        Assert.Equal(PatternFamily.Impulse, restored.Counts.Primary!.Family);
        Assert.Equal(2, restored.Counts.Primary.Origin.BarIndex);

        restored.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");
        Assert.NotNull(restored.Counts.HeldPattern);
        Assert.Equal(PatternFamily.Impulse, restored.Counts.HeldPattern.Family);
        Assert.Equal(2, restored.Counts.HeldPattern.Origin.BarIndex);
        Assert.Equal(parsed.Tree.Pivots.Select(pivot => pivot.TimeUtc), restored.Counts.Held!.Tree.Pivots.Take(parsed.Tree.Pivots.Count).Select(pivot => pivot.TimeUtc));
        Assert.Equal(PatternFamily.DoubleZigzag, restored.Counts.Primary!.Family);
        Assert.Equal(7, restored.Counts.Primary.End.BarIndex);

        var otherChart = new AnalysisCache();
        otherChart.LoadHoldText(text);
        otherChart.OnBarClose(bars, Depth1(), "OTHER", "1m");
        Assert.Null(otherChart.Counts.Held);
        Assert.Equal("Proposal", HoldLabel.Name(otherChart.Counts));

        string before = AnalysisSignature.Build(3, 0.05, 400, 5, Degree.Minute, 1, ChartPreset.Intraday, WindowMode.LastNBars, "09:30", "16:00", "America/New_York", 0.01, 6);
        string withHold = AnalysisSignature.Build(3, 0.05, 400, 5, Degree.Minute, 1, ChartPreset.Intraday, WindowMode.LastNBars, "09:30", "16:00", "America/New_York", 0.01, 6, holdId: parsed.Id, holdRevision: 1);
        Assert.True(AnalysisSignature.Changed(before, withHold));
        Assert.True(AnalysisSignature.Changed(withHold, AnalysisSignature.Build(3, 0.05, 400, 5, Degree.Minute, 1, ChartPreset.Intraday, WindowMode.LastNBars, "09:30", "16:00", "America/New_York", 0.01, 6, holdId: parsed.Id, holdRevision: 2)));

        string indicator = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ElliottWave.Quantower", "ElliottWaveIndicator.cs")));
        Assert.Contains("Hold shown count", indicator, StringComparison.Ordinal);
        Assert.Contains("Release hold", indicator, StringComparison.Ordinal);
        Assert.Contains("Hold text", indicator, StringComparison.Ordinal);
        Assert.Contains("HoldId()", indicator, StringComparison.Ordinal);
        Assert.Contains("holdRevision", indicator, StringComparison.Ordinal);
        int countSetting = indicator.IndexOf("[InputParameter(\"Count\"", StringComparison.Ordinal);
        int latticeSetting = indicator.IndexOf("[InputParameter(\"Lattice count\"", StringComparison.Ordinal);
        Assert.True(countSetting >= 0 && latticeSetting > countSetting);
        string countBlock = indicator[countSetting..latticeSetting];
        Assert.Contains("Preferred", countBlock, StringComparison.Ordinal);
        Assert.Contains("Alternate", countBlock, StringComparison.Ordinal);
        Assert.DoesNotContain("Held", countBlock, StringComparison.Ordinal);
    }

    private static readonly double[] CleanImpulse = [100, 120, 110, 160, 145, 175];

    private static readonly double[] HeldImpulse = [100, 120, 110, 160, 145, 175, 168, 182];

    private static Pattern LatticeImpulse(CountSet counts, int origin, int end)
    {
        LatticeMember? member = counts.Members.FirstOrDefault(item =>
            item.Family == PatternFamily.Impulse
            && item.Count.Origin.BarIndex == origin
            && item.Count.End.BarIndex == end
            && item.Count.Pivots.Count == 6
            && item.Count.Pivots.Select(pivot => pivot.BarIndex).SequenceEqual(Enumerable.Range(origin, 6)));
        Assert.NotNull(member);
        return member.Count;
    }

    private static AnalysisRequest Depth1() => new(3, 0.05, 400, 5, 1, Degree.Minute);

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
