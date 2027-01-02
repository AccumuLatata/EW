using Xunit;

namespace ElliottWave.Tests;

public class ScanPinTests
{
    [Fact]
    public void Corpus_primaries_stay_put_and_the_indicator_pins_guarded_scan()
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
        string scan = File.ReadAllText(Path.Combine(root, "pine", "libraries", "ElliottWaveScan.pine"));

        Assert.Contains("import Accumu_Latata/ElliottWaveScan/3 as scan", indicator);
        Assert.DoesNotContain("import Accumu_Latata/ElliottWaveScan/1 as scan", indicator);
        Assert.DoesNotContain("import Accumu_Latata/ElliottWaveScan/2 as scan", indicator);
        Assert.Contains("if array.size(families) > 0\n                for f = 0 to array.size(families) - 1", scan.Replace("\r\n", "\n"));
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
