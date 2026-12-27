using Xunit;

namespace ElliottWave.Tests;

public class HoldInvalidationTests
{
    [Fact]
    public void Touched_invalidation_releases_the_hold()
    {
        Bar[] prefix = Points(CleanImpulse);
        Bar[] broken = Points(BrokenWave2);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts);
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", prefix[^1].TimeUtc));
        Assert.NotNull(cache.Counts.Held);

        cache.OnBarClose(broken, Depth1(), "TEST", "1m");

        Assert.Null(cache.Counts.Held);
        Assert.Null(cache.Counts.HeldPattern);
        Assert.True(cache.HoldEnded);
        Assert.Equal("Proposal", HoldLabel.Name(cache.Counts));
        Assert.Contains("The held count ended at", cache.HoldNotice, StringComparison.Ordinal);
        Assert.Contains("99", cache.HoldNotice, StringComparison.Ordinal);
        Assert.NotNull(cache.Counts.Primary);
        Assert.Equal(cache.Counts.Primary, cache.Counts.Shown("Primary"));
        Assert.Contains(cache.Pending, alert => alert.EventType == "InvalidationTouched");
    }

    [Fact]
    public void Touch_while_closed_ends_the_hold_on_reload()
    {
        Bar[] prefix = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts);
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", prefix[^1].TimeUtc));
        string text = cache.HoldText;

        var reloaded = new AnalysisCache();
        reloaded.LoadHoldText(text);
        reloaded.OnBarClose(Points(BrokenWave2), Depth1(), "TEST", "1m");

        Assert.Null(reloaded.Counts.Held);
        Assert.True(reloaded.HoldEnded);
        Assert.Equal("Proposal", HoldLabel.Name(reloaded.Counts));
        Assert.Contains("The held count ended at", reloaded.HoldNotice, StringComparison.Ordinal);
        Assert.Contains("99", reloaded.HoldNotice, StringComparison.Ordinal);
    }

    [Fact]
    public void Phase_change_updates_the_held_invalidation()
    {
        Bar[] prefix = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts);
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", prefix[^1].TimeUtc));
        Assert.NotNull(cache.Counts.HeldPattern);
        double openLevel = cache.Counts.HeldPattern.InvalidationPrice;
        Assert.Equal(120, openLevel);

        cache.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");

        Assert.NotNull(cache.Counts.Held);
        Assert.NotNull(cache.Counts.HeldPattern);
        Assert.Equal(0, cache.Counts.HeldPattern.Origin.BarIndex);
        Assert.Equal(PatternPhase.Complete, cache.Counts.HeldPattern.Phase);
        Assert.Equal(100, cache.Counts.HeldPattern.InvalidationPrice);
        Assert.Contains("Held invalidation moved from 120", cache.HoldNotice, StringComparison.Ordinal);
        Assert.Contains("to 100", cache.HoldNotice, StringComparison.Ordinal);
        Assert.Contains("Complete", cache.HoldNotice, StringComparison.Ordinal);
        Assert.Equal(PatternFamily.DoubleZigzag, cache.Counts.Primary!.Family);
    }

    [Fact]
    public void Alternate_is_not_held_when_the_hold_ends()
    {
        Bar[] prefix = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts);
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", prefix[^1].TimeUtc));

        cache.OnBarClose(Points(BrokenWave2), Depth1(), "TEST", "1m");

        Assert.Null(cache.Counts.Held);
        Assert.Equal("Proposal", HoldLabel.Name(cache.Counts));
        Assert.NotNull(cache.Counts.Primary);
        Assert.Same(cache.Counts.Primary, cache.Counts.Shown("Primary"));
        if (cache.Counts.Alternate is Pattern alternate)
            Assert.NotSame(alternate, cache.Counts.Shown("Primary"));
        Assert.Equal("Proposal", HoldLabel.Name(cache.Counts));

        cache.OnBarClose(Points(BrokenWave2), Depth1(), "TEST", "1m");
        Assert.False(cache.HoldEnded);
        Assert.Null(cache.Counts.Held);
    }

    [Fact]
    public void Later_hold_can_alert_again_at_the_same_price()
    {
        Bar[] prefix = Points(CleanImpulse);
        Bar[] broken = Points(BrokenWave2);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts);
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", prefix[^1].TimeUtc));
        cache.OnBarClose(broken, Depth1(), "TEST", "1m");
        Assert.Contains(cache.Pending, alert => alert.EventType == "InvalidationTouched");

        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(LatticeImpulse(cache.Counts)), "TEST", "1m", prefix[^1].TimeUtc.AddMinutes(1)));
        cache.OnTick(99, "TEST", "1m");
        Assert.Contains(cache.Pending, alert => alert.EventType == "InvalidationTouched");
        Assert.Null(cache.Counts.Held);
    }

    private static readonly double[] CleanImpulse = [100, 120, 110, 160, 145, 175];

    private static readonly double[] HeldImpulse = [100, 120, 110, 160, 145, 175, 168, 182];

    private static readonly double[] BrokenWave2 = [100, 120, 110, 160, 145, 175, 99];

    private static Pattern LatticeImpulse(CountSet counts)
    {
        LatticeMember? member = counts.Members.FirstOrDefault(item =>
            item.Family == PatternFamily.Impulse
            && item.Count.Origin.BarIndex == 0
            && item.Count.End.BarIndex == 5
            && item.Count.Pivots.Count == 6);
        Assert.NotNull(member);
        return member.Count;
    }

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
}
