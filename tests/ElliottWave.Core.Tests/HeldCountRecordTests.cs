using Xunit;

namespace ElliottWave.Tests;

public class HeldCountRecordTests
{
    [Fact]
    public void Held_count_record_round_trips()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(CleanImpulse), Depth1());
        Assert.NotNull(counts.Primary);
        DateTime holdTime = new(2026, 6, 1, 15, 0, 0, DateTimeKind.Utc);
        HeldCount stored = HeldCount.FromPattern(counts.Primary, "TEST", "1m", holdTime);

        Assert.Equal(HeldCount.CurrentVersion, stored.Version);
        Assert.Equal("TEST", stored.Symbol);
        Assert.Equal("1m", stored.Period);
        Assert.Equal(counts.Primary.Family, stored.Family);
        Assert.Equal(counts.Primary.Degree, stored.Degree);
        Assert.Equal(counts.Primary.Direction, stored.Direction);
        Assert.Equal(counts.Primary.Phase, stored.Phase);
        Assert.Equal(holdTime, stored.HoldTimeUtc);
        Assert.Equal(counts.Primary.Pivots.Count, stored.Tree.Pivots.Count);
        Assert.DoesNotContain("BarIndex", stored.Id, StringComparison.Ordinal);
        for (int i = 0; i < counts.Primary.Pivots.Count; i++)
        {
            Assert.Equal(counts.Primary.Pivots[i].TimeUtc, stored.Tree.Pivots[i].TimeUtc);
            Assert.Equal(counts.Primary.Pivots[i].Kind, stored.Tree.Pivots[i].Kind);
            Assert.Equal(counts.Primary.Pivots[i].Price, stored.Tree.Pivots[i].Price);
        }

        string text = stored.ToText();
        Assert.DoesNotContain("bar ", text, StringComparison.Ordinal);
        Assert.True(HeldCount.TryParse(text, out HeldCount? parsed));
        Assert.NotNull(parsed);
        Assert.Equal(stored.Version, parsed.Version);
        Assert.Equal(stored.Id, parsed.Id);
        Assert.Equal(stored.Symbol, parsed.Symbol);
        Assert.Equal(stored.Period, parsed.Period);
        Assert.Equal(stored.Family, parsed.Family);
        Assert.Equal(stored.Degree, parsed.Degree);
        Assert.Equal(stored.Direction, parsed.Direction);
        Assert.Equal(stored.Phase, parsed.Phase);
        Assert.Equal(stored.HoldTimeUtc, parsed.HoldTimeUtc);
        Assert.Equal(stored.Tree.Pivots, parsed.Tree.Pivots);
        Assert.Equal(stored.Tree.Children.Count, parsed.Tree.Children.Count);

        CountSet nested = ElliottWaveAnalyzer.Analyze(Points(NestedImpulse), Depth3());
        Assert.NotNull(nested.Primary);
        Assert.NotEmpty(nested.Primary.Children);
        HeldCount nestedHold = HeldCount.FromPattern(nested.Primary, "TEST", "30m", holdTime) with { Degree = "Grand Supercycle" };
        nestedHold = nestedHold with { Tree = nestedHold.Tree with { Degree = "Grand Supercycle" } };
        Assert.True(HeldCount.TryParse(nestedHold.ToText(), out HeldCount? nestedParsed));
        Assert.NotNull(nestedParsed);
        Assert.Equal("Grand Supercycle", nestedParsed.Degree);
        Assert.Equal("Grand Supercycle", nestedParsed.Tree.Degree);
        Assert.Equal(nestedHold.Tree.Children.Count, nestedParsed.Tree.Children.Count);
        Assert.Equal(nestedHold.Tree.Children[0].Pivots, nestedParsed.Tree.Children[0].Pivots);
        Assert.Equal(nestedHold.Id, nestedParsed.Id);

        HeldCount later = HeldCountUpdater.Update(parsed, Points(HeldImpulse));
        Assert.Equal(stored.Degree, later.Degree);
        Assert.Equal(stored.Family, later.Family);
        Assert.Equal(stored.Tree.Pivots[0], later.Tree.Pivots[0]);
        for (int i = 0; i < stored.Tree.Pivots.Count - 1; i++)
            Assert.Equal(stored.Tree.Pivots[i], later.Tree.Pivots[i]);
        Assert.False(HeldCount.TryParse("held 1", out _));
    }

    [Fact]
    public void Held_field_does_not_change_the_proposal_primary()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(CleanImpulse), Depth1());
        Assert.NotNull(counts.Primary);
        Assert.Null(counts.Held);

        HeldCount held = HeldCount.FromPattern(counts.Primary, "TEST", "1m", counts.Primary.Origin.TimeUtc);
        CountSet withHold = counts with { Held = held };

        Assert.Same(counts.Primary, withHold.Primary);
        Assert.Equal(counts.Primary.Family, withHold.Primary!.Family);
        Assert.Equal(counts.Primary.Origin.BarIndex, withHold.Primary.Origin.BarIndex);
        Assert.Equal(counts.Primary.End.BarIndex, withHold.Primary.End.BarIndex);
        Assert.Equal(counts.Alternate?.Family, withHold.Alternate?.Family);
        Assert.Same(held, withHold.Held);

        CountSet again = ElliottWaveAnalyzer.Analyze(Points(CleanImpulse), Depth1());
        Assert.Null(again.Held);
        Assert.Equal(PatternFamily.Impulse, again.Primary!.Family);
        Assert.Equal(2, again.Primary.Origin.BarIndex);
        Assert.Equal(5, again.Primary.End.BarIndex);
    }

    private static readonly double[] CleanImpulse = [100, 120, 110, 160, 145, 175];

    private static readonly double[] HeldImpulse = [100, 120, 110, 160, 145, 175, 168, 182];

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
