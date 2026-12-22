using Xunit;

namespace ElliottWave.Tests;

public class SceneFieldTests
{
    [Fact]
    public void Impulse_lines_carry_the_pattern_degree()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(NestedImpulse), Depth3());
        Assert.NotNull(counts.Primary);
        ChartScene scene = SceneBuilder.Build(counts.Primary, Intraday(), context: counts.Context);
        ChartLine[] impulse = scene.Lines.Where(line => line.Kind == StrokeKind.Impulse).ToArray();
        Assert.NotEmpty(impulse);
        Assert.All(impulse, line => Assert.Contains(line.Degree, new[] { "Minuette", "Subminuette" }));
        Assert.Contains(impulse, line => line.Degree == "Minuette");
        Assert.Contains(impulse, line => line.Degree == "Subminuette");
        Assert.DoesNotContain(scene.Lines, line => line.Context);
        Assert.DoesNotContain(scene.Labels, label => label.Context);
    }

    [Fact]
    public void Context_lines_are_marked()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(DeclineThenCorrection), Depth1());
        Assert.NotNull(counts.Primary);
        Assert.NotNull(counts.Context);
        ChartScene hidden = SceneBuilder.Build(counts.Primary, new SceneOptions(false, false, false, ShowInvalidation: true));
        ChartScene scene = SceneBuilder.Build(
            counts.Primary,
            new SceneOptions(false, false, false, ShowInvalidation: true, ShowContext: true),
            context: counts.Context,
            counts: counts);

        int current = hidden.Lines.Count(line => line.Kind == StrokeKind.Impulse);
        int drawn = scene.Lines.Count(line => line.Kind == StrokeKind.Impulse);
        Assert.True(drawn > current);
        Assert.Equal(drawn - current, scene.Lines.Count(line => line.Kind == StrokeKind.Impulse && line.Context));
        Assert.All(scene.Lines.Where(line => line.Kind == StrokeKind.Impulse && !line.Context), line => Assert.False(line.Context));
        Assert.Contains(scene.Labels, label => label.Context);
        Assert.All(scene.Labels.Where(label => !label.Context), label => Assert.False(label.Context));
        Assert.Contains(scene.Labels, label => !label.Context);
        ChartLine invalidation = Assert.Single(scene.Lines, line => line.Kind == StrokeKind.Invalidation);
        Assert.False(invalidation.Context);
        Assert.Equal(counts.Primary.Degree, invalidation.Degree);
    }

    [Fact]
    public void Child_channel_lines_carry_the_child_degree()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(NestedImpulse), Depth3());
        Assert.NotNull(counts.Primary);
        ChartScene scene = SceneBuilder.Build(counts.Primary, Intraday(), context: counts.Context);
        ChartLine[] channels = scene.Lines.Where(line => line.Kind == StrokeKind.Channel).ToArray();
        Assert.Equal(34, channels.Length);
        Assert.Contains(channels, line => line.Degree == "Minuette");
        Assert.Contains(channels, line => line.Degree == "Subminuette");
    }

    [Fact]
    public void Labels_carry_the_pivot_bar()
    {
        Bar[] bars = Points(NestedImpulse);
        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, Depth3());
        Assert.NotNull(counts.Primary);
        ChartScene scene = SceneBuilder.Build(counts.Primary, Intraday(), context: counts.Context);
        Assert.NotEmpty(scene.Labels);
        foreach (ChartLabel label in scene.Labels)
        {
            Assert.InRange(label.BarIndex, 0, bars.Length - 1);
            Assert.Equal(bars[label.BarIndex].TimeUtc, label.Time);
            Assert.True(label.Price == bars[label.BarIndex].High || label.Price == bars[label.BarIndex].Low);
        }
    }

    private static readonly double[] NestedImpulse =
    [
        100, 130, 110, 170, 140, 190,
        170, 180, 150,
        180, 160, 250, 200, 300,
        270, 285, 240,
        280, 250, 360, 310, 400,
    ];

    private static readonly double[] DeclineThenCorrection = [400, 340, 370, 280, 310, 240, 280, 255, 300];

    private static AnalysisRequest Depth1() => new(3, 0.05, 400, 5, 1, Degree.Minute);

    private static AnalysisRequest Depth3() => new(3, 0.05, 400, 5, 3, Degree.Minute);

    private static SceneOptions Intraday() =>
        new(false, true, false, ShowInvalidation: true, ShowTargets: false, VisibleDegrees: new HashSet<string> { "Subminuette", "Minuette", "Minute" }, ShowContext: true);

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
