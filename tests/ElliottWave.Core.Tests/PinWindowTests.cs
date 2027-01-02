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
        Assert.Contains("for i = windowStart to array.size(useTime) - 1", indicator);
        Assert.Contains("array.get(useTime, windowStart)", indicator);
        Assert.DoesNotContain("pinBeforeWindow := pinTime < array.get(useTime, 0)", indicator);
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

    [Fact]
    public void Pin_before_windowStart_does_not_snap_to_a_loaded_bar_outside_the_window()
    {
        // NQ 1D, Window 400, older bars still loaded. 2025-04-07 is after the first
        // loaded bar and before the analysis window.
        DateTime[] useTime = DailyTimes(500, new DateTime(2025, 1, 2, 0, 0, 0, DateTimeKind.Utc));
        int windowSize = 400;
        int windowStart = useTime.Length <= windowSize ? 0 : useTime.Length - windowSize;
        DateTime pin = new(2025, 4, 7, 0, 0, 0, DateTimeKind.Utc);

        Assert.Equal(100, windowStart);
        Assert.True(pin > useTime[0]);
        Assert.True(pin.Date < useTime[windowStart].Date);

        int clickedFromLoadedStart = LastDailyBarOnOrBefore(useTime, 0, pin);
        int clickedFromWindow = LastDailyBarOnOrBefore(useTime, windowStart, pin);
        Assert.True(clickedFromLoadedStart >= 0);
        Assert.True(clickedFromLoadedStart < windowStart);
        Assert.Equal(-1, clickedFromWindow);

        bool beforeWindow = pin.Date < useTime[windowStart].Date;
        Assert.True(beforeWindow);

        string indicator = File.ReadAllText(Path.Combine(FindRepoRoot(), "pine", "ElliottWave.pine"));
        Assert.Contains("for i = windowStart to array.size(useTime) - 1", indicator);
        Assert.Contains("array.get(useTime, windowStart)", indicator);
        Assert.Contains("if pinBeforeWindow", indicator);
    }

    private static DateTime[] DailyTimes(int count, DateTime first)
    {
        var times = new DateTime[count];
        for (int i = 0; i < count; i++)
            times[i] = first.AddDays(i);
        return times;
    }

    private static int LastDailyBarOnOrBefore(DateTime[] useTime, int start, DateTime pin)
    {
        int clicked = -1;
        for (int i = start; i < useTime.Length; i++)
        {
            if (useTime[i].Date == pin.Date)
                return i;
        }

        for (int i = start; i < useTime.Length; i++)
        {
            if (useTime[i].Date < pin.Date)
                clicked = i;
        }

        return clicked;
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
