using Xunit;

namespace ElliottWave.Tests;

public class CountFallbackTests
{
    [Fact]
    public void Depth_three_falls_back_to_a_labeled_depth_one_count()
    {
        Bar[] bars = Points([100, 120, 110, 160, 145, 175]);
        var shallowRequest = new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute);
        CountSet shallow = ElliottWaveAnalyzer.Analyze(bars, shallowRequest);
        Assert.NotNull(shallow.Primary);

        CountSet deeper = ElliottWaveAnalyzer.Analyze(bars, shallowRequest with { Depth = 3 });
        Assert.NotNull(deeper.Primary);
        Assert.Equal(shallow.Primary.Family, deeper.Primary.Family);
        Assert.Equal(shallow.Primary.Origin.BarIndex, deeper.Primary.Origin.BarIndex);
        Assert.Equal(shallow.Primary.End.BarIndex, deeper.Primary.End.BarIndex);
        Assert.Equal(shallow.Primary.NormalizedScore, deeper.Primary.NormalizedScore);
        Assert.Empty(deeper.Primary.Children);
        Assert.Contains("Nested waves were not found. Showing the depth 1 count.", deeper.Notice ?? "", StringComparison.Ordinal);
        Assert.DoesNotContain("Nested waves were not found", shallow.Notice ?? "", StringComparison.Ordinal);
    }

    [Fact]
    public void Nested_depth_three_count_is_not_replaced_by_depth_one()
    {
        Bar[] bars = Points(NestedImpulsePrices);
        CountSet deeper = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute));
        Assert.NotNull(deeper.Primary);
        Assert.NotEmpty(deeper.Primary.Children);
        Assert.DoesNotContain("Showing the depth 1 count.", deeper.Notice ?? "", StringComparison.Ordinal);
    }

    [Fact]
    public void Pinned_origin_without_a_nested_count_shows_the_depth_one_count()
    {
        Bar[] bars = Points(NestedImpulsePrices);
        var request = new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute);
        AnalysisRun run = ElliottWaveAnalyzer.Run(bars, request);
        Swing pin = run.Swings.First(swing => swing.BarIndex == 16);
        CountSet pinned = ElliottWaveAnalyzer.Analyze(bars, request with { PinnedOriginUtc = pin.TimeUtc });
        Assert.NotNull(pinned.Primary);
        Assert.Equal(pin.TimeUtc, pinned.Primary.Origin.TimeUtc);
        Assert.Empty(pinned.Primary.Children);
        Assert.Contains("No nested count starts at the pinned origin. Showing the depth 1 count.", pinned.Notice ?? "", StringComparison.Ordinal);
        Assert.Contains("Origin pinned", pinned.Notice ?? "", StringComparison.Ordinal);
    }

    [Fact]
    public void Pin_on_a_bar_that_is_not_a_swing_moves_to_the_nearest_swing()
    {
        Bar[] bars = Points([100, 118, 120, 110, 112, 160, 145, 175]);
        var request = new AnalysisRequest(3, 0.4, 50, 5, 1);
        AnalysisRun run = ElliottWaveAnalyzer.Run(bars, request);
        Bar between = bars.First(bar => run.Swings.All(swing => swing.BarIndex != bar.Index));
        Swing nearest = run.Swings.OrderBy(swing => Math.Abs(swing.BarIndex - between.Index)).ThenBy(swing => swing.BarIndex).First();
        CountSet pinned = ElliottWaveAnalyzer.Analyze(bars, request with { PinnedOriginUtc = between.TimeUtc });
        Assert.NotNull(pinned.Primary);
        Assert.Equal(nearest.TimeUtc, pinned.Primary.Origin.TimeUtc);
        Assert.Contains("Pinned origin moved to the swing", pinned.Notice ?? "", StringComparison.Ordinal);
    }

    [Fact]
    public void Pin_inside_the_last_64_swings_still_counts_when_the_cap_is_hit()
    {
        Bar[] bars = CapSeries();
        var request = new AnalysisRequest(3, 0.05, 5000, 5, 1);
        AnalysisRun run = ElliottWaveAnalyzer.Run(bars, request);
        Assert.True(run.Swings.Count > ImpulseScanner.DefaultMaxSwings);
        Swing pin = run.Swings[run.Swings.Count - ImpulseScanner.DefaultMaxSwings];
        CountSet pinned = ElliottWaveAnalyzer.Analyze(bars, request with { PinnedOriginUtc = pin.TimeUtc });
        Assert.DoesNotContain("outside the last 64 swings", pinned.Notice ?? "", StringComparison.Ordinal);
        if (pinned.Primary is not null)
            Assert.Equal(pin.TimeUtc, pinned.Primary.Origin.TimeUtc);
    }

    [Fact]
    public void Pin_with_more_than_64_swings_after_it_stays_outside_the_cap()
    {
        Bar[] bars = CapSeries();
        var request = new AnalysisRequest(3, 0.05, 5000, 5, 1);
        AnalysisRun run = ElliottWaveAnalyzer.Run(bars, request);
        Assert.True(run.Swings.Count > ImpulseScanner.DefaultMaxSwings);
        Swing pin = run.Swings[0];
        CountSet pinned = ElliottWaveAnalyzer.Analyze(bars, request with { PinnedOriginUtc = pin.TimeUtc });
        Assert.Null(pinned.Primary);
        Assert.Equal("Pinned origin is outside the last 64 swings.", pinned.Notice);
    }

    [Fact]
    public void Count_that_ends_before_the_latest_swing_says_so()
    {
        Bar[] bars = EarlyEndSeries();
        var request = new AnalysisRequest(3, 0.4, 80, 5, 3);
        AnalysisRun run = ElliottWaveAnalyzer.Run(bars, request);
        Assert.NotNull(run.Counts.Primary);
        Assert.NotEqual(run.Swings[^1].BarIndex, run.Counts.Primary.End.BarIndex);
        Assert.Contains("The count ends before the latest swing.", run.Counts.Notice ?? "", StringComparison.Ordinal);
    }

    private static readonly double[] NestedImpulsePrices =
    [
        100, 130, 110, 170, 140, 190,
        170, 180, 150,
        180, 160, 250, 200, 300,
        270, 285, 240,
        280, 250, 360, 310, 400,
    ];

    private static Bar[] Points(double[] prices) =>
        prices.Select((price, index) => Bar.Point(index, price)).ToArray();

    private static Bar[] CapSeries() =>
        Enumerable.Range(0, 90).Select(index => Bar.Point(index, 40 + (index * 0.7) + (index % 2 == 0 ? 0 : 5))).ToArray();

    private static Bar[] EarlyEndSeries()
    {
        const int seed = 47;
        var bars = new Bar[48];
        double price = 100;
        for (int i = 0; i < bars.Length; i++)
        {
            price += Math.Sin((i + seed) * 0.7) * (3 + seed % 5) + ((i * seed) % 7) - 3;
            bars[i] = Bar.Point(i, Math.Max(1, price));
        }

        return bars;
    }
}
