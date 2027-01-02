using Xunit;

namespace ElliottWave.Tests;

public class TableLayoutTests
{
    [Fact]
    public void Lattice_table_is_separate_and_nested_impulse_membership_is_unchanged()
    {
        Bar[] nested = Points(
        [
            100, 130, 110, 170, 140, 190,
            170, 180, 150,
            180, 160, 250, 200, 300,
            270, 285, 240,
            280, 250, 360, 310, 400,
        ]);
        var corpus = new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute);
        CountSet counts = ElliottWaveAnalyzer.Analyze(nested, corpus);
        Assert.Equal(PatternFamily.Impulse, counts.Primary?.Family);
        Assert.Equal(0, counts.Primary?.Origin.BarIndex);
        Assert.Equal(21, counts.Primary?.End.BarIndex);
        Assert.Equal(PatternFamily.DoubleZigzag, counts.Alternate?.Family);

        string indicator = File.ReadAllText(Path.Combine(FindRepoRoot(), "pine", "ElliottWave.pine"));
        Assert.Contains("table.new(position.bottom_left, 1, 1", indicator);
        Assert.Contains("table.new(position.bottom_right, 1, 1", indicator);
        Assert.Contains("text_size = fontSize", indicator);
        Assert.Contains("width = 40", indicator);
        Assert.DoesNotContain("liveText + \"\\n\" + latticeRows", indicator);
        Assert.Contains("table.cell(latticeTable, 0, 0, latticeRows", indicator);

        string[] lines = indicator.Replace("\r\n", "\n").Split('\n');
        int reading = Array.FindIndex(lines, line => line.Trim() == "if showChartReading");
        int latticeWrite = Array.FindIndex(lines, line => line.Contains("table.cell(latticeTable, 0, 0, latticeRows", StringComparison.Ordinal));
        Assert.True(reading >= 0 && latticeWrite > reading);
        Assert.Equal(4, lines[latticeWrite].Length - lines[latticeWrite].TrimStart().Length);
        Assert.Equal(4, lines[reading].Length - lines[reading].TrimStart().Length);
        Assert.Contains(lines, line => line.Contains("if latticeNotice != \"\"", StringComparison.Ordinal));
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
