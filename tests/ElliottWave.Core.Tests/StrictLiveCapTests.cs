using Xunit;

namespace ElliottWave.Tests;

public class StrictLiveCapTests
{
    [Fact]
    public void Live_defaults_with_strict_rules_finish_and_nest_price_reads_recovery_pivots()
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

        Assert.True(bars.Length >= 1000);
        if (run.Counts.Primary is null)
            Assert.False(string.IsNullOrWhiteSpace(run.Counts.Notice));
        else
            Assert.True(run.Counts.Primary.End.BarIndex >= run.Counts.Primary.Origin.BarIndex);

        string root = FindRepoRoot();
        string strict = File.ReadAllText(Path.Combine(root, "pine", "libraries", "ElliottWaveNestStrict.pine"));
        string indicator = File.ReadAllText(Path.Combine(root, "pine", "ElliottWave.pine"));

        Assert.DoesNotContain("array.get(book.swingPrice, nestPivot(book, n, slot))", strict);
        Assert.Contains("array<int> recoverBar", strict);
        Assert.Contains("array<float> recoverPrice", strict);
        Assert.DoesNotContain("recoverKind", strict);
        Assert.Contains("pivot < array.size(book.swingBar)", strict);
        Assert.Contains("array.get(book.recoverPrice, recovered)", strict);
        Assert.Contains("na(price0S2) or na(price1S2) or na(price2S2)", strict);
        Assert.Contains("fail := true", strict);
        Assert.Contains("import Accumu_Latata/ElliottWaveNest/3 as nest", indicator);
        Assert.Contains("import Accumu_Latata/ElliottWaveNestStrict/2 as nestStrict", indicator);
        Assert.Contains("nestTrunc, recoverBar, recoverPrice)", indicator);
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
