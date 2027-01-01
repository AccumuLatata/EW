using Xunit;

namespace ElliottWave.Tests;

public class LiveDrawChainTests
{
    [Fact]
    public void Live_defaults_on_a_long_series_keep_the_draw_arrays_and_skip_the_empty_context_loop()
    {
        Bar[] bars = LongLiveBars(1200);
        var request = new AnalysisRequest(14, 1.5, 400, 5, 3, Degree.Minute);
        AnalysisRun run = ElliottWaveAnalyzer.Run(bars, request);

        Assert.True(bars.Length >= 1000);
        Assert.NotNull(run.Counts.Primary);
        Assert.NotEmpty(run.Swings);
        Assert.True(run.Counts.Primary.Origin.BarIndex >= 0);
        Assert.True(run.Counts.Primary.End.BarIndex >= run.Counts.Primary.Origin.BarIndex);

        string root = FindRepoRoot();
        string indicator = File.ReadAllText(Path.Combine(root, "pine", "ElliottWave.pine"));
        string extras = File.ReadAllText(Path.Combine(root, "pine", "libraries", "ElliottWaveExtras.pine"));
        string read = File.ReadAllText(Path.Combine(root, "pine", "libraries", "ElliottWaveRead.pine"));

        Assert.Contains("import Accumu_Latata/ElliottWaveRead/3 as read", indicator);
        Assert.Contains("import Accumu_Latata/ElliottWaveExtras/3 as extras", indicator);
        Assert.DoesNotContain("read.drawNested(", indicator);
        Assert.Contains("extras.drawNested(sceneRead, shown)", indicator);
        Assert.Contains("array.size(chain) > 0", extras);
        Assert.Contains("for c = 0 to array.size(chain) - 1", read);
        Assert.DoesNotContain("if array.size(chain) > 0\n                        for c = 0 to array.size(chain) - 1", read.Replace("\r\n", "\n"));

        // Read/3 starts the context chain empty. The first parent makes that loop run
        // `for c = 0 to -1`, and array.get(chain, 0) throws. Live defaults reach that
        // parent on a long chart, which is why the indicator must not call read.drawNested.
        if (run.Counts.ContextChain is { Count: > 0 } || run.Counts.Context is not null)
            Assert.Contains("if array.size(chain) > 0", extras);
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
