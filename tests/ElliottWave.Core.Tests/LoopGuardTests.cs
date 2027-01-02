using Xunit;

namespace ElliottWave.Tests;

public class LoopGuardTests
{
    [Fact]
    public void Corpus_primaries_stay_put_and_the_guarded_libraries_are_pinned()
    {
        Bar[] clean = Points([100, 120, 110, 160, 145, 175]);
        var corpus = new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute);
        CountSet cleanCounts = ElliottWaveAnalyzer.Analyze(clean, corpus);
        Assert.Equal(PatternFamily.Impulse, cleanCounts.Primary?.Family);
        Assert.Equal(2, cleanCounts.Primary?.Origin.BarIndex);
        Assert.Equal(5, cleanCounts.Primary?.End.BarIndex);

        Bar[] nested = Points(
        [
            100, 130, 110, 170, 140, 190,
            170, 180, 150,
            180, 160, 250, 200, 300,
            270, 285, 240,
            280, 250, 360, 310, 400,
        ]);
        CountSet nestedCounts = ElliottWaveAnalyzer.Analyze(nested, corpus);
        Assert.Equal(PatternFamily.Impulse, nestedCounts.Primary?.Family);
        Assert.Equal(0, nestedCounts.Primary?.Origin.BarIndex);
        Assert.Equal(21, nestedCounts.Primary?.End.BarIndex);

        string root = FindRepoRoot();
        string indicator = File.ReadAllText(Path.Combine(root, "pine", "ElliottWave.pine"));
        string extras = File.ReadAllText(Path.Combine(root, "pine", "libraries", "ElliottWaveExtras.pine"));
        string nest = File.ReadAllText(Path.Combine(root, "pine", "libraries", "ElliottWaveNest.pine")).Replace("\r\n", "\n");
        string score = File.ReadAllText(Path.Combine(root, "pine", "libraries", "ElliottWaveScore.pine")).Replace("\r\n", "\n");
        string phase = File.ReadAllText(Path.Combine(root, "pine", "libraries", "ElliottWavePhase.pine")).Replace("\r\n", "\n");
        string read = File.ReadAllText(Path.Combine(root, "pine", "libraries", "ElliottWaveRead.pine")).Replace("\r\n", "\n");

        Assert.Contains("import Accumu_Latata/ElliottWaveNest/4 as nest", indicator);
        Assert.Contains("import Accumu_Latata/ElliottWaveScore/4 as score", indicator);
        Assert.Contains("import Accumu_Latata/ElliottWavePhase/2 as phase", indicator);
        Assert.Contains("import Accumu_Latata/ElliottWaveRead/4 as read", indicator);
        Assert.DoesNotContain("import Accumu_Latata/ElliottWaveNest/3 as nest", indicator);
        Assert.DoesNotContain("import Accumu_Latata/ElliottWaveScore/3 as score", indicator);
        Assert.DoesNotContain("import Accumu_Latata/ElliottWavePhase/1 as phase", indicator);
        Assert.DoesNotContain("import Accumu_Latata/ElliottWaveRead/3 as read", indicator);

        Assert.Contains("import Accumu_Latata/ElliottWaveScan/3 as scan", extras);
        Assert.Contains("import Accumu_Latata/ElliottWaveScore/4 as score", extras);
        Assert.Contains("import Accumu_Latata/ElliottWavePhase/2 as phase", extras);
        Assert.Contains("import Accumu_Latata/ElliottWaveRead/4 as read", extras);
        Assert.DoesNotContain("import Accumu_Latata/ElliottWaveScan/1 as scan", extras);
        Assert.DoesNotContain("import Accumu_Latata/ElliottWaveScore/3 as score", extras);
        Assert.DoesNotContain("import Accumu_Latata/ElliottWavePhase/1 as phase", extras);
        Assert.DoesNotContain("import Accumu_Latata/ElliottWaveRead/3 as read", extras);

        Assert.Contains("if array.size(pivots) > 0\n        for i = 0 to array.size(pivots) - 1", nest);
        Assert.Contains("if array.size(bars) > 0\n                        for slot = 0 to array.size(bars) - 1", nest);
        Assert.Contains("if array.size(bars) > 0\n                    for slot = 0 to array.size(bars) - 1", nest);
        Assert.Contains("if array.size(actionary) > 0\n            for a = 0 to array.size(actionary) - 1", nest);
        Assert.Contains("if array.size(families) > 0\n                            for f = 0 to array.size(families) - 1", nest);

        Assert.Contains("if array.size(pivots) > 0\n        for i = 0 to array.size(pivots) - 1", score);
        Assert.Contains("if array.size(actionary) > 0\n            for a = 0 to array.size(actionary) - 1", score);

        Assert.Contains("if array.size(scene.nestFound) > 0\n        for i = 0 to array.size(scene.nestFound) - 1", phase);
        Assert.Contains("if array.size(families) > 0\n        for i = 0 to array.size(families) - 1", phase);
        Assert.Contains("if array.size(families) > 0\n                            for f = 0 to array.size(families) - 1", phase);

        Assert.Contains("if array.size(bars) > 0\n            for i = 0 to array.size(bars) - 1", read);
        Assert.Contains("if array.size(ratios) > 0\n        for i = 0 to array.size(ratios) - 1", read);
        Assert.Contains("if array.size(names) > 0\n        for j = 0 to array.size(names) - 1", read);
    }

    private static Bar[] Points(double[] prices)
    {
        var bars = new Bar[prices.Length];
        DateTime start = new(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc);
        for (int i = 0; i < prices.Length; i++)
            bars[i] = new Bar(i, start.AddMinutes(i), prices[i], prices[i], prices[i], prices[i], 1);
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
