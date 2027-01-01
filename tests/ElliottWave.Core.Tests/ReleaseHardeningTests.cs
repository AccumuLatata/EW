using Xunit;

namespace ElliottWave.Tests;

public class ReleaseHardeningTests
{
    [Fact]
    public void Empty_bars_and_a_flat_window_return_no_count()
    {
        CountSet empty = ElliottWaveAnalyzer.Analyze([], new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute));
        Assert.Null(empty.Primary);

        Bar[] flat = Enumerable.Range(0, 8).Select(index => Bar.Point(index, 100)).ToArray();
        CountSet none = ElliottWaveAnalyzer.Analyze(flat, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute));
        Assert.Null(none.Primary);
    }

    [Fact]
    public void NestedImpulse_depth_3_drawing_counts_stay_inside_the_pine_caps()
    {
        double[] prices =
        [
            100, 130, 110, 170, 140, 190,
            170, 180, 150,
            180, 160, 250, 200, 300,
            270, 285, 240,
            280, 250, 360, 310, 400,
        ];
        Bar[] bars = prices.Select((price, index) => Bar.Point(index, price)).ToArray();
        CountSet nested = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute));
        Assert.NotNull(nested.Primary);
        Assert.Equal(PatternFamily.Impulse, nested.Primary.Family);
        Assert.Equal(0, nested.Primary.Origin.BarIndex);
        Assert.Equal(21, nested.Primary.End.BarIndex);

        ChartScene scene = SceneBuilder.Build(
            nested.Primary,
            new SceneOptions(true, true, false, ShowInvalidation: true, ShowContext: true, Targets: TargetMode.Both),
            latestAtr: 40,
            bars: bars);
        Assert.True(scene.Lines.Count <= 500, "lines " + scene.Lines.Count);
        Assert.True(scene.Labels.Count <= 500, "labels " + scene.Labels.Count);
    }

    [Fact]
    public void Indicator_status_names_the_pine_limits()
    {
        string indicator = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "pine", "ElliottWave.pine")));
        Assert.Contains("No bars in the window.", indicator, StringComparison.Ordinal);
        Assert.Contains("No valid count in this window.", indicator, StringComparison.Ordinal);
        Assert.Contains("Pinned origin admits no valid count.", indicator, StringComparison.Ordinal);
        Assert.Contains("No hover. No pixel cull. Hold text must be pasted. Basic plan is unsupported.", indicator, StringComparison.Ordinal);
        Assert.Contains("str.tostring(shownInvalidation, priceFormat)", indicator, StringComparison.Ordinal);
        Assert.Contains("lines capped", indicator, StringComparison.Ordinal);
        Assert.Contains("labels capped", indicator, StringComparison.Ordinal);
        Assert.Contains("boxes capped", indicator, StringComparison.Ordinal);
    }
}
