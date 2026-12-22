using Xunit;

namespace ElliottWave.Tests;

public class BiasTests
{
    [Fact]
    public void Bias_off_keeps_the_opposite_count()
    {
        Pattern down = Count(PatternFamily.Impulse, WaveDirection.Bearish, 90, 0, 5);
        Pattern up = Count(PatternFamily.Impulse, WaveDirection.Bullish, 60, 2, 4);
        Pattern higher = Count(PatternFamily.Impulse, WaveDirection.Bullish, 50, 2);
        CountSet off = PatternRank.Choose([down, up], double.NaN, 5);
        CountSet on = PatternRank.Choose([down, up], double.NaN, 5, double.NaN, BiasMode.WithHigherTimeframe, higher);

        Assert.NotNull(off.Primary);
        Assert.NotNull(off.Alternate);
        Assert.NotEqual(Trend.Of(off.Primary), Trend.Of(off.Alternate));
        Assert.Equal(ImpliedTrend.Down, Trend.Of(off.Primary));
        Assert.Equal(ImpliedTrend.Up, Trend.Of(on.Primary));
        Assert.Equal(ImpliedTrend.Down, Trend.Of(on.Alternate));
        Assert.NotNull(on.Alternate);
        Assert.Contains(on.Members, member => Trend.Of(member.Count) == ImpliedTrend.Down);
        Assert.Contains(off.Members, member => Trend.Of(member.Count) == ImpliedTrend.Up);
    }

    [Fact]
    public void Bias_on_swaps_the_primary_when_both_directions_exist()
    {
        Pattern down = Count(PatternFamily.Impulse, WaveDirection.Bearish, 90, 0, 5);
        Pattern up = Count(PatternFamily.Impulse, WaveDirection.Bullish, 60, 2, 4);
        Pattern higher = Count(PatternFamily.Impulse, WaveDirection.Bullish, 40, 2);
        CountSet off = PatternRank.Choose([down, up], double.NaN, 5);
        CountSet on = PatternRank.Choose([down, up], double.NaN, 5, double.NaN, BiasMode.WithHigherTimeframe, higher);
        Assert.Equal(WaveDirection.Bearish, off.Primary!.Direction);
        Assert.Equal(WaveDirection.Bullish, on.Primary!.Direction);
        Assert.Equal(WaveDirection.Bearish, on.Alternate!.Direction);
    }

    [Fact]
    public void Neutral_is_primary_only_when_no_direction_exists()
    {
        Pattern neutral = Count(PatternFamily.ContractingTriangle, WaveDirection.Bullish, 100, 0, 5);
        Pattern down = Count(PatternFamily.Impulse, WaveDirection.Bearish, 40, 1, 4);
        Pattern higher = Count(PatternFamily.Impulse, WaveDirection.Bullish, 10, 2);
        CountSet on = PatternRank.Choose([neutral, down], double.NaN, 5, double.NaN, BiasMode.WithHigherTimeframe, higher);
        Assert.Equal(ImpliedTrend.Down, Trend.Of(on.Primary));
        Assert.Equal(PatternFamily.Impulse, on.Primary!.Family);
    }

    [Fact]
    public void Diagonal_implies_its_own_direction()
    {
        Pattern bullContracting = Count(PatternFamily.ContractingDiagonal, WaveDirection.Bullish, 70, 0);
        Pattern bearContracting = Count(PatternFamily.ContractingDiagonal, WaveDirection.Bearish, 70, 0);
        Pattern bullExpanding = Count(PatternFamily.ExpandingDiagonal, WaveDirection.Bullish, 70, 0);
        Pattern bearExpanding = Count(PatternFamily.ExpandingDiagonal, WaveDirection.Bearish, 70, 0);

        Assert.Equal(ImpliedTrend.Up, Trend.Of(bullContracting));
        Assert.Equal(ImpliedTrend.Down, Trend.Of(bearContracting));
        Assert.Equal(ImpliedTrend.Up, Trend.Of(bullExpanding));
        Assert.Equal(ImpliedTrend.Down, Trend.Of(bearExpanding));
        Assert.Equal(ImpliedTrend.Neutral, Trend.Of(Count(PatternFamily.ContractingTriangle, WaveDirection.Bullish, 70, 0)));
        Assert.Equal(ImpliedTrend.Neutral, Trend.Of(Count(PatternFamily.DoubleThree, WaveDirection.Bullish, 70, 0)));
    }

    [Fact]
    public void Downward_double_zigzag_implies_up()
    {
        Pattern sharp = Count(PatternFamily.DoubleZigzag, WaveDirection.Bearish, 70, 0);
        Assert.Equal(ImpliedTrend.Up, Trend.Of(sharp));
    }

    [Fact]
    public void Higher_timeframe_does_not_inherit_the_chart_pin()
    {
        Bar[] bars = [Bar.Point(0, 100), Bar.Point(1, 120), Bar.Point(2, 110), Bar.Point(3, 160), Bar.Point(4, 145), Bar.Point(5, 175)];
        var request = new AnalysisRequest(3, 0.4, 50, 5, 1)
        {
            Bias = BiasMode.WithHigherTimeframe,
            HigherTimeframeBars = bars,
            PinnedOriginUtc = DateTime.UnixEpoch.AddYears(9),
            ForcedPivotUtc = [DateTime.UnixEpoch.AddYears(8)],
        };
        CountSet result = ElliottWaveAnalyzer.Analyze(bars, request);
        Assert.DoesNotContain("higher timeframe missing", result.Notice ?? "", StringComparison.Ordinal);
    }

    [Fact]
    public void Downward_zigzag_keeps_an_upward_implied_trend()
    {
        Pattern zigzag = Count(PatternFamily.Zigzag, WaveDirection.Bearish, 70, 0);
        Assert.Equal(ImpliedTrend.Up, Trend.Of(zigzag));
        Assert.Equal(WaveDirection.Bearish, zigzag.Direction);
    }

    [Fact]
    public void Higher_timeframe_series_drops_the_forming_bar()
    {
        Bar[] bars = [Bar.Point(0, 100), Bar.Point(1, 110), Bar.Point(2, 90)];
        IReadOnlyList<Bar> closed = Trend.WithoutFormingBar(bars);
        Assert.Equal(2, closed.Count);
        Assert.DoesNotContain(closed, bar => bar.Index == 2);
    }

    [Fact]
    public void Bias_off_matches_the_unbiased_selection()
    {
        Bar[] bars = [Bar.Point(0, 100), Bar.Point(1, 120), Bar.Point(2, 110), Bar.Point(3, 160), Bar.Point(4, 145), Bar.Point(5, 175)];
        var plain = new AnalysisRequest(3, 0.4, 50, 5, 1);
        CountSet off = ElliottWaveAnalyzer.Analyze(bars, plain with { Bias = BiasMode.Off });
        CountSet unbiased = ElliottWaveAnalyzer.Analyze(bars, plain);
        Assert.Equal(unbiased.Primary?.Family, off.Primary?.Family);
        Assert.Equal(unbiased.Primary?.Origin.BarIndex, off.Primary?.Origin.BarIndex);
        Assert.Equal(unbiased.Primary?.NormalizedScore, off.Primary?.NormalizedScore);
        Assert.Equal(unbiased.Alternate?.Family, off.Alternate?.Family);
    }

    private static Pattern Count(PatternFamily family, WaveDirection direction, double score, int origin, int end = 5)
    {
        Swing[] pivots =
        [
            new(0, origin, DateTime.UnixEpoch.AddMinutes(origin), 100, direction == WaveDirection.Bullish ? SwingKind.Low : SwingKind.High, false),
            new(1, end, DateTime.UnixEpoch.AddMinutes(end), 120, direction == WaveDirection.Bullish ? SwingKind.High : SwingKind.Low, false),
        ];
        return new Pattern(
            family,
            direction,
            Degree.Minute,
            pivots,
            [],
            PatternPhase.Complete,
            PivotStatus.Confirmed,
            false,
            score,
            score,
            double.NaN,
            "",
            [new RuleCheck("fixture", true, true, "fixture")],
            [],
            []);
    }
}
