using Xunit;

namespace ElliottWave.Tests;

public class HoldChangeLogTests
{
    [Fact]
    public void Invalidation_writes_one_change_log_event()
    {
        Bar[] prefix = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts);
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", prefix[^1].TimeUtc));
        Assert.Equal(ChangeLog.Hold, cache.Events[^1].Action);

        cache.OnBarClose(Points(BrokenWave2), Depth1(), "TEST", "1m");
        Assert.True(cache.HoldEnded);
        Assert.Equal(1, cache.Events.Count(item => item.Action == ChangeLog.Invalidated));
        ChangeEvent invalidated = cache.Events.Single(item => item.Action == ChangeLog.Invalidated);
        Assert.Equal(Points(BrokenWave2)[^1].TimeUtc, invalidated.BarTimeUtc);
        Assert.Contains("99", invalidated.Detail, StringComparison.Ordinal);

        cache.OnBarClose(Points(BrokenWave2), Depth1(), "TEST", "1m");
        Assert.Equal(1, cache.Events.Count(item => item.Action == ChangeLog.Invalidated));
    }

    [Fact]
    public void Display_toggle_writes_no_change_log_event()
    {
        Bar[] prefix = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts);
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", prefix[^1].TimeUtc));
        int before = cache.Events.Count;
        int calls = cache.AnalyzeCalls;

        cache.Scene("Primary", SceneOptions.LabelsOnly);
        cache.Scene("Primary", SceneOptions.LabelsOnly with { ShowFibs = true });
        Assert.Equal(before, cache.Events.Count);
        Assert.Equal(calls, cache.AnalyzeCalls);

        string indicator = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ElliottWave.Quantower", "ElliottWaveIndicator.cs")));
        Assert.Contains("Change log", indicator, StringComparison.Ordinal);
        int display = indicator.IndexOf("string display =", StringComparison.Ordinal);
        int analyzed = indicator.IndexOf("bool analyzed", StringComparison.Ordinal);
        Assert.Contains("ShowFibs", indicator[display..analyzed], StringComparison.Ordinal);
        Assert.DoesNotContain("RecordFrameOutside", indicator[display..analyzed], StringComparison.Ordinal);
        Assert.DoesNotContain("ChangeLog.", indicator[display..analyzed], StringComparison.Ordinal);
    }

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

    private static readonly double[] CleanImpulse = [100, 120, 110, 160, 145, 175];

    private static readonly double[] BrokenWave2 = [100, 120, 110, 160, 145, 175, 99];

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
