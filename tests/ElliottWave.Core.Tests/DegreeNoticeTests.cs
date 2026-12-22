using Xunit;

namespace ElliottWave.Tests;

public class DegreeNoticeTests
{
    [Fact]
    public void Anchor_miss_keeps_the_built_degree()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(NestedImpulse), new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute));

        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternFamily.Impulse, counts.Primary.Family);
        Assert.Equal("Minuette", counts.Primary.Degree);
        Assert.Equal(0, counts.Primary.Origin.BarIndex);
        Assert.Equal(21, counts.Primary.End.BarIndex);
        Assert.Equal(
            [0, 5, 8, 13, 16, 21],
            counts.Primary.Pivots.Select(pivot => pivot.BarIndex).ToArray());

        ChartScene scene = SceneBuilder.Build(counts.Primary, new SceneOptions(false, false, true));
        Assert.Contains(scene.Labels, label => label.Text == "(i)");
        Assert.Contains(scene.Labels, label => label.Text == "(v)");
        Assert.DoesNotContain(scene.Labels, label => label.Text == "((i))");

        Assert.Contains("Measured degree Minuette. Requested anchor Minute.", counts.Notice ?? "", StringComparison.Ordinal);
        Assert.Contains(counts.Primary.Degree, counts.Notice ?? "", StringComparison.Ordinal);
        Assert.DoesNotContain("Showing the depth 1 count.", counts.Notice ?? "", StringComparison.Ordinal);
    }

    [Fact]
    public void Nested_impulse_keeps_the_built_degree_notice()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(NestedImpulse), new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute));

        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternFamily.Impulse, counts.Primary.Family);
        Assert.Equal(0, counts.Primary.Origin.BarIndex);
        Assert.Equal(21, counts.Primary.End.BarIndex);
        Assert.NotEqual(Degree.Minute, counts.Primary.Degree);
        Assert.Contains("Measured degree Minuette. Requested anchor Minute.", counts.Notice ?? "", StringComparison.Ordinal);
        Assert.Contains(counts.Primary.Degree, counts.Notice ?? "", StringComparison.Ordinal);
    }

    [Fact]
    public void Anchor_hit_has_no_degree_notice()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(MinuteImpulse), new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute));

        Assert.NotNull(counts.Primary);
        Assert.Equal(Degree.Minute, counts.Primary.Degree);
        Assert.DoesNotContain("Measured degree", counts.Notice ?? "", StringComparison.Ordinal);
    }

    private static readonly double[] NestedImpulse =
    [
        100, 130, 110, 170, 140, 190,
        170, 180, 150,
        180, 160, 250, 200, 300,
        270, 285, 240,
        280, 250, 360, 310, 400,
    ];

    private static readonly double[] MinuteImpulse = [100, 280, 200, 520, 400, 700];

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
