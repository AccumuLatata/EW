using Xunit;

namespace ElliottWave.Tests;

public class HoldCompleteTests
{
    [Fact]
    public void Completed_hold_stays_complete_after_later_bars()
    {
        Bar[] prefix = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts);
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", prefix[^1].TimeUtc));

        cache.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");

        Assert.NotNull(cache.Counts.Held);
        Assert.NotNull(cache.Counts.HeldPattern);
        Assert.Equal("Held, complete", HoldLabel.Name(cache.Counts));
        Assert.Equal(PatternFamily.Impulse, cache.Counts.HeldPattern.Family);
        Assert.Equal(PatternPhase.Complete, cache.Counts.HeldPattern.Phase);
        Assert.Equal(0, cache.Counts.HeldPattern.Origin.BarIndex);
        Assert.Equal(5, cache.Counts.HeldPattern.End.BarIndex);
        Assert.Equal(175, cache.Counts.HeldPattern.End.Price);
        Assert.Equal(6, cache.Counts.Held.Tree.Pivots.Count);
        Assert.Equal(PatternFamily.DoubleZigzag, cache.Counts.Primary!.Family);
        Assert.Contains("correction", CountNarrative.NextWaveSentence(cache.Counts.HeldPattern), StringComparison.Ordinal);
        Assert.StartsWith("Next:", CountNarrative.NextWaveSentence(cache.Counts.HeldPattern), StringComparison.Ordinal);
    }

    [Fact]
    public void Next_count_is_not_held_automatically()
    {
        Bar[] prefix = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts);
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", prefix[^1].TimeUtc));
        string heldId = cache.Counts.Held!.Id;

        cache.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");

        Assert.Equal(heldId, cache.Counts.Held!.Id);
        Assert.Equal(PatternFamily.Impulse, cache.Counts.Held.Family);
        Assert.Equal(0, cache.Counts.HeldPattern!.Origin.BarIndex);
        Assert.NotEqual(cache.Counts.Primary!.Family, cache.Counts.Held.Family);
        Assert.False(cache.TryHoldNext("Primary", "TEST", "1m", Points(HeldImpulse)[^1].TimeUtc));
        Assert.Equal(heldId, cache.Counts.Held.Id);
        Assert.Equal(PatternFamily.Impulse, cache.Counts.Held.Family);
    }

    private static readonly double[] CleanImpulse = [100, 120, 110, 160, 145, 175];

    private static readonly double[] HeldImpulse = [100, 120, 110, 160, 145, 175, 168, 182];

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
