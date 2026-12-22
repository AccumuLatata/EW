using Xunit;

namespace ElliottWave.Tests;

public class SelectedSpanTests
{
    [Fact]
    public void Selected_span_ignores_a_later_unrelated_move()
    {
        Bar[] nested = Points(NestedImpulse);
        CountSet expected = ElliottWaveAnalyzer.Analyze(nested, Depth3());
        Assert.NotNull(expected.Primary);
        Assert.Equal(PatternFamily.Impulse, expected.Primary.Family);
        Assert.Equal(0, expected.Primary.Origin.BarIndex);
        Assert.Equal(21, expected.Primary.End.BarIndex);

        double[] extra = [380, 420, 360, 450, 340, 470];
        Bar[] bars = Points([.. NestedImpulse, .. extra]);
        CountSet spanned = ElliottWaveAnalyzer.Analyze(
            bars,
            Depth3() with { SpanStartUtc = bars[0].TimeUtc, SpanEndUtc = bars[21].TimeUtc });
        Assert.NotNull(spanned.Primary);
        Assert.Equal(expected.Primary.Family, spanned.Primary.Family);
        Assert.Equal(expected.Primary.Degree, spanned.Primary.Degree);
        Assert.Equal(expected.Primary.Origin.BarIndex, spanned.Primary.Origin.BarIndex);
        Assert.Equal(expected.Primary.End.BarIndex, spanned.Primary.End.BarIndex);
        Assert.Equal(
            expected.Primary.Pivots.Select(pivot => pivot.BarIndex).ToArray(),
            spanned.Primary.Pivots.Select(pivot => pivot.BarIndex).ToArray());
        Assert.Contains("Span ", spanned.Notice ?? "", StringComparison.Ordinal);
        Assert.Contains(bars[0].TimeUtc.ToString("o"), spanned.Notice ?? "", StringComparison.Ordinal);
        Assert.Contains(bars[21].TimeUtc.ToString("o"), spanned.Notice ?? "", StringComparison.Ordinal);

        CountSet defaults = ElliottWaveAnalyzer.Analyze(nested, Depth3());
        Assert.Equal(expected.Primary.Family, defaults.Primary?.Family);
        Assert.Equal(expected.Primary.Origin.BarIndex, defaults.Primary?.Origin.BarIndex);
        Assert.Equal(expected.Primary.End.BarIndex, defaults.Primary?.End.BarIndex);
        Assert.Equal(expected.Alternate?.Family, defaults.Alternate?.Family);
    }

    private static AnalysisRequest Depth3() => new(3, 0.05, 400, 5, 3, Degree.Minute);

    private static readonly double[] NestedImpulse =
    [
        100, 130, 110, 170, 140, 190, 170, 180, 150, 180, 160, 250, 200, 300, 270, 285, 240, 280, 250, 360, 310, 400,
    ];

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
