using Xunit;

namespace ElliottWave.Tests;

/// <summary>
/// Locks the primary count on the quality fixtures. A later quality pull request
/// may change only the assertion named in the comment on that test.
/// </summary>
public class QualityLockTests
{
    // Q-02 updated the primary family, origin, end, and the alternate family. Q-03 may change the notice only.
    [Fact]
    public void Nested_impulse_primary_is_locked()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(NestedImpulse), Depth3());

        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternFamily.Impulse, counts.Primary.Family);
        Assert.Equal("Minuette", counts.Primary.Degree);
        Assert.Equal(0, counts.Primary.Origin.BarIndex);
        Assert.Equal(21, counts.Primary.End.BarIndex);
        Assert.NotEmpty(counts.Primary.Children);
        Assert.NotNull(counts.Alternate);
        Assert.Equal(PatternFamily.DoubleZigzag, counts.Alternate.Family);
    }

    // Q-02 updated the primary family and the alternate family. The covering impulse scored at least 40.
    [Fact]
    public void Clean_impulse_depth_one_primary_is_locked()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(CleanImpulse), Depth1());

        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternFamily.Impulse, counts.Primary.Family);
        Assert.NotNull(counts.Alternate);
        Assert.Equal(PatternFamily.Zigzag, counts.Alternate.Family);
    }

    // Q-02 may change the family only. The end bar stays the last bar.
    [Fact]
    public void Decline_then_correction_primary_is_locked()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(DeclineThenCorrection), Depth1());

        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternFamily.BarrierTriangle, counts.Primary.Family);
        Assert.Equal(3, counts.Primary.Origin.BarIndex);
        Assert.Equal(8, counts.Primary.End.BarIndex);
    }

    // Q-02 updated the primary family. The covering impulse scored at least 40.
    [Fact]
    public void Suffix_zigzag_primary_is_locked()
    {
        Bar[] bars = Points(SuffixZigzag);
        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, Atr.Reversal(bars, 3, 0.05));
        var found = ImpulseScanner.Find(bars, swings, 5);
        found.AddRange(CorrectiveScanner.Find(bars, swings, 5));
        found.AddRange(TriangleScanner.Find(swings, 5, found));

        Pattern? primary = PatternRank.Choose(found).Primary;

        Assert.NotNull(primary);
        Assert.Equal(PatternFamily.Impulse, primary.Family);
    }

    // No later quality pull request changes this notice.
    [Fact]
    public void Depth_three_fallback_still_labels_the_depth_one_count()
    {
        Bar[] bars = Points(CleanImpulse);
        CountSet shallow = ElliottWaveAnalyzer.Analyze(bars, Depth1());
        CountSet deeper = ElliottWaveAnalyzer.Analyze(bars, Depth1() with { Depth = 3 });

        Assert.NotNull(shallow.Primary);
        Assert.NotNull(deeper.Primary);
        Assert.Equal(shallow.Primary.Family, deeper.Primary.Family);
        Assert.Contains("Nested waves were not found. Showing the depth 1 count.", deeper.Notice ?? "", StringComparison.Ordinal);
        Assert.DoesNotContain("Nested waves were not found", shallow.Notice ?? "", StringComparison.Ordinal);
    }

    // Q-06 updates the miss to 0. The impulse is taken from ImpulseScanner.Find, because the returned count is not that impulse.
    [Fact]
    public void Gap_channel_miss_is_locked()
    {
        Bar[] bars = GapBars(CleanImpulse);
        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, Atr.Reversal(bars, 3, 0.05));
        Pattern? impulse = ImpulseScanner.Find(bars, swings, 5)
            .FirstOrDefault(pattern => pattern.Family == PatternFamily.Impulse && pattern.End.BarIndex == 5);

        Assert.NotNull(impulse);
        ChartScene scene = SceneBuilder.Build(impulse, new SceneOptions(false, true, false));
        ChartLine channel = scene.Lines.Single(line => line.Kind == StrokeKind.Channel && line.Label == "Base channel base");
        Assert.NotNull(channel.Bar1);
        Assert.NotNull(channel.Bar2);
        Bar wave2 = bars[2];
        double fraction = (wave2.Index - channel.Bar1.Value) / (double)(channel.Bar2.Value - channel.Bar1.Value);
        double drawn = channel.Price1 + (fraction * (channel.Price2 - channel.Price1));
        double miss = Math.Abs(drawn - wave2.Low);

        Assert.Equal(0, miss, precision: 2);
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

    private static readonly double[] SuffixZigzag = [90, 120, 100, 150, 125, 175];

    private static AnalysisRequest Depth1() => new(3, 0.05, 400, 5, 1, Degree.Minute);

    private static AnalysisRequest Depth3() => new(3, 0.05, 400, 5, 3, Degree.Minute);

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
