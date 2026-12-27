using Xunit;

namespace ElliottWave.Tests;

public class HoldOpenEndTests
{
    [Fact]
    public void Held_count_keeps_confirmed_pivots_when_a_bar_closes()
    {
        Bar[] prefix = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts);
        DateTime[] confirmed = lattice.Pivots.Take(lattice.Pivots.Count - 1).Select(pivot => pivot.TimeUtc).ToArray();
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", prefix[^1].TimeUtc));

        cache.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");

        Assert.NotNull(cache.Counts.Held);
        Assert.False(cache.Counts.HoldNeedsReview);
        Assert.Equal(PatternFamily.Impulse, cache.Counts.Held.Family);
        Assert.Equal(0, cache.Counts.HeldPattern!.Origin.BarIndex);
        for (int i = 0; i < confirmed.Length; i++)
        {
            Assert.Equal(confirmed[i], cache.Counts.Held.Tree.Pivots[i].TimeUtc);
            Assert.Equal(lattice.Pivots[i].Price, cache.Counts.Held.Tree.Pivots[i].Price);
            Assert.Equal(lattice.Pivots[i].Kind, cache.Counts.Held.Tree.Pivots[i].Kind);
        }

        Assert.Equal(PatternFamily.DoubleZigzag, cache.Counts.Primary!.Family);
        Assert.Equal("Held, complete", HoldLabel.Name(cache.Counts));
    }

    [Fact]
    public void Failed_extension_marks_the_hold_for_review()
    {
        Bar[] open = Points(LimitedWave5);
        var cache = new AnalysisCache();
        cache.OnBarClose(open, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts);
        Assert.Equal(200, lattice.LimitPrice);
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", open[^1].TimeUtc));
        double validEnd = cache.Counts.Held!.Tree.Pivots[^1].Price;

        cache.OnBarClose(Points(FailedLimit), Depth1(), "TEST", "1m");

        Assert.NotNull(cache.Counts.Held);
        Assert.True(cache.Counts.HoldNeedsReview);
        Assert.Equal("Held, needs review", HoldLabel.Name(cache.Counts));
        Assert.Contains("Wave 3 is never the shortest", cache.HoldNotice, StringComparison.Ordinal);
        Assert.Equal(validEnd, cache.Counts.Held.Tree.Pivots[^1].Price);
        Assert.Equal(open[^1].TimeUtc, cache.Counts.Held.Tree.Pivots[^1].TimeUtc);

        ChartScene scene = cache.Scene("Primary", new SceneOptions(false, false, false, ShowTargets: true, Targets: TargetMode.Selected));
        Assert.DoesNotContain(scene.Lines, line => line.Kind == StrokeKind.Target);
    }

    private static readonly double[] CleanImpulse = [100, 120, 110, 160, 145, 175];

    private static readonly double[] HeldImpulse = [100, 120, 110, 160, 145, 175, 168, 182];

    private static readonly double[] LimitedWave5 = [100, 150, 120, 165, 155, 180];

    private static readonly double[] FailedLimit = [100, 150, 120, 165, 155, 180, 205];

    private static Pattern LatticeImpulse(CountSet counts)
    {
        LatticeMember? member = counts.Members.FirstOrDefault(item =>
            item.Family == PatternFamily.Impulse
            && item.Count.Origin.BarIndex == 0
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
