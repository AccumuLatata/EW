using Xunit;

namespace ElliottWave.Tests;

public class TargetRangeTests
{
    [Fact]
    public void Distant_guideline_is_not_a_target()
    {
        Pattern count = GuidelineCount(level: 250);
        ChartScene scene = SceneBuilder.Build(count, new SceneOptions(false, false, false, ShowTargets: true), latestAtr: 5);

        Assert.DoesNotContain(scene.Lines, line => line.Kind == StrokeKind.Target);
        Assert.DoesNotContain(PanelChecklist.Rows(count, 5), row => row.Kind == "Target");
    }

    [Fact]
    public void Near_guideline_remains_a_target()
    {
        Pattern count = GuidelineCount(level: 180);
        ChartScene scene = SceneBuilder.Build(count, new SceneOptions(false, false, false, ShowTargets: true), latestAtr: 5);
        ChartLine target = Assert.Single(scene.Lines, line => line.Kind == StrokeKind.Target);

        Assert.Equal(180, target.Price1);
        Assert.Equal("Wave 5 versus wave 1", target.Label);
    }

    [Fact]
    public void Nested_primary_target_stays_within_four_atr()
    {
        double[] nested =
        [
            100, 130, 110, 170, 140, 190,
            170, 180, 150,
            180, 160, 250, 200, 300,
            270, 285, 240,
            280, 250, 360, 310, 400,
        ];
        Bar[] bars = nested.Select((price, index) =>
        {
            DateTime time = new DateTime(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc).AddMinutes(index);
            return new Bar(index, time, price, price, price, price, 1);
        }).ToArray();
        var request = new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute);
        AnalysisRun run = ElliottWaveAnalyzer.Run(bars, request);
        Assert.NotNull(run.Counts.Primary);

        var cache = new AnalysisCache();
        cache.OnBarClose(bars, request, "TEST", "1m");
        Assert.Equal(run.LastAtr, cache.LastAtr);
        ChartScene scene = cache.Scene(CountSlot.Primary, new SceneOptions(false, false, false, ShowTargets: true));
        foreach (ChartLine target in scene.Lines.Where(line => line.Kind == StrokeKind.Target))
        {
            double near = Math.Min(
                Math.Abs(target.Price1 - run.Counts.Primary.End.Price),
                Math.Abs(target.Price2 - run.Counts.Primary.End.Price));
            Assert.True(near <= 4 * run.LastAtr);
            Assert.True(target.Time2 >= target.Time1);
        }
    }

    private static Pattern GuidelineCount(double level)
    {
        DateTime end = DateTime.UnixEpoch.AddMinutes(5);
        return new Pattern(
            PatternFamily.Impulse,
            WaveDirection.Bullish,
            Degree.Minute,
            [
                new Swing(0, 0, DateTime.UnixEpoch, 100, SwingKind.Low, false),
                new Swing(1, 1, DateTime.UnixEpoch.AddMinutes(1), 120, SwingKind.High, false),
                new Swing(2, 2, DateTime.UnixEpoch.AddMinutes(2), 110, SwingKind.Low, false),
                new Swing(3, 3, DateTime.UnixEpoch.AddMinutes(3), 160, SwingKind.High, false),
                new Swing(4, 4, DateTime.UnixEpoch.AddMinutes(4), 145, SwingKind.Low, false),
                new Swing(5, 5, end, 170, SwingKind.High, true),
            ],
            [],
            PatternPhase.Wave5,
            PivotStatus.Developing,
            false,
            1,
            1,
            double.NaN,
            "",
            [new RuleCheck("fixture", true, true, "fixture")],
            [new FibEvidence("Wave 5 versus wave 1", end, end, 170, level, 1, 1, 0)],
            []);
    }
}
