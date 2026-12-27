using Xunit;

namespace ElliottWave.Tests;

[Collection("SharedCounts")]
public class ManualCountTests
{
    [Fact]
    public void Manual_count_check_accepts_clean_impulse()
    {
        Bar[] bars =
        [
            Bar.Point(0, 100),
            Bar.Point(1, 120),
            Bar.Point(2, 110),
            Bar.Point(3, 160),
            Bar.Point(4, 145),
            Bar.Point(5, 175),
        ];
        ManualPivot[] pivots =
        [
            new(bars[0].TimeUtc, SwingKind.Low),
            new(bars[1].TimeUtc, SwingKind.High),
            new(bars[2].TimeUtc, SwingKind.Low),
            new(bars[3].TimeUtc, SwingKind.High),
            new(bars[4].TimeUtc, SwingKind.Low),
            new(bars[5].TimeUtc, SwingKind.High),
        ];
        ManualCheck check = ManualCount.Check(bars, PatternFamily.Impulse, pivots);
        Assert.True(check.Passed);
        Assert.NotNull(check.Count);
        Assert.Equal(PatternFamily.Impulse, check.Count.Family);
        Assert.All(check.Count.Rules.Where(rule => rule.Required), rule => Assert.True(rule.Passed));

        CountSet automatic = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute));
        CountSet manual = ElliottWaveAnalyzer.Analyze(
            bars,
            new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute, AnalystMode: true, AnalystFamily: PatternFamily.Impulse, AnalystPivots: pivots));
        Assert.NotNull(manual.Primary);
        Assert.Equal(PatternFamily.Impulse, manual.Primary.Family);
        Assert.NotNull(manual.Manual);
        Assert.True(manual.Manual.Passed);
        Assert.Contains("Origin pinned at", manual.Notice ?? "", StringComparison.Ordinal);
        Assert.Equal(automatic.Primary?.Family, ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute)).Primary?.Family);
        CountSet unmarked = ElliottWaveAnalyzer.Analyze(
            bars,
            new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute, AnalystFamily: PatternFamily.Impulse, AnalystPivots: pivots));
        Assert.Equal(automatic.Primary?.Family, unmarked.Primary?.Family);
        Assert.Null(unmarked.Manual);

        SharedCounts.Clear();
        SharedCounts.Publish("TEST", "1m", manual, CountSlot.Primary);
        IReadOnlyList<PanelRow> rows = PanelChecklist.Rows(SharedCounts.Read("TEST", "1m")!);
        Assert.Contains(rows, row => row.Kind == "ManualCheck" && row.Text.Contains("pass", StringComparison.Ordinal));
        Assert.Contains(rows, row => row.Kind == "ManualInvalidation");

        string analysis = AnalysisSignature.Build(3, 0.05, 400, 5, Degree.Minute, 1, ChartPreset.Intraday, WindowMode.LastNBars, "09:30", "16:00", "America/New_York", 0.01, 6);
        Assert.True(AnalysisSignature.Changed(analysis, AnalysisSignature.Build(3, 0.05, 400, 5, Degree.Minute, 1, ChartPreset.Intraday, WindowMode.LastNBars, "09:30", "16:00", "America/New_York", 0.01, 6, analystMode: true)));
    }

    [Fact]
    public void Manual_count_check_rejects_wave4_overlap()
    {
        Bar[] bars =
        [
            Bar.Point(0, 100),
            Bar.Point(1, 120),
            Bar.Point(2, 110),
            Bar.Point(3, 160),
            new(4, DateTime.UnixEpoch.AddMinutes(4), 150, 150, 119, 140, 0),
            Bar.Point(5, 130),
            Bar.Point(6, 175),
        ];
        ManualPivot[] pivots =
        [
            new(bars[0].TimeUtc, SwingKind.Low),
            new(bars[1].TimeUtc, SwingKind.High),
            new(bars[2].TimeUtc, SwingKind.Low),
            new(bars[3].TimeUtc, SwingKind.High),
            new(bars[5].TimeUtc, SwingKind.Low),
            new(bars[6].TimeUtc, SwingKind.High),
        ];
        ManualCheck check = ManualCount.Check(bars, PatternFamily.Impulse, pivots);
        Assert.False(check.Passed);
        Assert.Equal("Wave 4 does not enter wave 1 price territory", check.FailedRule);
        Assert.Null(check.Count);

        CountSet automatic = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute));
        CountSet manual = ElliottWaveAnalyzer.Analyze(
            bars,
            new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute, AnalystMode: true, AnalystFamily: PatternFamily.Impulse, AnalystPivots: pivots));
        Assert.Equal(automatic.Primary?.Family, manual.Primary?.Family);
        Assert.Equal(automatic.Primary?.Origin.BarIndex, manual.Primary?.Origin.BarIndex);
        Assert.Equal(automatic.Primary?.End.BarIndex, manual.Primary?.End.BarIndex);
        Assert.Contains("Manual count check failed", manual.Notice ?? "", StringComparison.Ordinal);
        Assert.Contains("Wave 4 does not enter wave 1 price territory", manual.Notice ?? "", StringComparison.Ordinal);
        Assert.NotEqual(PatternFamily.Impulse, manual.Primary?.Family);
        SharedCounts.Clear();
        SharedCounts.Publish("TEST", "1m", manual, CountSlot.Primary);
        IReadOnlyList<PanelRow> failRows = PanelChecklist.Rows(SharedCounts.Read("TEST", "1m")!);
        Assert.Contains(failRows, row => row.Kind == "ManualCheck" && row.Text.Contains("Wave 4 does not enter wave 1 price territory", StringComparison.Ordinal));

        Bar offExtreme = bars[4];
        Assert.False(ManualCount.IsBarExtreme(offExtreme, SwingKind.Low, 140));
        ManualCheck offBar = ManualCount.Check(
            bars,
            PatternFamily.Impulse,
            [
                new(bars[0].TimeUtc, SwingKind.Low),
                new(bars[1].TimeUtc, SwingKind.High),
                new(bars[2].TimeUtc, SwingKind.Low),
                new(bars[3].TimeUtc, SwingKind.High),
                new(bars[4].TimeUtc, SwingKind.Low, 140),
                new(bars[6].TimeUtc, SwingKind.High),
            ]);
        Assert.False(offBar.Passed);
        Assert.Equal("Pivot is not a bar extreme", offBar.FailedRule);
    }
}
