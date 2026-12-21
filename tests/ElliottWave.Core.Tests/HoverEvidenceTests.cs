using Xunit;

namespace ElliottWave.Tests;

public class HoverEvidenceTests
{
    [Fact]
    public void Hover_wave_two_selects_the_wave_two_fib()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(CleanImpulse), Depth1());
        Assert.NotNull(counts.Primary);
        ChartLabel waveTwo = SceneBuilder.Build(counts.Primary, SceneOptions.LabelsOnly).Labels.Single(label => label.Text == "((ii))");
        var hit = new HoverHit(true, 0, waveTwo.Degree, false, waveTwo.BarIndex);
        IReadOnlyList<ChartLine> selected = HoverEvidence.Select(counts.Primary, hit, channelHit: false);
        ChartLine fib = Assert.Single(selected, line => line.Kind == StrokeKind.Fibonacci);
        Assert.Equal("Wave 2 of wave 1 0.382", fib.Label);
    }

    [Fact]
    public void Hover_miss_selects_no_fib()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(CleanImpulse), Depth1());
        Assert.NotNull(counts.Primary);
        Assert.Empty(HoverEvidence.Select(counts.Primary, null, channelHit: false));
    }

    [Fact]
    public void Hover_child_wave_selects_the_child_fib()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(NestedImpulse), Depth3());
        Assert.NotNull(counts.Primary);
        Pattern child = counts.Primary.Children.Single(pattern => pattern.Origin.BarIndex == 0 && pattern.End.BarIndex == 5);
        Assert.Equal(PatternFamily.Zigzag, child.Family);
        Assert.Contains(child.Fibs, fib => fib.Name == "C of A");
        var hit = new HoverHit(true, 0, "Subminuette", false, 5);
        IReadOnlyList<ChartLine> selected = HoverEvidence.Select(counts.Primary, hit, channelHit: false);
        Assert.NotEmpty(selected);
        Assert.All(selected, line => Assert.StartsWith("C of A ", line.Label, StringComparison.Ordinal));
        FibEvidence[] kept = child.Fibs.Where(fib => fib.Name == "C of A").ToArray();
        FibEvidence nearest = kept.MinBy(fib => fib.Deviation)!;
        string[] expected = kept
            .Where(fib => fib.Deviation <= 0.12 || ReferenceEquals(fib, nearest))
            .Select(fib => $"C of A {fib.ExpectedRatio.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)}")
            .ToArray();
        Assert.Equal(expected, selected.Select(line => line.Label).ToArray());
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
