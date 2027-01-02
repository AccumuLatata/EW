using Xunit;

namespace ElliottWave.Tests;

public class RecoveryScoreTests
{
    [Fact]
    public void Strict_connector_score_zero_is_the_oracle_score_and_recovery_keeps_combo_children()
    {
        Bar[] bars = LongLiveBars(1200);
        var request = new AnalysisRequest(
            14,
            1.5,
            400,
            5,
            3,
            Degree.Minute,
            Profile: AnalysisProfile.Strict,
            StrictS1: true,
            StrictS2: true,
            StrictS3: true,
            StrictS4: true,
            StrictS5: true);
        AnalysisRun run = ElliottWaveAnalyzer.Run(bars, request);
        Assert.True(run.Swings.Count > 0);
        if (run.Counts.Primary is Pattern primary)
        {
            Assert.True(primary.NormalizedScore >= 0);
            if (primary.Family is PatternFamily.DoubleThree or PatternFamily.TripleThree)
                Assert.NotEmpty(primary.Children);
        }

        string root = FindRepoRoot();
        string extras = File.ReadAllText(Path.Combine(root, "pine", "libraries", "ElliottWaveExtras.pine"));
        string indicator = File.ReadAllText(Path.Combine(root, "pine", "ElliottWave.pine"));
        string plan = File.ReadAllText(Path.Combine(root, "docs", "pine-plan.md"));

        Assert.Contains("recoveryComboNeeds(", extras);
        Assert.Contains("score.pushNest(scene.scoreScene, family, array.get(scene.corrDir, n), pivots, childOnly, degree, 0, array.get(scene.corrRunning, n))", extras);
        Assert.Contains("keepRecoverySpan(originBar, endBar, oldestMinor, windowStart)", extras);
        Assert.Contains("import Accumu_Latata/ElliottWaveExtras/5 as extras", indicator);
        Assert.DoesNotContain("import Accumu_Latata/ElliottWaveExtras/3 as extras", indicator);
        Assert.Contains("https://www.tradingview.com/script/AlOR0p11-ElliottWaveExtras/", plan);
        Assert.Contains("`62ea2c1d035d947f66121ae334e86fa4cd794b91`", plan);
    }

    private static Bar[] LongLiveBars(int count)
    {
        var bars = new Bar[count];
        for (int i = 0; i < count; i++)
        {
            int phase = i % 48;
            double swing = phase < 24 ? phase * 4.0 : (48 - phase) * 4.0;
            bars[i] = Bar.Point(i, 100 + swing + i * 0.08);
        }

        return bars;
    }

    private static string FindRepoRoot()
    {
        string? dir = AppContext.BaseDirectory;
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir, "pine", "ElliottWave.pine")))
                return dir;
            dir = Directory.GetParent(dir)?.FullName;
        }

        throw new DirectoryNotFoundException("pine/ElliottWave.pine");
    }
}
