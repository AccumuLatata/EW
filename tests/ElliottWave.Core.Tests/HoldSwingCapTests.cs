using Xunit;

namespace ElliottWave.Tests;

public class HoldSwingCapTests
{
    [Fact]
    public void Held_origin_survives_the_swing_cap()
    {
        Bar[] lockedPrefix = CapSeries(CapPrefixBars);
        CountSet locked = ElliottWaveAnalyzer.Analyze(lockedPrefix, CapRequest());
        Assert.NotNull(locked.Primary);
        Assert.Equal(PatternFamily.DoubleZigzag, locked.Primary.Family);
        Assert.Equal(36, locked.Primary.Origin.BarIndex);
        Assert.False(double.IsFinite(locked.Primary.InvalidationPrice));

        Bar[] prefix = CapSeries(HoldPrefixBars);
        Bar[] bars = CapSeries(CapDropBars);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, CapRequest(), "TEST", "1m");

        Pattern zigzag = cache.Counts.Members.Select(member => member.Count).First(count =>
            count.Family == PatternFamily.Zigzag
            && count.Origin.BarIndex == 36
            && double.IsFinite(count.InvalidationPrice));
        DateTime origin = zigzag.Origin.TimeUtc;
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(zigzag), "TEST", "1m", prefix[^1].TimeUtc));
        Assert.NotNull(cache.Counts.Held);
        string heldId = cache.Counts.Held.Id;

        cache.OnBarClose(bars, CapRequest(), "TEST", "1m");

        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, Atr.Reversal(bars, 3, 0.05));
        IReadOnlyList<Swing> kept = ElliottWaveAnalyzer.RetainRecent(swings);
        Assert.True(swings.Count > ImpulseScanner.DefaultMaxSwings);
        Assert.Equal(64, ImpulseScanner.DefaultMaxSwings);
        Assert.True(cache.Counts.HeldPattern!.Origin.BarIndex < kept[0].BarIndex);
        Assert.NotNull(cache.Counts.Held);
        Assert.Equal(heldId, cache.Counts.Held.Id);
        Assert.Equal(origin, cache.Counts.Held.Tree.Pivots[0].TimeUtc);
        Assert.NotNull(cache.Counts.HeldPattern);
        Assert.Equal(PatternFamily.Zigzag, cache.Counts.HeldPattern.Family);
        Assert.Equal(36, cache.Counts.HeldPattern.Origin.BarIndex);
        Assert.Equal(origin, cache.Counts.HeldPattern.Origin.TimeUtc);
        Assert.False(cache.HoldEnded);
        Assert.Contains("Swing cap was hit.", cache.Counts.Notice ?? "", StringComparison.Ordinal);
        Assert.NotNull(cache.Counts.Primary);
        Assert.Equal(PatternFamily.DoubleZigzag, cache.Counts.Primary.Family);
        Assert.Equal(82, cache.Counts.Primary.Origin.BarIndex);
        Assert.Equal(109, cache.Counts.Primary.End.BarIndex);
        Assert.Same(cache.Counts.HeldPattern, cache.Counts.Shown("Primary"));
    }

    [Fact]
    public void Missing_pivot_bar_marks_the_hold_for_review()
    {
        Bar[] bars = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(bars, Depth1(), "TEST", "1m");
        Assert.True(cache.TryHoldShown("Primary", "TEST", "1m", bars[^1].TimeUtc));
        DateTime[] times = cache.Counts.Held!.Tree.Pivots.Select(pivot => pivot.TimeUtc).ToArray();
        DateTime origin = cache.Counts.Held.Tree.Pivots[0].TimeUtc;

        Bar[] shorter = bars.Where(bar => bar.TimeUtc != origin).ToArray();
        cache.OnBarClose(shorter, Depth1(), "TEST", "1m");

        Assert.NotNull(cache.Counts.Held);
        Assert.Equal(times, cache.Counts.Held.Tree.Pivots.Select(pivot => pivot.TimeUtc).ToArray());
        Assert.True(cache.Counts.HoldNeedsReview);
        Assert.Equal("Held, needs review", HoldLabel.Name(cache.Counts));
        Assert.Contains("pivot bar is missing", cache.HoldNotice, StringComparison.Ordinal);
        Assert.False(cache.HoldEnded);
        Assert.Null(cache.Counts.HeldPattern);

        cache.OnBarClose([], Depth1(), "TEST", "1m");

        Assert.NotNull(cache.Counts.Held);
        Assert.Equal(times, cache.Counts.Held.Tree.Pivots.Select(pivot => pivot.TimeUtc).ToArray());
        Assert.True(cache.Counts.HoldNeedsReview);
        Assert.Equal("Held, needs review", HoldLabel.Name(cache.Counts));
        Assert.Contains("pivot bar is missing", cache.HoldNotice, StringComparison.Ordinal);
        Assert.False(cache.HoldEnded);
    }

    [Fact]
    public void Hold_is_dormant_on_another_period()
    {
        Bar[] bars = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(bars, Depth1(), "TEST", "1m");
        Assert.True(cache.TryHoldShown("Primary", "TEST", "1m", bars[^1].TimeUtc));
        string text = cache.HoldText;
        string heldId = cache.Counts.Held!.Id;
        DateTime origin = cache.Counts.Held.Tree.Pivots[0].TimeUtc;

        cache.OnBarClose(bars, Depth1(), "TEST", "5m");

        Assert.Null(cache.Counts.Held);
        Assert.Equal("Proposal", HoldLabel.Name(cache.Counts));
        Assert.Equal(text, cache.HoldText);
        Assert.Equal(heldId, cache.HoldId);
        Assert.False(cache.HoldEnded);
        Assert.NotNull(cache.Counts.Primary);
        Assert.Same(cache.Counts.Primary, cache.Counts.Shown("Primary"));

        cache.OnBarClose(bars, Depth1(), "TEST", "1m");

        Assert.NotNull(cache.Counts.Held);
        Assert.Equal(heldId, cache.Counts.Held.Id);
        Assert.Equal(origin, cache.Counts.Held.Tree.Pivots[0].TimeUtc);
        Assert.Equal(2, cache.Counts.HeldPattern!.Origin.BarIndex);
        Assert.StartsWith("Held", HoldLabel.Name(cache.Counts), StringComparison.Ordinal);
    }

    [Fact]
    public void Proposal_cap_drop_still_reports_the_swing_cap()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(CapSeries(CapDropBars), CapRequest());

        Assert.Null(counts.Held);
        Assert.Contains("Swing cap was hit.", counts.Notice ?? "", StringComparison.Ordinal);
        Assert.Equal(64, ImpulseScanner.DefaultMaxSwings);
    }

    private const int CapPrefixBars = 64;
    private const int HoldPrefixBars = 48;
    private const int CapDropBars = 110;

    private static AnalysisRequest Depth1() => new(3, 0.05, 400, 5, 1, Degree.Minute);

    private static AnalysisRequest CapRequest() => new(3, 0.05, 5000, 5, 1, Degree.Minute);

    private static Bar[] CapSeries(int count) =>
        Enumerable.Range(0, count)
            .Select(index => Bar.Point(index, 40 + (index * 0.7) + (index % 2 == 0 ? 0 : 5)))
            .ToArray();

    private static readonly double[] CleanImpulse = [100, 120, 110, 160, 145, 175];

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
