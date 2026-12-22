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
        Pattern child = counts.Primary.Children.Single(pattern => pattern.Origin.BarIndex == 5 && pattern.End.BarIndex == 8);
        Assert.Equal(PatternFamily.Zigzag, child.Family);
        Assert.Contains(child.Fibs, fib => fib.Name == "C of A");
        var hit = new HoverHit(true, 0, "Subminuette", false, 8);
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

    [Fact]
    public void Hover_triple_zigzag_y_selects_y_of_w()
    {
        (int Bar, double Price, SwingKind Kind)[] raw =
        [
            (0, 100, SwingKind.Low),
            (1, 130, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 140, SwingKind.High),
            (4, 115, SwingKind.Low),
            (5, 150, SwingKind.High),
            (6, 130, SwingKind.Low),
            (7, 160, SwingKind.High),
            (8, 145, SwingKind.Low),
            (9, 170, SwingKind.High),
            (10, 155, SwingKind.Low),
            (11, 180, SwingKind.High),
        ];
        Pattern count = CorrectiveScanner.Find(Bars(raw), Swings(raw), 5)
            .First(pattern => pattern.Family == PatternFamily.TripleZigzag && pattern.End.Price == 180);
        Assert.Contains(count.Fibs, fib => fib.Name == "Y of W");

        var yHit = new HoverHit(true, 0, count.Degree, false, count.Pivots[7].BarIndex);
        IReadOnlyList<ChartLine> ySelected = HoverEvidence.Select(count, yHit, channelHit: false);
        Assert.NotEmpty(ySelected);
        Assert.All(ySelected, line => Assert.StartsWith("Y of W ", line.Label, StringComparison.Ordinal));

        var zHit = new HoverHit(true, 0, count.Degree, false, count.Pivots[11].BarIndex);
        Assert.DoesNotContain(HoverEvidence.Select(count, zHit, channelHit: false), line => line.Label.StartsWith("Y of W ", StringComparison.Ordinal));
    }

    [Fact]
    public void Hover_completed_end_selects_no_target()
    {
        (int Bar, double Price, SwingKind Kind)[] raw =
        [
            (0, 100, SwingKind.Low),
            (1, 140, SwingKind.High),
            (2, 120, SwingKind.Low),
            (3, 180, SwingKind.High),
            (4, 150, SwingKind.Low),
            (5, 200, SwingKind.High),
        ];
        Pattern count = ImpulseScanner.Find(Bars(raw), Swings(raw), 5)
            .First(pattern => pattern.Family == PatternFamily.Impulse && pattern.Pivots.Count == 6);
        Assert.False(count.End.IsDeveloping);
        Assert.Equal(PivotStatus.Confirmed, count.Status);

        var hit = new HoverHit(true, 0, count.Degree, false, count.End.BarIndex);
        IReadOnlyList<ChartLine> selected = HoverEvidence.Select(count, hit, channelHit: false, latestAtr: 10);
        Assert.DoesNotContain(selected, line => line.Kind == StrokeKind.Target);
        Assert.Contains(selected, line => line.Kind == StrokeKind.Fibonacci);
    }

    [Fact]
    public void Hover_developing_end_selects_the_target()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(CleanImpulse), Depth1());
        Assert.NotNull(counts.Primary);
        Assert.True(counts.Primary.End.IsDeveloping || counts.Primary.Status == PivotStatus.Developing);
        var hit = new HoverHit(true, 0, counts.Primary.Degree, false, counts.Primary.End.BarIndex);
        IReadOnlyList<ChartLine> selected = HoverEvidence.Select(counts.Primary, hit, channelHit: false, bars: Points(CleanImpulse));
        Assert.Contains(selected, line => line.Kind == StrokeKind.Target);

        Bar[] nestedBars = Points(NestedImpulse);
        CountSet nested = ElliottWaveAnalyzer.Analyze(nestedBars, Depth3());
        Assert.NotNull(nested.Primary);
        Assert.True(nested.Primary.End.IsDeveloping || nested.Primary.Status == PivotStatus.Developing);
        var nestedHit = new HoverHit(true, 0, nested.Primary.Degree, false, nested.Primary.End.BarIndex);
        ChartLine hovered = Assert.Single(
            HoverEvidence.Select(nested.Primary, nestedHit, channelHit: false, bars: nestedBars),
            line => line.Kind == StrokeKind.Target);
        ChartLine stored = Assert.Single(
            SceneBuilder.Build(nested.Primary, new SceneOptions(false, false, false, ShowTargets: true), bars: nestedBars).Lines,
            line => line.Kind == StrokeKind.Target);
        Assert.True(hovered.Time2 > hovered.Time1);
        Assert.Equal(stored.Time1, hovered.Time1);
        Assert.Equal(stored.Time2, hovered.Time2);
        Assert.Equal(stored.Price1, hovered.Price1);
        Assert.Equal(stored.Price2, hovered.Price2);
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

    private static Swing[] Swings(IReadOnlyList<(int Bar, double Price, SwingKind Kind)> raw) =>
        raw.Select((pivot, index) => new Swing(index, pivot.Bar, DateTime.UnixEpoch.AddMinutes(pivot.Bar), pivot.Price, pivot.Kind, false)).ToArray();

    private static Bar[] Bars(IReadOnlyList<(int Bar, double Price, SwingKind Kind)> raw) =>
        raw.Select(pivot => Bar.Point(pivot.Bar, pivot.Price)).ToArray();
}
