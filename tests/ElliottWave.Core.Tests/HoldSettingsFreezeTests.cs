using Xunit;

namespace ElliottWave.Tests;

public class HoldSettingsFreezeTests
{
    [Fact]
    public void Settings_change_keeps_a_completed_hold()
    {
        Bar[] prefix = Points(CleanImpulse);
        Bar[] series = Points(HeldImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts);
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", prefix[^1].TimeUtc));

        cache.OnBarClose(series, Depth1(), "TEST", "1m");
        AssertCompleted(cache);
        DateTime[] pivots = cache.Counts.Held!.Tree.Pivots.Select(pivot => pivot.TimeUtc).ToArray();
        double[] prices = cache.Counts.Held.Tree.Pivots.Select(pivot => pivot.Price).ToArray();
        string degree = cache.Counts.Held.Degree;
        PatternFamily family = cache.Counts.Held.Family;
        HeldWave[] children = cache.Counts.Held.Tree.Children.ToArray();
        Console.WriteLine(Reading("before", cache));

        cache.OnBarClose(series, Depth1(1.5), "TEST", "1m");
        AssertCompleted(cache);
        Assert.Equal(pivots, cache.Counts.Held!.Tree.Pivots.Select(pivot => pivot.TimeUtc));
        Assert.Equal(prices, cache.Counts.Held.Tree.Pivots.Select(pivot => pivot.Price));
        Assert.Equal(degree, cache.Counts.Held.Degree);
        Assert.Equal(family, cache.Counts.Held.Family);
        Assert.Equal(children.Length, cache.Counts.Held.Tree.Children.Count);
        for (int i = 0; i < children.Length; i++)
            Assert.Equal(children[i].Pivots, cache.Counts.Held.Tree.Children[i].Pivots);
        Assert.NotNull(cache.Counts.Primary);
        Assert.Equal(PatternFamily.Impulse, cache.Counts.Primary.Family);
        Assert.Equal(0, cache.Counts.Primary.Origin.BarIndex);
        Assert.Equal(7, cache.Counts.Primary.End.BarIndex);
        Console.WriteLine(Reading("after-1.5", cache));

        cache.OnBarClose(series, Depth1(), "TEST", "1m");
        AssertCompleted(cache);
        Assert.Equal(pivots, cache.Counts.Held!.Tree.Pivots.Select(pivot => pivot.TimeUtc));
        Assert.Equal(prices, cache.Counts.Held.Tree.Pivots.Select(pivot => pivot.Price));
        Console.WriteLine(Reading("after-0.05", cache));

        cache.OnBarClose(series, new AnalysisRequest(5, 0.05, 400, 5, 1, Degree.Minute), "TEST", "1m");
        AssertCompleted(cache);
        cache.OnBarClose(series, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute), "TEST", "1m");
        AssertCompleted(cache);
        Assert.Equal(children.Length, cache.Counts.Held!.Tree.Children.Count);
        Assert.Equal(3, cache.Counts.Held.SwingAtrLength);
        Assert.Equal(0.05, cache.Counts.Held.SwingAtrMultiple);
        Assert.Equal(1, cache.Counts.Held.SwingDepth);
    }

    [Fact]
    public void Settings_change_keeps_an_open_hold()
    {
        Bar[] bars = Points(OpenHold);
        var cache = new AnalysisCache();
        cache.OnBarClose(bars, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts, end: 4, pivots: 5);
        Assert.Equal(PatternPhase.Wave4, lattice.Phase);
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", bars[^1].TimeUtc));
        DateTime[] pivots = cache.Counts.Held!.Tree.Pivots.Select(pivot => pivot.TimeUtc).ToArray();
        double[] prices = cache.Counts.Held.Tree.Pivots.Select(pivot => pivot.Price).ToArray();
        PatternPhase phase = cache.Counts.Held.Phase;
        double invalidation = cache.Counts.HeldPattern!.InvalidationPrice;

        cache.OnBarClose(bars, Depth1(1.5), "TEST", "1m");

        Assert.NotNull(cache.Counts.Held);
        Assert.NotNull(cache.Counts.HeldPattern);
        Assert.Equal(pivots, cache.Counts.Held.Tree.Pivots.Select(pivot => pivot.TimeUtc));
        Assert.Equal(prices, cache.Counts.Held.Tree.Pivots.Select(pivot => pivot.Price));
        Assert.Equal(phase, cache.Counts.Held.Phase);
        Assert.Equal(invalidation, cache.Counts.HeldPattern.InvalidationPrice);
        Assert.Equal(0, cache.Counts.HeldPattern.Origin.BarIndex);
        Assert.Equal(5, cache.Counts.Held.Tree.Pivots.Count);
        Assert.Equal(cache.Counts.Held.Tree.Children.Count, cache.Counts.HeldPattern.Children.Count);

        Bar[] later = Points(CleanImpulse);
        cache.OnBarClose(later, Depth1(1.5), "TEST", "1m");
        Assert.NotNull(cache.Counts.Held);
        Assert.Equal(6, cache.Counts.Held.Tree.Pivots.Count);
        Assert.Equal(175, cache.Counts.Held.Tree.Pivots[^1].Price);
        Assert.Equal(later[5].TimeUtc, cache.Counts.Held.Tree.Pivots[^1].TimeUtc);
        Assert.Equal(0.05, cache.Counts.Held.SwingAtrMultiple);
    }

    [Fact]
    public void Hold_text_round_trips_swing_settings()
    {
        Bar[] bars = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(bars, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts);
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", bars[^1].TimeUtc));

        Assert.True(HeldCount.TryParse(cache.HoldText, out HeldCount? parsed));
        Assert.NotNull(parsed);
        Assert.True(parsed.HasSwingSettings);
        Assert.Equal(3, parsed.SwingAtrLength);
        Assert.Equal(0.05, parsed.SwingAtrMultiple);
        Assert.Equal(1, parsed.SwingDepth);
        Assert.Contains("swing 3 ", cache.HoldText, StringComparison.Ordinal);
        Assert.Equal(HeldCount.CurrentVersion, parsed.Version);
        Assert.Equal(cache.Counts.Held!.Tree.Pivots, parsed.Tree.Pivots);
    }

    [Fact]
    public void Legacy_hold_text_keeps_pivots_on_load()
    {
        Bar[] prefix = Points(CleanImpulse);
        Bar[] series = Points(HeldImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts);
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", prefix[^1].TimeUtc));
        cache.OnBarClose(series, Depth1(), "TEST", "1m");
        AssertCompleted(cache);

        string legacy = string.Join('\n', cache.HoldText.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Split('\n')
            .Where(line => !line.StartsWith("swing ", StringComparison.Ordinal)));
        Assert.True(HeldCount.TryParse(legacy, out HeldCount? parsed));
        Assert.NotNull(parsed);
        Assert.False(parsed.HasSwingSettings);
        DateTime[] pivots = parsed.Tree.Pivots.Select(pivot => pivot.TimeUtc).ToArray();
        double[] prices = parsed.Tree.Pivots.Select(pivot => pivot.Price).ToArray();

        var restored = new AnalysisCache();
        restored.LoadHoldText(legacy);
        restored.OnBarClose(series, Depth1(1.5), "TEST", "1m");

        AssertCompleted(restored);
        Assert.Equal(pivots, restored.Counts.Held!.Tree.Pivots.Select(pivot => pivot.TimeUtc));
        Assert.Equal(prices, restored.Counts.Held.Tree.Pivots.Select(pivot => pivot.Price));
        Assert.True(restored.Counts.Held.HasSwingSettings);
        Assert.Equal(3, restored.Counts.Held.SwingAtrLength);
        Assert.Equal(1.5, restored.Counts.Held.SwingAtrMultiple);
        Assert.Equal(1, restored.Counts.Held.SwingDepth);
        Assert.Contains("swing 3 ", restored.HoldText, StringComparison.Ordinal);
    }

    private static void AssertCompleted(AnalysisCache cache)
    {
        Assert.NotNull(cache.Counts.Held);
        Assert.NotNull(cache.Counts.HeldPattern);
        Assert.Equal("Held, complete", HoldLabel.Name(cache.Counts));
        Assert.Equal(PatternFamily.Impulse, cache.Counts.HeldPattern.Family);
        Assert.Equal(PatternPhase.Complete, cache.Counts.HeldPattern.Phase);
        Assert.Equal(0, cache.Counts.HeldPattern.Origin.BarIndex);
        Assert.Equal(5, cache.Counts.HeldPattern.End.BarIndex);
        Assert.Equal(175, cache.Counts.HeldPattern.End.Price);
        Assert.Equal(100, cache.Counts.HeldPattern.InvalidationPrice);
        Assert.Equal(6, cache.Counts.Held.Tree.Pivots.Count);
    }

    private static string Reading(string label, AnalysisCache cache) =>
        $"{label}: end {cache.Counts.HeldPattern!.End.BarIndex} price {cache.Counts.HeldPattern.End.Price} phase {cache.Counts.HeldPattern.Phase} invalidation {cache.Counts.HeldPattern.InvalidationPrice} label {HoldLabel.Name(cache.Counts)} primary {cache.Counts.Primary?.Family} {cache.Counts.Primary?.Origin.BarIndex}-{cache.Counts.Primary?.End.BarIndex}";

    private static readonly double[] CleanImpulse = [100, 120, 110, 160, 145, 175];

    private static readonly double[] HeldImpulse = [100, 120, 110, 160, 145, 175, 168, 182];

    private static readonly double[] OpenHold = [100, 120, 110, 160, 145];

    private static Pattern LatticeImpulse(CountSet counts, int end = 5, int pivots = 6)
    {
        LatticeMember? member = counts.Members.FirstOrDefault(item =>
            item.Family == PatternFamily.Impulse
            && item.Count.Origin.BarIndex == 0
            && item.Count.End.BarIndex == end
            && item.Count.Pivots.Count == pivots);
        Assert.NotNull(member);
        return member.Count;
    }

    private static AnalysisRequest Depth1(double atrMultiple = 0.05) => new(3, atrMultiple, 400, 5, 1, Degree.Minute);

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
