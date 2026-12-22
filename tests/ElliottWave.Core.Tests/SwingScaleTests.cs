using Xunit;

namespace ElliottWave.Tests;

public class SwingScaleTests
{
    [Fact]
    public void Second_scale_does_not_change_depth_one()
    {
        AssertPrimary(CleanImpulse, PatternFamily.Impulse, 2, 5);
        AssertPrimary(NestedImpulse, PatternFamily.DoubleZigzag, 0, 21);
        AssertPrimary(DeclineThenCorrection, PatternFamily.BarrierTriangle, 3, 8);
        AssertPrimary(SuffixZigzag, PatternFamily.Impulse, 2, 5);
    }

    [Fact]
    public void Major_swing_is_stable_when_bars_are_appended()
    {
        Bar[] bars = WaveBars(80);
        var request = new AnalysisRequest(3, 0.4, 40, 5, 2, Degree.Minute);
        AnalysisRun before = ElliottWaveAnalyzer.Run(bars, request);
        Assert.NotNull(before.MajorSwings);
        Swing confirmed = before.MajorSwings.First(swing => !swing.IsDeveloping);

        Bar[] appended = bars.Concat(WaveBars(12, start: bars.Length, origin: bars[^1].Close)).ToArray();
        AnalysisRun after = ElliottWaveAnalyzer.Run(appended, request);
        Assert.NotNull(after.MajorSwings);
        Swing kept = Assert.Single(after.MajorSwings, swing => swing.TimeUtc == confirmed.TimeUtc);
        Assert.Equal(confirmed.Price, kept.Price);
        Assert.Equal(confirmed.BarIndex, kept.BarIndex);
    }

    [Fact]
    public void Top_degree_pivots_are_major_swings()
    {
        double[] prices =
        [
            100, 108, 104, 112, 107, 118, 110, 114, 106, 111, 102, 109, 105, 116,
            112, 124, 115, 119, 108, 113, 100, 107, 103, 114, 110, 122, 118, 130,
        ];
        Bar[] bars = prices.Select((price, index) => Bar.Point(index, price)).ToArray();
        var request = new AnalysisRequest(3, 0.4, 400, 5, 2, Degree.Minute);
        AnalysisRun run = ElliottWaveAnalyzer.Run(bars, request);
        Assert.NotNull(run.Counts.Primary);
        Assert.NotNull(run.MajorSwings);
        var majorBars = run.MajorSwings.Select(swing => swing.BarIndex).ToHashSet();
        Assert.Contains(run.Counts.Primary.Origin.BarIndex, majorBars);
        Assert.Contains(run.Counts.Primary.End.BarIndex, majorBars);
        if (run.Counts.Primary.Children.Count == 0)
            Assert.All(run.Counts.Primary.Pivots, pivot => Assert.Contains(pivot.BarIndex, majorBars));
        else
            Assert.All(run.Counts.Primary.Children, child =>
            {
                Assert.Contains(child.Origin.BarIndex, majorBars);
                Assert.Contains(child.End.BarIndex, majorBars);
            });
        Assert.Contains(run.Swings, swing => !majorBars.Contains(swing.BarIndex));
        Assert.NotNull(run.Counts.Alternate);
        Assert.NotEmpty(run.Counts.Alternate.Children);
        Assert.Contains(
            run.Counts.Alternate.Children.SelectMany(child => child.Pivots),
            pivot => !majorBars.Contains(pivot.BarIndex));
        Assert.All(run.Counts.Alternate.Children, child =>
        {
            Assert.Contains(child.Origin.BarIndex, majorBars);
            Assert.Contains(child.End.BarIndex, majorBars);
        });

        CountSet deeper = ElliottWaveAnalyzer.Analyze(bars, request with { Depth = 3 });
        Assert.NotNull(deeper.Primary);
        Assert.NotEmpty(deeper.Primary.Children);
        Assert.DoesNotContain("Showing the depth 1 count.", deeper.Notice ?? "", StringComparison.Ordinal);

        CountSet combination = ElliottWaveAnalyzer.Analyze(
            NestedImpulse.Select((price, index) => Bar.Point(index, price)).ToArray(),
            new AnalysisRequest(3, 0.4, 400, 5, 2, Degree.Minute));
        Assert.NotNull(combination.Primary);
        Assert.NotEmpty(combination.Primary.Children);
        Assert.DoesNotContain("Showing the depth 1 count.", combination.Notice ?? "", StringComparison.Ordinal);
        Assert.Contains(
            combination.Primary.Children.SelectMany(child => child.Pivots),
            pivot => pivot.BarIndex is 3 or 4);
    }

    [Fact]
    public void Major_endpoints_still_assemble_when_the_minor_cap_drops_them()
    {
        Bar[] bars = CoarseMajorBars();
        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 2, Degree.Minute));
        AnalysisRun run = ElliottWaveAnalyzer.Run(bars, new AnalysisRequest(3, 0.05, 400, 5, 2, Degree.Minute));

        Assert.NotNull(counts.Primary);
        Assert.NotEmpty(counts.Primary.Children);
        Assert.DoesNotContain("Showing the depth 1 count.", counts.Notice ?? "", StringComparison.Ordinal);
        Assert.NotNull(run.MajorSwings);
        var majorBars = run.MajorSwings.Select(swing => swing.BarIndex).ToHashSet();
        Assert.Contains(counts.Primary.Origin.BarIndex, majorBars);
        Assert.Contains(counts.Primary.End.BarIndex, majorBars);

        CountSet deeper = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute));
        Assert.NotNull(deeper.Primary);
        Assert.NotEmpty(deeper.Primary.Children);
        Assert.DoesNotContain("Showing the depth 1 count.", deeper.Notice ?? "", StringComparison.Ordinal);
        Assert.Equal(PatternFamily.DoubleZigzag, deeper.Primary.Family);
        Assert.Equal(368, deeper.Primary.Origin.BarIndex);
        Assert.Equal(399, deeper.Primary.End.BarIndex);
    }

    [Fact]
    public void Nested_wave_three_keeps_minor_children()
    {
        double[] spliced = [400, 340, 370, 340, 350, 310, 325, 280, 310, 240, 280, 255, 300];
        Bar[] bars = Points(spliced);
        CountSet shallow = ElliottWaveAnalyzer.Analyze(bars, Depth1());
        Assert.NotNull(shallow.Primary);
        Assert.Equal(PatternFamily.BarrierTriangle, shallow.Primary.Family);
        Assert.Equal(12, shallow.Primary.End.BarIndex);

        CountSet deeper = ElliottWaveAnalyzer.Analyze(bars, Depth1() with { Depth = 2 });
        Assert.NotNull(deeper.Primary);
        Assert.Equal(PatternFamily.TripleZigzag, deeper.Primary.Family);
        Assert.Equal(12, deeper.Primary.End.BarIndex);
        Assert.NotEmpty(deeper.Primary.Children);
    }

    private static void AssertPrimary(double[] prices, PatternFamily family, int origin, int end)
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(prices), Depth1());
        Assert.NotNull(counts.Primary);
        Assert.Equal(family, counts.Primary.Family);
        Assert.Equal(origin, counts.Primary.Origin.BarIndex);
        Assert.Equal(end, counts.Primary.End.BarIndex);
        AnalysisRun run = ElliottWaveAnalyzer.Run(Points(prices), Depth1());
        Assert.True(run.MajorSwings is null || run.MajorSwings.Count == 0);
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

    private static Bar[] CoarseMajorBars()
    {
        var bars = new Bar[400];
        double price = 220;
        DateTime time = new(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc);
        bars[0] = new Bar(0, time, price, price, price, price, 1);
        for (int i = 1; i < bars.Length; i++)
        {
            int phase = (i - 1) % 4;
            price += phase < 3 ? 2 : -0.15;
            if (i % 54 == 0)
                price -= 8.4;
            time = time.AddMinutes(1);
            bars[i] = new Bar(i, time, price, price, price, price, 1);
        }

        return bars;
    }

    private static Bar[] WaveBars(int count, int start = 0, double origin = 100)
    {
        var bars = new Bar[count];
        double price = origin;
        DateTime time = new DateTime(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc).AddMinutes(start);
        for (int i = 0; i < count; i++)
        {
            price += ((start + i) % 8) < 4 ? 3 : -2.5;
            bars[i] = new Bar(start + i, time, price, price + 0.4, price - 0.4, price, 1);
            time = time.AddMinutes(1);
        }

        return bars;
    }
}
