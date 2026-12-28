using System.Globalization;
using Xunit;

namespace ElliottWave.Tests;

public class PointerMarkTests
{
    [Fact]
    public void Chart_marks_the_pointer_action()
    {
        Bar[] bars = Points([100, 118, 120, 110, 112, 160, 145, 175]);
        var request = new AnalysisRequest(3, 0.4, 50, 5, 1);
        AnalysisRun open = ElliottWaveAnalyzer.Run(bars, request);
        Bar between = bars.First(bar => open.Swings.All(swing => swing.BarIndex != bar.Index));
        Swing nearest = open.Swings.OrderBy(swing => Math.Abs(swing.BarIndex - between.Index)).ThenBy(swing => swing.BarIndex).First();
        CountSet pinned = ElliottWaveAnalyzer.Analyze(bars, request with { PinnedOriginUtc = between.TimeUtc });
        Assert.Contains("Origin pinned at " + nearest.TimeUtc.ToString("o", CultureInfo.InvariantCulture), pinned.Notice ?? "", StringComparison.Ordinal);
        Assert.NotEqual(between.TimeUtc, nearest.TimeUtc);

        IReadOnlyList<PointerMark> pinMarks = PointerMarks.Build(
            between.TimeUtc.ToString("o", CultureInfo.InvariantCulture),
            pinned.Notice,
            open.Swings,
            [],
            false,
            null,
            null,
            null,
            null,
            null,
            null);
        PointerMark pin = Assert.Single(pinMarks, mark => mark.Name == "Pin");
        Assert.Equal(nearest.TimeUtc, pin.TimeUtc);
        Assert.Equal(nearest.Price, pin.Price);

        DateTime fractional = new(2026, 6, 1, 14, 0, 0, 250, DateTimeKind.Utc);
        Assert.True(PointerMarks.TryPinnedTime("Origin pinned at " + fractional.ToString("o", CultureInfo.InvariantCulture) + ".", out DateTime parsed));
        Assert.Equal(fractional, parsed);
        Assert.True(PointerMarks.TryPinnedTime(
            "Origin pinned at " + fractional.ToString("o", CultureInfo.InvariantCulture) + ". Manual count check failed: wave 2.",
            out DateTime withFailure));
        Assert.Equal(fractional, withFailure);

        Bar[] impulse =
        [
            Bar.Point(0, 100),
            Bar.Point(1, 120),
            Bar.Point(2, 110),
            Bar.Point(3, 160),
            Bar.Point(4, 145),
            Bar.Point(5, 175),
        ];
        CountSet manual = ElliottWaveAnalyzer.Analyze(
            impulse,
            new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute, AnalystMode: true, AnalystFamily: PatternFamily.Impulse, AnalystPivots: AnalystPivots(impulse)));
        Assert.Contains("Origin pinned at", manual.Notice ?? "", StringComparison.Ordinal);
        IReadOnlyList<PointerMark> analystOnly = PointerMarks.Build(
            "",
            manual.Notice,
            ElliottWaveAnalyzer.Run(impulse, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute)).Swings,
            [],
            false,
            null,
            null,
            null,
            null,
            null,
            null);
        Assert.DoesNotContain(analystOnly, mark => mark.Name == "Pin");

        Bar[] forceBars = HoldPoints([100, 104, 103, 107, 106, 111, 110, 116]);
        var forceRequest = new AnalysisRequest(2, 5, 50, 5, 1);
        var cache = new AnalysisCache();
        cache.OnBarClose(forceBars, forceRequest with { ForcedPivotUtc = [forceBars[2].TimeUtc] }, "TEST", "1m");
        Assert.Contains(cache.RunSwings, swing => swing.TimeUtc == forceBars[2].TimeUtc && swing.Forced);
        IReadOnlyList<PointerMark> forcedMarks = PointerMarks.Build("", cache.Counts.Notice, cache.RunSwings, [], false, null, null, null, null, null, null);
        Assert.Contains(forcedMarks, mark => mark.Name == "Forced" && mark.TimeUtc == forceBars[2].TimeUtc);

        DateTime first = DateTime.UnixEpoch;
        DateTime middle = first.AddMinutes(1);
        DateTime later = first.AddMinutes(2);
        DateTime last = first.AddMinutes(3);
        Bar[] rejectBars =
        [
            new(0, first, 100, 100, 100, 100, 1),
            new(1, middle, 100, 101, 100, 101, 1),
            new(2, later, 101, 101, 99, 99, 1),
            new(3, last, 99, 130, 99, 130, 1),
        ];
        var rejectedCache = new AnalysisCache();
        rejectedCache.OnBarClose(rejectBars, new AnalysisRequest(3, 0.4, 50, 5, 1, ForcedPivotUtc: [middle]), "TEST", "1m");
        Assert.Contains("breaks alternation", rejectedCache.Counts.Notice ?? "", StringComparison.Ordinal);
        Assert.DoesNotContain(rejectedCache.RunSwings, swing => swing.TimeUtc == middle && swing.Forced);
        IReadOnlyList<PointerMark> rejectedMarks = PointerMarks.Build("", rejectedCache.Counts.Notice, rejectedCache.RunSwings, [], false, null, null, null, null, null, null);
        Assert.DoesNotContain(rejectedMarks, mark => mark.Name == "Forced");

        Bar[] holdBars = HoldPoints([100, 120, 110, 160, 145, 175]);
        var held = new AnalysisCache();
        held.OnBarClose(holdBars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute), "TEST", "1m");
        Assert.True(held.TryHoldShown("Primary", "TEST", "1m", holdBars[^1].TimeUtc));
        IReadOnlyList<DateTime> confirmedBefore = held.ConfirmedPivots.Select(swing => swing.TimeUtc).ToArray();
        held.OnBarClose(holdBars, new AnalysisRequest(2, 5, 50, 5, 1, ForcedPivotUtc: [forceBars[2].TimeUtc]), "TEST", "1m");
        Assert.NotNull(held.Counts.Held);
        Assert.NotEmpty(held.RunSwings);
        Assert.Equal(confirmedBefore, held.ConfirmedPivots.Select(swing => swing.TimeUtc).ToArray());

        string indicator = Indicator();
        int paint = indicator.IndexOf("DrawHover(graphics, converter, window, hoverLabels, hoverLines);", StringComparison.Ordinal);
        int reading = indicator.IndexOf("if (ShowChartReading)", paint, StringComparison.Ordinal);
        Assert.True(paint >= 0 && reading > paint);
        string marks = indicator[paint..reading];
        Assert.Contains("DrawPointerMarks", marks, StringComparison.Ordinal);
        Assert.DoesNotContain("Analyze", marks, StringComparison.Ordinal);
        Assert.Contains("PinnedOriginUtc", indicator, StringComparison.Ordinal);
        Assert.Contains("cache.RunSwings", indicator, StringComparison.Ordinal);
        Assert.Contains("PointerMarks.Build", indicator, StringComparison.Ordinal);
        Assert.DoesNotContain("ForcedPivotsUtc", marks, StringComparison.Ordinal);
        Assert.DoesNotContain("ConfirmedPivots", marks, StringComparison.Ordinal);
        string core = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "src", "ElliottWave.Core", "PointerMarks.cs")));
        Assert.Contains("Origin pinned at", core, StringComparison.Ordinal);
        Assert.Contains("swing.Forced", core, StringComparison.Ordinal);
        Assert.Contains("pinnedOriginUtc", core, StringComparison.Ordinal);

        int hover = indicator.IndexOf("private void DrawHover(", StringComparison.Ordinal);
        int hoverEnd = indicator.IndexOf("private void DrawHoverPlate", hover, StringComparison.Ordinal);
        Assert.True(hover >= 0 && hoverEnd > hover);
        string hoverBlock = indicator[hover..hoverEnd];
        Assert.DoesNotContain("PointerMark", hoverBlock, StringComparison.Ordinal);
        Assert.Contains("HoverHitTest.Find(hoverX, hoverY, labels, lines)", hoverBlock, StringComparison.Ordinal);
        Assert.Contains("hoverLabels.Add", indicator, StringComparison.Ordinal);
        Assert.Contains("hoverLines.Add", indicator, StringComparison.Ordinal);
    }

    private static ManualPivot[] AnalystPivots(Bar[] bars) =>
    [
        new(bars[0].TimeUtc, SwingKind.Low),
        new(bars[1].TimeUtc, SwingKind.High),
        new(bars[2].TimeUtc, SwingKind.Low),
        new(bars[3].TimeUtc, SwingKind.High),
        new(bars[4].TimeUtc, SwingKind.Low),
        new(bars[5].TimeUtc, SwingKind.High),
    ];

    private static Bar[] Points(double[] prices)
    {
        var bars = new Bar[prices.Length];
        for (int i = 0; i < prices.Length; i++)
            bars[i] = Bar.Point(i, prices[i]);
        return bars;
    }

    private static Bar[] HoldPoints(double[] prices)
    {
        var bars = new Bar[prices.Length];
        DateTime time = new(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc);
        for (int i = 0; i < prices.Length; i++)
        {
            bars[i] = new Bar(i, time, prices[i], prices[i], prices[i], prices[i], 1);
            time = time.AddMinutes(1);
        }

        return bars;
    }

    private static string Indicator() =>
        File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ElliottWave.Quantower", "ElliottWaveIndicator.cs")));
}
