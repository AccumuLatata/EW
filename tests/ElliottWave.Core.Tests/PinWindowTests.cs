using Xunit;
using Xunit.Abstractions;

namespace ElliottWave.Tests;

public class PinWindowTests
{
    private readonly ITestOutputHelper output;

    public PinWindowTests(ITestOutputHelper output) => this.output = output;

    [Fact]
    public void CleanImpulse_pin_cases_record_the_csharp_oracle()
    {
        Bar[] bars = Points([100, 120, 110, 160, 145, 175]);
        var corpus = new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute);

        CountSet open = ElliottWaveAnalyzer.Analyze(bars, corpus);
        Assert.Equal(PatternFamily.Impulse, open.Primary?.Family);
        Assert.Equal(2, open.Primary?.Origin.BarIndex);
        Assert.Equal(5, open.Primary?.End.BarIndex);

        CountSet pinned = ElliottWaveAnalyzer.Analyze(bars, corpus with { PinnedOriginUtc = bars[2].TimeUtc });
        output.WriteLine($"pin-bar2 family={pinned.Primary?.Family} score={pinned.Primary?.NormalizedScore} origin={pinned.Primary?.Origin.BarIndex} end={pinned.Primary?.End.BarIndex} notice={pinned.Notice}");
        Assert.Equal(PatternFamily.Zigzag, pinned.Primary?.Family);
        Assert.Equal(66.67, pinned.Primary?.NormalizedScore ?? double.NaN, 2);
        Assert.Equal(2, pinned.Primary?.Origin.BarIndex);
        Assert.Equal(5, pinned.Primary?.End.BarIndex);
        Assert.Contains("Nested waves were not found.", pinned.Notice ?? "", StringComparison.Ordinal);

        DateTime between = bars[1].TimeUtc.AddSeconds(30);
        CountSet mid = ElliottWaveAnalyzer.Analyze(bars, corpus with { PinnedOriginUtc = between });
        output.WriteLine($"between primaryNull={mid.Primary is null} notice={mid.Notice}");
        Assert.Null(mid.Primary);
        Assert.Equal("Pinned origin admits no valid count.", mid.Notice);

        DateTime before = bars[0].TimeUtc.AddDays(-1);
        CountSet early = ElliottWaveAnalyzer.Analyze(bars, corpus with { PinnedOriginUtc = before });
        output.WriteLine($"before primaryNull={early.Primary is null} notice={early.Notice}");
        Assert.Null(early.Primary);
        Assert.Equal("Pinned origin admits no valid count.", early.Notice);
    }

    [Fact]
    public void Indicator_snaps_a_typed_pin_and_keeps_the_count_before_the_window()
    {
        string indicator = File.ReadAllText(Path.Combine(FindRepoRoot(), "pine", "ElliottWave.pine"));

        Assert.Contains("timeframe.isdwm", indicator);
        Assert.Contains("year(pinTime, syminfo.timezone)", indicator);
        Assert.Contains("month(pinTime, syminfo.timezone)", indicator);
        Assert.Contains("dayofmonth(pinTime, syminfo.timezone)", indicator);
        Assert.Contains("array.get(useTime, i) <= pinTime", indicator);
        Assert.Contains("Pinned origin is before the analysis window (", indicator);
        Assert.Contains("Increase Window bars or clear the pin.", indicator);
        Assert.Contains("if pinBeforeWindow", indicator);
        Assert.DoesNotContain("if pinActive\n            if pinBar < 0\n                nestedIndex := -1", indicator.Replace("\r\n", "\n"));

        int beforeBranch = indicator.IndexOf("if pinBeforeWindow", StringComparison.Ordinal);
        int clearBranch = indicator.IndexOf("else if pinBar < 0", StringComparison.Ordinal);
        Assert.True(beforeBranch >= 0 && clearBranch > beforeBranch);
        string kept = indicator[beforeBranch..clearBranch];
        Assert.DoesNotContain("nestedIndex := -1", kept);
        Assert.DoesNotContain("dropNotAtPin", kept);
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
