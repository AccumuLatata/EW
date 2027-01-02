using System.Globalization;
using Xunit;

namespace ElliottWave.Tests;

public class GoogStrictPathTests
{
    [Fact]
    public void Live_strict_goog_primary_is_the_major_double_three_not_the_score_zero_phase()
    {
        Bar[] bars = LoadGoogDaily();
        Assert.Equal(3211, bars.Length);
        Assert.Equal(2811, bars.Length - 400);
        Assert.Equal(154.93, bars[2774].High);
        Assert.Equal(359.98, bars[3140].High);
        Assert.Equal(289.39, bars[3206].High);

        var minor = ZigZag.Detect(bars, Atr.Reversal(bars, 14, 1.5), lastBarConfirms: true);
        var keptMinor = minor.Skip(Math.Max(0, minor.Count - 64)).ToArray();
        var major = ZigZag.Detect(bars, Atr.Reversal(bars, 14, 3.75), lastBarConfirms: true);
        var keptMajor = major.Skip(Math.Max(0, major.Count - 64)).ToArray();
        Assert.Equal(2926, keptMinor[0].BarIndex);
        Assert.DoesNotContain(keptMinor, swing => swing.BarIndex == 2774);
        Assert.DoesNotContain(keptMinor, swing => swing.BarIndex == 3206);
        Assert.Contains(keptMajor, swing => swing.BarIndex == 2774);
        Assert.Contains(keptMajor, swing => swing.BarIndex == 3206);
        Assert.True(2774 < bars.Length - 400);

        var strict = new AnalysisRequest(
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
        AnalysisRun strictRun = ElliottWaveAnalyzer.Run(bars, strict);
        Pattern strictPrimary = Assert.IsType<Pattern>(strictRun.Counts.Primary);
        Assert.Equal(PatternFamily.DoubleThree, strictPrimary.Family);
        Assert.Equal(2774, strictPrimary.Origin.BarIndex);
        Assert.Equal(3206, strictPrimary.End.BarIndex);
        Assert.True(strictPrimary.NormalizedScore > 60);
        Assert.NotEmpty(strictPrimary.Children);
        Assert.Equal(PatternFamily.Zigzag, strictPrimary.Children[0].Family);
        Assert.Equal(2774, strictPrimary.Children[0].Origin.BarIndex);
        Assert.Equal(3053, strictPrimary.Children[0].End.BarIndex);
        Assert.Equal(PatternFamily.RunningFlat, strictPrimary.Children[1].Family);
        Assert.Equal(3131, strictPrimary.Children[1].Origin.BarIndex);
        Assert.Equal(3206, strictPrimary.Children[1].End.BarIndex);

        var orthodox = strict with
        {
            Profile = AnalysisProfile.Orthodox,
            StrictS1 = false,
            StrictS2 = false,
            StrictS3 = false,
            StrictS4 = false,
            StrictS5 = false,
        };
        AnalysisRun orthodoxRun = ElliottWaveAnalyzer.Run(bars, orthodox);
        Pattern orthodoxPrimary = Assert.IsType<Pattern>(orthodoxRun.Counts.Primary);
        Assert.Equal(3210, orthodoxPrimary.End.BarIndex);
        Assert.True(orthodoxPrimary.NormalizedScore > 0);

        string root = FindRepoRoot();
        string indicator = File.ReadAllText(Path.Combine(root, "pine", "ElliottWave.pine"));
        Assert.Contains("addMajorNested(clampedDepth, anchorIndex)", indicator);
        Assert.Contains("extras.copyInts(heldPool, nestPool)", indicator);
        Assert.Contains("score.nestIndexOf(sceneScore, array.get(majorBar, majorIndex), array.get(majorPrice, majorIndex))", indicator);
        Assert.Contains("if not array.includes(swingBar, array.get(majorBar, i))", indicator);
    }

    private static Bar[] LoadGoogDaily()
    {
        string path = Path.Combine(FindRepoRoot(), "tests", "corpus", "GoogDaily.bars");
        var bars = new List<Bar>();
        foreach (string line in File.ReadAllLines(path))
        {
            if (line.Length == 0 || line.StartsWith('#'))
                continue;
            string[] parts = line.Split(',');
            bars.Add(new Bar(
                bars.Count,
                DateTimeOffset.FromUnixTimeSeconds(long.Parse(parts[0], CultureInfo.InvariantCulture)).UtcDateTime,
                double.Parse(parts[1], CultureInfo.InvariantCulture),
                double.Parse(parts[2], CultureInfo.InvariantCulture),
                double.Parse(parts[3], CultureInfo.InvariantCulture),
                double.Parse(parts[4], CultureInfo.InvariantCulture),
                double.Parse(parts[5], CultureInfo.InvariantCulture)));
        }

        return bars.ToArray();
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
