using Xunit;

namespace ElliottWave.Tests;

public class VisitZoneTests
{
    [Fact]
    public void Visit_zone_uses_stored_duration_ratios()
    {
        Bar[] bars = Bars(12);
        Pattern impulse = Hand(bars, developing: true);
        int wave1 = impulse.Pivots[1].BarIndex - impulse.Pivots[0].BarIndex;
        int[] projected =
        [
            (int)Math.Round(wave1 * 0.618, MidpointRounding.AwayFromZero),
            wave1,
            (int)Math.Round(wave1 * 1.618, MidpointRounding.AwayFromZero),
        ];

        Assert.True(VisitWindow.TryProject(impulse, bars, out DateTime start, out DateTime end, out int windowBars));
        Assert.Equal(projected.Max() + VisitWindow.VisitWindowPad, windowBars);
        Assert.Equal(impulse.Pivots[4].TimeUtc, start);
        Assert.Equal(bars[impulse.Pivots[4].BarIndex + windowBars].TimeUtc, end);

        ChartScene scene = SceneBuilder.Build(impulse, new SceneOptions(false, false, false, ShowTargets: true), bars: bars);
        ChartLine zone = Assert.Single(scene.Lines, line => line.Kind == StrokeKind.Target);
        ChartScene selected = SceneBuilder.Build(impulse, new SceneOptions(false, false, false, Targets: TargetMode.Selected), bars: bars);
        ChartLine selectedZone = Assert.Single(selected.Lines, line => line.Kind == StrokeKind.Target && !line.Cluster);
        Assert.Equal(zone.Price1, selectedZone.Price1);
        Assert.Equal(zone.Time1, selectedZone.Time1);
        Assert.Equal(zone.Time2, selectedZone.Time2);
        Assert.Equal(180, zone.Price1);
        Assert.Equal(start, zone.Time1);
        Assert.Equal(end, zone.Time2);
        Assert.Contains("180", zone.Label, StringComparison.Ordinal);
        Assert.Contains(start.ToString("yyyy-MM-dd HH:mm"), zone.Label, StringComparison.Ordinal);
        Assert.Contains(end.ToString("yyyy-MM-dd HH:mm"), zone.Label, StringComparison.Ordinal);
    }

    [Fact]
    public void Visit_zone_widens_while_developing()
    {
        Bar[] bars = Bars(12);
        Pattern confirmed = Hand(bars, developing: false);
        Pattern developing = Hand(bars, developing: true);

        Assert.True(VisitWindow.TryProject(confirmed, bars, out _, out _, out int confirmedBars));
        Assert.True(VisitWindow.TryProject(developing, bars, out DateTime start, out _, out int developingBars));
        Assert.Equal(confirmedBars + VisitWindow.VisitWindowPad, developingBars);
        Assert.Equal(developing.Pivots[4].TimeUtc, start);
    }

    [Fact]
    public void Visit_window_past_the_last_bar_uses_the_session_bar_step()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        DateTime friday = TimeZoneInfo.ConvertTimeToUtc(new DateTime(2026, 6, 5, 15, 57, 0), zone);
        DateTime monday = TimeZoneInfo.ConvertTimeToUtc(new DateTime(2026, 6, 8, 9, 30, 0), zone);
        Bar[] bars =
        [
            new(0, friday, 100, 100, 100, 100, 1),
            new(1, friday.AddMinutes(1), 120, 120, 120, 120, 1),
            new(2, friday.AddMinutes(2), 110, 110, 110, 110, 1),
            new(3, friday.AddMinutes(3), 160, 160, 160, 160, 1),
            new(4, monday, 145, 145, 145, 145, 1),
        ];
        Swing[] pivots =
        [
            new(0, 0, bars[0].TimeUtc, 100, SwingKind.Low, false),
            new(1, 1, bars[1].TimeUtc, 120, SwingKind.High, false),
            new(2, 2, bars[2].TimeUtc, 110, SwingKind.Low, false),
            new(3, 3, bars[3].TimeUtc, 160, SwingKind.High, false),
            new(4, 3, bars[3].TimeUtc, 145, SwingKind.Low, false),
            new(5, 4, bars[4].TimeUtc, 170, SwingKind.High, true),
        ];
        Pattern impulse = Hand(Points(12), developing: true) with { Pivots = pivots };

        Assert.True(VisitWindow.TryProject(impulse, bars, out DateTime start, out DateTime end, out int windowBars));
        Assert.Equal(bars[3].TimeUtc, start);
        Assert.True(windowBars > bars[^1].Index - impulse.Pivots[3].BarIndex);
        int past = impulse.Pivots[3].BarIndex + windowBars - bars[^1].Index;
        Assert.Equal(monday.AddMinutes(past), end);
        Assert.NotEqual(monday + ((monday - bars[3].TimeUtc) * past), end);
    }

    [Fact]
    public void Count_without_stored_duration_keeps_the_right_edge_zone()
    {
        Bar[] bars = Points([100, 120, 110, 160, 145, 175]);
        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute));
        Assert.NotNull(counts.Primary);
        Assert.DoesNotContain(counts.Primary.Fibs, fib => fib.Name.StartsWith("Time of waves", StringComparison.Ordinal));

        ChartScene scene = SceneBuilder.Build(counts.Primary, new SceneOptions(false, false, false, ShowTargets: true), bars: bars);
        ChartLine zone = Assert.Single(scene.Lines, line => line.Kind == StrokeKind.Target);
        Assert.Equal(zone.Time1, zone.Time2);
    }

    private static Pattern Hand(Bar[] bars, bool developing)
    {
        Swing[] pivots =
        [
            new(0, 0, bars[0].TimeUtc, 100, SwingKind.Low, false),
            new(1, 2, bars[2].TimeUtc, 120, SwingKind.High, false),
            new(2, 3, bars[3].TimeUtc, 110, SwingKind.Low, false),
            new(3, 5, bars[5].TimeUtc, 160, SwingKind.High, false),
            new(4, 6, bars[6].TimeUtc, 145, SwingKind.Low, false),
            new(5, 8, bars[8].TimeUtc, 170, SwingKind.High, developing),
        ];
        return new Pattern(
            PatternFamily.Impulse,
            WaveDirection.Bullish,
            Degree.Minute,
            pivots,
            [],
            developing ? PatternPhase.Wave5 : PatternPhase.Complete,
            developing ? PivotStatus.Developing : PivotStatus.Confirmed,
            false,
            70,
            70,
            145,
            "fixture",
            [new RuleCheck("fixture", true, true, "fixture")],
            [
                new FibEvidence("Time of waves 1 and 5", pivots[0].TimeUtc, pivots[5].TimeUtc, 100, 170, 1.618, 1, 0),
                new FibEvidence("Wave 5 versus wave 1", pivots[4].TimeUtc, pivots[5].TimeUtc, 145, 180, 1, 1, 0),
            ],
            []);
    }

    private static Bar[] Points(int count) => Bars(count);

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

    private static Bar[] Bars(int count)
    {
        var bars = new Bar[count];
        DateTime time = new(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc);
        for (int i = 0; i < count; i++)
        {
            bars[i] = new Bar(i, time, 100 + i, 100 + i, 100 + i, 100 + i, 1);
            time = time.AddMinutes(1);
        }

        return bars;
    }
}
