using Xunit;

namespace ElliottWave.Tests;

/// <summary>
/// H-01 baseline locks. Later held-count pull requests may change a recorded
/// reading only when docs/held-count-plan.md names that reading.
/// </summary>
public class HeldCountLockTests
{
    [Fact]
    public void Proposal_primary_on_clean_impulse_starts_at_bar_two()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(CleanImpulse), Depth1());

        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternFamily.Impulse, counts.Primary.Family);
        Assert.Equal(2, counts.Primary.Origin.BarIndex);
        Assert.Equal(5, counts.Primary.End.BarIndex);
    }

    [Fact]
    public void Held_impulse_fixture_records_both_proposal_readings()
    {
        CountSet prefix = ElliottWaveAnalyzer.Analyze(Points(CleanImpulse), Depth1());
        CountSet series = ElliottWaveAnalyzer.Analyze(Points(HeldImpulse), Depth1());

        Assert.NotNull(prefix.Primary);
        Assert.Equal(PatternFamily.Impulse, prefix.Primary.Family);
        Assert.Equal(2, prefix.Primary.Origin.BarIndex);
        Assert.Equal(5, prefix.Primary.End.BarIndex);

        Assert.NotNull(series.Primary);
        Assert.Equal(PatternFamily.DoubleZigzag, series.Primary.Family);
        Assert.Equal(2, series.Primary.Origin.BarIndex);
        Assert.Equal(7, series.Primary.End.BarIndex);
    }

    [Fact]
    public void Broken_wave2_fixture_records_the_proposal()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(BrokenWave2), Depth1());

        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternFamily.BarrierTriangle, counts.Primary.Family);
        Assert.Equal(1, counts.Primary.Origin.BarIndex);
        Assert.Equal(6, counts.Primary.End.BarIndex);
    }

    [Fact]
    public void Cap_drop_fixture_records_the_swing_cap()
    {
        Bar[] prefix = CapSeries(CapPrefixBars);
        IReadOnlyList<Swing> prefixSwings = ZigZag.Detect(prefix, Atr.Reversal(prefix, 3, 0.05));
        CountSet prefixCounts = ElliottWaveAnalyzer.Analyze(prefix, CapRequest());

        Assert.True(prefixSwings.Count <= ImpulseScanner.DefaultMaxSwings);
        Assert.NotNull(prefixCounts.Primary);
        Assert.Equal(36, prefixCounts.Primary.Origin.BarIndex);
        Assert.DoesNotContain(NestedSearch.SwingCapNotice, prefixCounts.Notice ?? "", StringComparison.Ordinal);

        Bar[] bars = CapSeries(CapDropBars);
        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, Atr.Reversal(bars, 3, 0.05));
        IReadOnlyList<Swing> kept = ElliottWaveAnalyzer.RetainRecent(swings);
        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, CapRequest());

        Assert.True(swings.Count > ImpulseScanner.DefaultMaxSwings);
        Assert.True(prefixCounts.Primary.Origin.BarIndex < kept[0].BarIndex);
        Assert.Contains("Swing cap was hit.", counts.Notice ?? "", StringComparison.Ordinal);
        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternFamily.DoubleZigzag, counts.Primary.Family);
        Assert.Equal(82, counts.Primary.Origin.BarIndex);
        Assert.Equal(109, counts.Primary.End.BarIndex);
    }

    [Fact]
    public void Open_child_fixture_records_the_proposal()
    {
        CountSet cut = ElliottWaveAnalyzer.Analyze(Points(NestedImpulse.Take(OpenChildCutBars).ToArray()), Depth3());
        CountSet full = ElliottWaveAnalyzer.Analyze(Points(NestedImpulse), Depth3());

        Assert.NotNull(cut.Primary);
        Assert.Equal(PatternFamily.DoubleZigzag, cut.Primary.Family);
        Assert.Equal(0, cut.Primary.Origin.BarIndex);
        Assert.Equal(19, cut.Primary.End.BarIndex);
        Assert.Equal(PatternPhase.Complete, cut.Primary.Phase);
        Assert.Equal(PivotStatus.Developing, cut.Primary.Status);
        Assert.Equal(2, cut.Primary.Children.Count);
        Assert.Equal(PivotStatus.Confirmed, cut.Primary.Children[0].Status);
        Assert.Equal(PivotStatus.Developing, cut.Primary.Children[1].Status);

        Assert.NotNull(full.Primary);
        Assert.Equal(PatternFamily.Impulse, full.Primary.Family);
        Assert.Equal(0, full.Primary.Origin.BarIndex);
        Assert.Equal(21, full.Primary.End.BarIndex);
    }

    private const int CapPrefixBars = 64;
    private const int CapDropBars = 110;
    private const int OpenChildCutBars = 20;

    private static readonly double[] CleanImpulse = [100, 120, 110, 160, 145, 175];

    private static readonly double[] HeldImpulse = [100, 120, 110, 160, 145, 175, 168, 182];

    private static readonly double[] BrokenWave2 = [100, 120, 110, 160, 145, 175, 99];

    private static readonly double[] NestedImpulse =
    [
        100, 130, 110, 170, 140, 190,
        170, 180, 150,
        180, 160, 250, 200, 300,
        270, 285, 240,
        280, 250, 360, 310, 400,
    ];

    private static AnalysisRequest Depth1() => new(3, 0.05, 400, 5, 1, Degree.Minute);

    private static AnalysisRequest Depth3() => new(3, 0.05, 400, 5, 3, Degree.Minute);

    private static AnalysisRequest CapRequest() => new(3, 0.05, 5000, 5, 1, Degree.Minute);

    private static Bar[] CapSeries(int count) =>
        Enumerable.Range(0, count)
            .Select(index => Bar.Point(index, 40 + (index * 0.7) + (index % 2 == 0 ? 0 : 5)))
            .ToArray();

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
