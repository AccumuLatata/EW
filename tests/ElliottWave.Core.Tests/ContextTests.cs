using Xunit;

namespace ElliottWave.Tests;

public class ContextTests
{
    [Fact]
    public void Context_draws_the_completed_impulse_before_the_correction()
    {
        Bar[] bars = Points([400, 340, 370, 280, 310, 240, 280, 255, 300]);
        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute));

        Assert.NotNull(counts.Primary);
        Assert.Equal(bars[^1].Index, counts.Primary.End.BarIndex);
        Assert.NotNull(counts.Context);
        Assert.Equal(PatternFamily.Zigzag, counts.Context.Family);
        Assert.Equal("Subminuette", counts.Context.Degree);
        Assert.Equal(0, counts.Context.Origin.BarIndex);
        Assert.Equal(3, counts.Context.End.BarIndex);
        Assert.Equal(counts.Primary.Origin.BarIndex, counts.Context.End.BarIndex);
        Assert.Equal(34.07, counts.Context.NormalizedScore, 2);

        ChartScene hidden = SceneBuilder.Build(counts.Primary, new SceneOptions(false, false, false));
        ChartScene scene = SceneBuilder.Build(
            counts.Primary,
            new SceneOptions(false, false, false, ShowContext: true),
            context: counts.Context,
            counts: counts);
        Assert.Contains(scene.Labels, label => label.Text == Degree.CorrectiveGlyph(counts.Primary.Degree, 1));
        Assert.NotNull(counts.ContextChain);
        Assert.NotEmpty(counts.ContextChain);
        Assert.Equal(counts.Context, counts.ContextChain[^1]);
        for (int i = 1; i < counts.ContextChain.Count; i++)
            Assert.Equal(counts.ContextChain[i - 1].End.BarIndex, counts.ContextChain[i].Origin.BarIndex);
        Assert.Equal(counts.Primary.Origin.BarIndex, counts.ContextChain[^1].End.BarIndex);
        Assert.Contains(scene.Labels, label => label.Text == Degree.CorrectiveGlyph(counts.Context.Degree, 1));
        Assert.Contains(scene.Labels, label => label.Text == Degree.CorrectiveGlyph(counts.Context.Degree, 3));
        Assert.Contains(scene.Labels, label => label.Time == bars[1].TimeUtc);
        Assert.Contains(scene.Labels, label => label.Time == bars[2].TimeUtc);
        Assert.DoesNotContain(hidden.Labels, label => label.Time == bars[1].TimeUtc);
        Assert.DoesNotContain(hidden.Labels, label => label.Time == bars[2].TimeUtc);
        Assert.True(scene.Lines.Count(line => line.Kind == StrokeKind.Impulse) > hidden.Lines.Count(line => line.Kind == StrokeKind.Impulse));

        ChartLine invalidation = Assert.Single(scene.Lines, line => line.Kind == StrokeKind.Invalidation);
        Assert.Equal(counts.Primary.InvalidationPrice, invalidation.Price1);

        var evidence = new SceneOptions(true, true, false, ShowInvalidation: true, ShowTargets: true, ShowContext: true);
        ChartScene withContext = SceneBuilder.Build(counts.Primary, evidence, context: counts.Context, counts: counts);
        ChartScene withoutContext = SceneBuilder.Build(counts.Primary, evidence with { ShowContext = false }, context: counts.Context, counts: counts);
        Assert.Equal(
            withoutContext.Lines.Count(line => line.Kind == StrokeKind.Fibonacci),
            withContext.Lines.Count(line => line.Kind == StrokeKind.Fibonacci));
        Assert.Equal(
            withoutContext.Lines.Count(line => line.Kind == StrokeKind.Channel),
            withContext.Lines.Count(line => line.Kind == StrokeKind.Channel));
        Assert.Equal(
            withoutContext.Lines.Count(line => line.Kind == StrokeKind.Target),
            withContext.Lines.Count(line => line.Kind == StrokeKind.Target));
        ChartLine drawn = Assert.Single(withContext.Lines, line => line.Kind == StrokeKind.Invalidation);
        Assert.Equal(counts.Primary.InvalidationPrice, drawn.Price1);
    }

    [Fact]
    public void Pinned_origin_keeps_the_context_wave()
    {
        Bar[] bars = Points([400, 340, 370, 280, 310, 240, 280, 255, 300]);
        var request = new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute);
        CountSet open = ElliottWaveAnalyzer.Analyze(bars, request);
        Assert.NotNull(open.Primary);
        CountSet pinned = ElliottWaveAnalyzer.Analyze(bars, request with { PinnedOriginUtc = open.Primary.Origin.TimeUtc });

        Assert.NotNull(pinned.Primary);
        Assert.Equal(open.Primary.Family, pinned.Primary.Family);
        Assert.Equal(open.Primary.Origin.BarIndex, pinned.Primary.Origin.BarIndex);
        Assert.Equal(open.Primary.End.BarIndex, pinned.Primary.End.BarIndex);
        Assert.NotNull(pinned.Context);
        Assert.Equal(PatternFamily.Zigzag, pinned.Context.Family);
        Assert.Equal(0, pinned.Context.Origin.BarIndex);
        Assert.Equal(pinned.Primary.Origin.BarIndex, pinned.Context.End.BarIndex);
        Assert.Equal(34.07, pinned.Context.NormalizedScore, 2);
    }

    [Fact]
    public void Context_off_matches_the_primary_scene()
    {
        Bar[] bars = Points([100, 120, 110, 160, 145, 175]);
        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute));
        Assert.NotNull(counts.Primary);

        ChartScene before = SceneBuilder.Build(counts.Primary, new SceneOptions(false, false, true));
        ChartScene hidden = SceneBuilder.Build(
            counts.Primary,
            new SceneOptions(false, false, true, ShowContext: false),
            context: counts.Context,
            counts: counts);

        Assert.Equal(before.Labels.Select(label => label.Text), hidden.Labels.Select(label => label.Text));
        Assert.Equal(before.Lines.Count, hidden.Lines.Count);
    }

    [Fact]
    public void Context_toggle_does_not_rescan()
    {
        var cache = new AnalysisCache();
        cache.OnBarClose(Points([400, 340, 370, 280, 310, 240, 280, 255, 300]), new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute), "TEST", "1m");
        int calls = cache.AnalyzeCalls;
        Pattern? primary = cache.Counts.Primary;
        Pattern? alternate = cache.Counts.Alternate;

        ChartScene shown = cache.Scene(CountSlot.Primary, new SceneOptions(false, false, false, ShowContext: true));
        ChartScene hidden = cache.Scene(CountSlot.Primary, new SceneOptions(false, false, false, ShowContext: false));

        Assert.Equal(calls, cache.AnalyzeCalls);
        Assert.Same(primary, cache.Counts.Primary);
        Assert.Same(alternate, cache.Counts.Alternate);
        Assert.NotEqual(shown.Labels.Count, hidden.Labels.Count);
    }

    [Fact]
    public void Context_chain_covers_history_behind_the_primary()
    {
        var bars = new Bar[2000];
        for (int i = 0; i < bars.Length; i++)
        {
            double price = 100 + Math.Sin(i / 3.0) * 8 + (i % 17) * 0.15;
            bars[i] = Bar.Point(i, price);
        }

        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(14, 1.5, 2000, 5, 3, Degree.Minute));
        Assert.NotNull(counts.Primary);
        Assert.NotNull(counts.ContextChain);
        Assert.True(counts.ContextChain.Count > 1);
        Assert.Equal(counts.Context, counts.ContextChain[^1]);
        Assert.Equal(counts.Primary.Origin.BarIndex, counts.ContextChain[^1].End.BarIndex);
        for (int i = 0; i < counts.ContextChain.Count; i++)
        {
            Pattern link = counts.ContextChain[i];
            Assert.Equal(PatternPhase.Complete, link.Phase);
            int primaryIndex = Array.IndexOf(Degree.SmallestToLargest, counts.Primary.Degree);
            Assert.True(link.Degree == counts.Primary.Degree || (primaryIndex + 1 < Degree.SmallestToLargest.Length && link.Degree == Degree.SmallestToLargest[primaryIndex + 1]));
            if (i > 0)
                Assert.Equal(counts.ContextChain[i - 1].End.BarIndex, link.Origin.BarIndex);
        }

        ChartScene hidden = SceneBuilder.Build(counts.Primary, new SceneOptions(false, false, false, ShowContext: false), context: counts.Context, counts: counts);
        ChartScene shown = SceneBuilder.Build(counts.Primary, new SceneOptions(false, false, false, ShowContext: true), context: counts.Context, counts: counts);
        Assert.True(shown.Labels.Count > hidden.Labels.Count);
        Assert.Equal(counts.Primary.Family, ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(14, 1.5, 2000, 5, 3, Degree.Minute)).Primary!.Family);
        Assert.DoesNotContain(shown.Lines, line => line.Context && line.Kind is StrokeKind.Channel or StrokeKind.Target or StrokeKind.Invalidation or StrokeKind.Fibonacci);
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
