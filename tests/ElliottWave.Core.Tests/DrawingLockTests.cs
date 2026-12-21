using Xunit;

namespace ElliottWave.Tests;

/// <summary>
/// Locks the current scene geometry. A later drawing pull request may change
/// only the assertion named in the comment on that test. This plan names none.
/// </summary>
public class DrawingLockTests
{
    // No later drawing pull request may change these counts.
    [Fact]
    public void Nested_impulse_scene_is_locked()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(NestedImpulse), Depth3());

        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternFamily.DoubleZigzag, counts.Primary.Family);
        Assert.Equal("Minuette", counts.Primary.Degree);
        Assert.Equal(0, counts.Primary.Origin.BarIndex);
        Assert.Equal(21, counts.Primary.End.BarIndex);

        ChartScene scene = SceneBuilder.Build(counts.Primary, Intraday(), context: counts.Context);
        Assert.Equal(13, scene.Lines.Count(line => line.Kind == StrokeKind.Impulse));
        Assert.Equal(4, scene.Lines.Count(line => line.Kind == StrokeKind.Channel));
        Assert.Equal(9, scene.Labels.Count);
        Assert.DoesNotContain(scene.Lines, line => line.Kind == StrokeKind.Invalidation);
        Assert.Equal(
            [
                "Impulse 0-3 100-170",
                "Impulse 3-4 170-140",
                "Impulse 4-5 140-190",
                "Impulse 5-8 190-150",
                "Impulse 8-13 150-300",
                "Impulse 13-16 300-240",
                "Impulse 16-21 240-400",
                "Channel 0-5 100-150",
                "Channel 3-5 170-190",
                "Channel 8-21 150-296.25",
                "Channel 13-21 300-390",
                "Impulse 0-3 100-170",
                "Impulse 3-4 170-140",
                "Impulse 4-5 140-190",
                "Impulse 8-13 150-300",
                "Impulse 13-16 300-240",
                "Impulse 16-21 240-400",
            ],
            scene.Lines.Select(LineKey).ToArray());
    }

    // No later drawing pull request may change these stacks.
    [Fact]
    public void Nested_impulse_label_stacks_are_locked()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(NestedImpulse), Depth3());
        Assert.NotNull(counts.Primary);
        ChartScene scene = SceneBuilder.Build(counts.Primary, Intraday(), context: counts.Context);
        Assert.Equal(
            [
                "14:05 190 (w) Minuette 0",
                "14:08 150 (x) Minuette 0",
                "14:21 400 (y) Minuette 0",
                "14:03 170 a Subminuette 0",
                "14:04 140 b Subminuette 0",
                "14:05 190 c Subminuette 1",
                "14:13 300 a Subminuette 0",
                "14:16 240 b Subminuette 0",
                "14:21 400 c Subminuette 1",
            ],
            scene.Labels.Select(label => $"{label.Time:HH:mm} {label.Price:0.##} {label.Text} {label.Degree} {label.Stack}").ToArray());

        IGrouping<(DateTime Time, double Price), ChartLabel>[] shared = scene.Labels
            .GroupBy(label => (label.Time, label.Price))
            .Where(group => group.Select(label => label.Degree).Distinct().Count() > 1)
            .ToArray();
        Assert.Equal(2, shared.Length);
        foreach (IGrouping<(DateTime Time, double Price), ChartLabel> group in shared)
        {
            ChartLabel parent = Assert.Single(group, label => label.Degree == "Minuette");
            ChartLabel child = Assert.Single(group, label => label.Degree == "Subminuette");
            Assert.Equal(0, parent.Stack);
            Assert.Equal(1, child.Stack);
        }

        Assert.Contains(scene.Labels, label => label.Text == "(w)" && label.Degree == "Minuette" && label.Stack == 0);
        Assert.Contains(scene.Labels, label => label.Text == "(y)" && label.Degree == "Minuette" && label.Stack == 0);
        Assert.Equal(2, scene.Labels.Count(label => label.Text == "c" && label.Degree == "Subminuette" && label.Stack == 1));
    }

    // No later drawing pull request may change these glyph strings.
    [Fact]
    public void Clean_impulse_glyphs_are_locked()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(CleanImpulse), Depth1());
        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternFamily.Impulse, counts.Primary.Family);
        Assert.Equal(2, counts.Primary.Origin.BarIndex);
        Assert.Equal(5, counts.Primary.End.BarIndex);

        ChartScene scene = SceneBuilder.Build(counts.Primary, SceneOptions.LabelsOnly);
        Assert.Equal(["((i))", "((ii))", "((iii))"], scene.Labels.Select(label => label.Text).ToArray());
    }

    // No later drawing pull request may change this channel geometry.
    [Fact]
    public void Gap_channel_geometry_is_locked()
    {
        Bar[] bars = GapBars([100, 120, 110, 160, 145, 175]);
        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, Atr.Reversal(bars, 3, 0.05));
        Pattern? impulse = ImpulseScanner.Find(bars, swings, 5)
            .FirstOrDefault(pattern => pattern.Family == PatternFamily.Impulse && pattern.End.BarIndex == 5);

        Assert.NotNull(impulse);
        Assert.Equal(2, impulse.Pivots[2].BarIndex);
        ChartScene scene = SceneBuilder.Build(impulse, new SceneOptions(false, true, false));
        ChartLine channel = scene.Lines.Single(line => line.Kind == StrokeKind.Channel && line.Label == "Base channel base");
        Assert.Equal(impulse.Pivots[0].BarIndex, channel.Bar1);
        Assert.Equal(impulse.Pivots[5].BarIndex, channel.Bar2);

        Bar wave2 = bars[impulse.Pivots[2].BarIndex];
        double fraction = (wave2.Index - channel.Bar1!.Value) / (double)(channel.Bar2!.Value - channel.Bar1.Value);
        double drawn = channel.Price1 + (fraction * (channel.Price2 - channel.Price1));
        double epsilon = Math.Max(1e-8, Math.Abs(wave2.Low) * 1e-9);
        Assert.True(Math.Abs(drawn - wave2.Low) <= epsilon);
    }

    // No later drawing pull request may change the context family, bars, or the evidence counts.
    [Fact]
    public void Context_scene_is_locked()
    {
        Bar[] bars = Points(DeclineThenCorrection);
        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, Depth1());
        Assert.NotNull(counts.Primary);
        Assert.NotNull(counts.Context);
        Assert.Equal(PatternFamily.Zigzag, counts.Context.Family);
        Assert.Equal(0, counts.Context.Origin.BarIndex);
        Assert.Equal(3, counts.Context.End.BarIndex);

        var hidden = new SceneOptions(true, true, false, ShowInvalidation: true, ShowTargets: true, ShowContext: false);
        var shown = hidden with { ShowContext = true };
        ChartScene without = SceneBuilder.Build(counts.Primary, hidden, context: counts.Context);
        ChartScene with = SceneBuilder.Build(counts.Primary, shown, context: counts.Context);

        Assert.Equal(5, without.Lines.Count(line => line.Kind == StrokeKind.Impulse));
        Assert.Equal(8, with.Lines.Count(line => line.Kind == StrokeKind.Impulse));
        Assert.Equal(2, without.Lines.Count(line => line.Kind == StrokeKind.Fibonacci));
        Assert.Equal(2, with.Lines.Count(line => line.Kind == StrokeKind.Fibonacci));
        Assert.Equal(2, without.Lines.Count(line => line.Kind == StrokeKind.Channel));
        Assert.Equal(2, with.Lines.Count(line => line.Kind == StrokeKind.Channel));
        Assert.DoesNotContain(without.Lines, line => line.Kind == StrokeKind.Target);
        Assert.DoesNotContain(with.Lines, line => line.Kind == StrokeKind.Target);
        ChartLine hiddenInvalidation = Assert.Single(without.Lines, line => line.Kind == StrokeKind.Invalidation);
        ChartLine invalidation = Assert.Single(with.Lines, line => line.Kind == StrokeKind.Invalidation);
        Assert.Equal(262.5, hiddenInvalidation.Price1);
        Assert.Equal(262.5, invalidation.Price1);
        Assert.Equal(counts.Primary.InvalidationPrice, invalidation.Price1);
    }

    // No later drawing pull request may change these fib labels.
    [Fact]
    public void Fib_lines_carry_ratio_text()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(CleanImpulse), Depth1());
        Assert.NotNull(counts.Primary);
        ChartScene scene = SceneBuilder.Build(counts.Primary, new SceneOptions(true, false, false));
        string[] labels = scene.Lines.Where(line => line.Kind == StrokeKind.Fibonacci).Select(line => line.Label).ToArray();
        Assert.Equal(2, labels.Length);
        Assert.All(labels, label => Assert.False(string.IsNullOrEmpty(label)));
        Assert.Contains("Wave 2 of wave 1 0.382", labels);
        Assert.Contains("Wave 3 extension of wave 1 0.618", labels);
    }

    // No later drawing pull request may change this invalidation price.
    [Fact]
    public void Decline_invalidation_is_locked()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(DeclineThenCorrection), Depth1());
        Assert.NotNull(counts.Primary);
        ChartScene scene = SceneBuilder.Build(counts.Primary, new SceneOptions(false, false, false, ShowInvalidation: true));
        ChartLine invalidation = Assert.Single(scene.Lines, line => line.Kind == StrokeKind.Invalidation);
        Assert.Equal(262.5, invalidation.Price1);
    }

    private static readonly double[] NestedImpulse =
    [
        100, 130, 110, 170, 140, 190,
        170, 180, 150,
        180, 160, 250, 200, 300,
        270, 285, 240,
        280, 250, 360, 310, 400,
    ];

    private static readonly double[] CleanImpulse = [100, 120, 110, 160, 145, 175];

    private static readonly double[] DeclineThenCorrection = [400, 340, 370, 280, 310, 240, 280, 255, 300];

    private static AnalysisRequest Depth1() => new(3, 0.05, 400, 5, 1, Degree.Minute);

    private static AnalysisRequest Depth3() => new(3, 0.05, 400, 5, 3, Degree.Minute);

    private static SceneOptions Intraday() =>
        new(false, true, false, ShowInvalidation: true, ShowTargets: false, VisibleDegrees: new HashSet<string> { "Subminuette", "Minuette", "Minute" }, ShowContext: true);

    private static string LineKey(ChartLine line) =>
        $"{line.Kind} {line.Bar1}-{line.Bar2} {line.Price1:0.##}-{line.Price2:0.##}";

    private static Bar[] Points(double[] prices) => GapBars(prices, gapAfter: -1);

    private static Bar[] GapBars(double[] prices, int gapAfter = 2)
    {
        var bars = new Bar[prices.Length];
        DateTime time = new(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc);
        for (int i = 0; i < prices.Length; i++)
        {
            if (gapAfter >= 0 && i == gapAfter + 1)
                time = bars[gapAfter].TimeUtc.AddDays(2);
            bars[i] = new Bar(i, time, prices[i], prices[i], prices[i], prices[i], 1);
            time = time.AddMinutes(1);
        }

        return bars;
    }
}
