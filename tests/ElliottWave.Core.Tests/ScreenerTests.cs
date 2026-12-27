using Xunit;

namespace ElliottWave.Tests;

[Collection("SharedCounts")]
public class ScreenerTests
{
    [Fact]
    public void Screener_reads_published_summary_only()
    {
        SharedCounts.Clear();
        Bar[] nested = Points(NestedImpulse);
        Bar[] clean = Points(CleanImpulse);
        var nestedCache = new AnalysisCache();
        var cleanCache = new AnalysisCache();
        nestedCache.OnBarClose(nested, Depth3(), "AAA", "1m");
        cleanCache.OnBarClose(clean, Depth1(), "BBB", "1m");
        int nestedCalls = nestedCache.AnalyzeCalls;
        int cleanCalls = cleanCache.AnalyzeCalls;
        SharedCounts.Publish("AAA", "1m", nestedCache.Counts, CountSlot.Primary, nestedCache.LastAtr, "0.##", nestedCache.LastPrice);
        SharedCounts.Publish("BBB", "1m", cleanCache.Counts, CountSlot.Primary, cleanCache.LastAtr, "0.##", cleanCache.LastPrice);

        DegreeSummaryRow nestedSummary = DegreeSummary.Rows(nestedCache.Counts, nestedCache.LastPrice, nestedCache.LastAtr)
            .First(row => row.Degree == nestedCache.Counts.Primary!.Degree);
        DegreeSummaryRow cleanSummary = DegreeSummary.Rows(cleanCache.Counts, cleanCache.LastPrice, cleanCache.LastAtr)
            .First(row => row.Degree == cleanCache.Counts.Primary!.Degree);

        IReadOnlyList<ScreenerRow> ranked = Screener.Rows("RewardRisk");
        Assert.Equal(2, ranked.Count);
        Assert.True(
            !double.IsFinite(ranked[0].RewardRisk) && !double.IsFinite(ranked[1].RewardRisk)
            || !double.IsFinite(ranked[1].RewardRisk)
            || ranked[0].RewardRisk >= ranked[1].RewardRisk);
        ScreenerRow aaa = Assert.Single(ranked, row => row.Symbol == "AAA");
        ScreenerRow bbb = Assert.Single(ranked, row => row.Symbol == "BBB");
        Assert.Equal(nestedSummary.Degree, aaa.Degree);
        Assert.Equal(nestedSummary.Trend, aaa.Trend);
        Assert.Equal(nestedSummary.CurrentWave, aaa.CurrentWave);
        Assert.Equal(nestedSummary.Agree + "/" + nestedSummary.DegreeCount, aaa.Agreement);
        Assert.Equal(nestedSummary.NearTarget, aaa.Target);
        Assert.Equal(nestedSummary.Exit, aaa.Exit);
        Assert.Equal(nestedSummary.RewardRisk, aaa.RewardRisk);
        Assert.Equal(cleanSummary.Degree, bbb.Degree);
        Assert.Equal(cleanSummary.Trend, bbb.Trend);
        Assert.Equal(cleanSummary.RewardRisk, bbb.RewardRisk);

        IReadOnlyList<ScreenerRow> byTrend = Screener.Rows("Trend");
        Assert.Equal(byTrend.Select(row => row.Trend).OrderBy(trend => trend, StringComparer.Ordinal), byTrend.Select(row => row.Trend));

        ScreenerRow missing = Screener.Empty("CCC", "1m");
        Assert.False(missing.Published);
        Assert.Equal("", missing.Degree);
        Assert.Equal("", missing.Trend);
        Assert.Equal("", missing.CurrentWave);
        Assert.False(double.IsFinite(missing.Target));
        Assert.DoesNotContain(Screener.Rows(), row => row.Symbol == "CCC");

        Assert.Equal(nestedCalls, nestedCache.AnalyzeCalls);
        Assert.Equal(cleanCalls, cleanCache.AnalyzeCalls);
    }

    private static AnalysisRequest Depth3() => new(3, 0.05, 400, 5, 3, Degree.Minute);

    private static AnalysisRequest Depth1() => new(3, 0.05, 400, 5, 1, Degree.Minute);

    private static readonly double[] NestedImpulse =
    [
        100, 130, 110, 170, 140, 190, 170, 180, 150, 180, 160, 250, 200, 300, 270, 285, 240, 280, 250, 360, 310, 400,
    ];

    private static readonly double[] CleanImpulse = [100, 120, 110, 160, 145, 175];

    private static Bar[] Points(double[] prices)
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
}
