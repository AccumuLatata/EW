using Xunit;

namespace ElliottWave.Tests;

public class ClusterTests
{
    [Fact]
    public void Clusters_merge_within_tolerance()
    {
        Bar[] bars = Bars(16);
        double atr = 10;
        double tick = 0.01;
        double tolerance = ConsensusClusters.Tolerance(tick, atr);
        Assert.Equal(1, tolerance);

        Pattern nearA = Count(bars, 180, WaveDirection.Bullish, 0);
        Pattern nearB = Count(bars, 180.05, WaveDirection.Bullish, 1);
        Pattern farA = Count(bars, 200, WaveDirection.Bullish, 2);
        Pattern farB = Count(bars, 202, WaveDirection.Bullish, 3);
        CountSet near = Lattice(nearA, nearB);
        CountSet far = Lattice(farA, farB);

        IReadOnlyList<VisitCluster> merged = ConsensusClusters.Build(near, atr, tick, bars);
        IReadOnlyList<VisitCluster> split = ConsensusClusters.Build(far, atr, tick, bars);
        Assert.Single(merged);
        Assert.Equal(2, split.Count);
        Assert.Equal(180, merged[0].PriceLow);
        Assert.Equal(180.05, merged[0].PriceHigh);

        ChartScene selected = SceneBuilder.Build(
            nearA,
            new SceneOptions(false, false, false, ShowTargets: true),
            latestAtr: atr,
            counts: near,
            bars: bars,
            tickSize: tick);
        Assert.DoesNotContain(selected.Lines, line => line.Cluster);
        Assert.Contains(selected.Lines, line => line.Kind == StrokeKind.Target && !line.Cluster);

        ChartScene clusters = SceneBuilder.Build(
            nearA,
            new SceneOptions(false, false, false, Targets: TargetMode.Clusters),
            latestAtr: atr,
            counts: near,
            bars: bars,
            tickSize: tick);
        Assert.Single(clusters.Lines, line => line.Cluster);
        Assert.DoesNotContain(clusters.Lines, line => line.Kind == StrokeKind.Target && !line.Cluster);

        ChartScene both = SceneBuilder.Build(
            nearA,
            new SceneOptions(false, false, false, Targets: TargetMode.Both),
            latestAtr: atr,
            counts: near,
            bars: bars,
            tickSize: tick);
        Assert.Contains(both.Lines, line => line.Cluster);
        Assert.Contains(both.Lines, line => line.Kind == StrokeKind.Target && !line.Cluster);

        ChartScene hidden = SceneBuilder.Build(
            nearA,
            new SceneOptions(false, false, false),
            latestAtr: atr,
            counts: near,
            bars: bars,
            tickSize: tick);
        Assert.DoesNotContain(hidden.Lines, line => line.Kind == StrokeKind.Target);
        Assert.Equal(TargetMode.Off, new SceneOptions(false, false, false).TargetDisplay);

        Pattern chainA = Count(bars, 180, WaveDirection.Bullish, 0);
        Pattern chainB = Count(bars, 180.9, WaveDirection.Bullish, 1);
        Pattern chainC = Count(bars, 181.8, WaveDirection.Bullish, 2);
        IReadOnlyList<VisitCluster> chained = ConsensusClusters.Build(Lattice(chainA, chainB, chainC), atr, tick, bars);
        Assert.DoesNotContain(chained, cluster => cluster.PriceHigh - cluster.PriceLow > tolerance);

        Pattern untimedA = Count(bars, 180, WaveDirection.Bullish, 0) with { Fibs = [new FibEvidence("Wave 5 versus wave 1", bars[6].TimeUtc, bars[8].TimeUtc, 145, 180, 1, 1, 0)] };
        Pattern untimedB = Count(bars, 180.05, WaveDirection.Bullish, 1) with { Fibs = [new FibEvidence("Wave 5 versus wave 1", bars[6].TimeUtc, bars[8].TimeUtc, 145, 180.05, 1, 1, 0)] };
        Assert.False(VisitWindow.TryProject(untimedA, bars, out _, out _, out _));
        Assert.Single(ConsensusClusters.Build(Lattice(untimedA, untimedB), atr, tick, bars));

        Bar[] clean = new double[] { 100, 120, 110, 160, 145, 175 }.Select((price, index) =>
        {
            DateTime time = new DateTime(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc).AddMinutes(index);
            return new Bar(index, time, price, price, price, price, 1);
        }).ToArray();
        CountSet cleanCounts = ElliottWaveAnalyzer.Analyze(clean, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute));
        ChartScene cleanClusters = SceneBuilder.Build(
            cleanCounts.Primary,
            new SceneOptions(false, false, false, Targets: TargetMode.Clusters),
            counts: cleanCounts,
            bars: clean,
            latestAtr: 1);
        string[] labels = cleanClusters.Lines.Where(line => line.Cluster).Select(line => line.Label).ToArray();
        Assert.Equal(labels.Length, labels.Distinct(StringComparer.Ordinal).Count());

        Bar[] wide = Bars(20);
        Pattern timeA = Windowed(wide, 180, 6);
        Pattern timeB = Windowed(wide, 180.02, 9);
        Pattern timeC = Windowed(wide, 180.04, 12);
        Assert.True(VisitWindow.TryProject(timeA, wide, out _, out _, out int windowBars));
        Assert.True(windowBars >= 3);
        IReadOnlyList<VisitCluster> timed = ConsensusClusters.Build(Lattice(timeA, timeB, timeC), atr, tick, wide);
        Assert.True(timed.Count > 1);
        Assert.Equal(2, ConsensusClusters.Build(Lattice(timeA, timeC), atr, tick, wide).Count);
    }

    [Fact]
    public void Clusters_use_only_stored_targets()
    {
        Bar[] bars = Bars(16);
        Pattern upA = Count(bars, 180, WaveDirection.Bullish, 0);
        Pattern upB = Count(bars, 180.05, WaveDirection.Bullish, 1);
        Pattern down = Count(bars, 110, WaveDirection.Bearish, 2);
        CountSet counts = Lattice(upA, upB, down);
        double atr = 10;
        double tick = 0.01;

        HashSet<double> stored = [];
        foreach (LatticeMember member in counts.Members)
        {
            foreach (ChartLine target in SceneBuilder.Targets(member.Count, atr, bars))
            {
                stored.Add(Math.Min(target.Price1, target.Price2));
                stored.Add(Math.Max(target.Price1, target.Price2));
            }
        }

        IReadOnlyList<VisitCluster> clusters = ConsensusClusters.Build(counts, atr, tick, bars);
        Assert.Equal(2, clusters.Count);
        Assert.Contains(clusters, cluster => cluster.Direction == ImpliedTrend.Up);
        Assert.Contains(clusters, cluster => cluster.Direction == ImpliedTrend.Down);
        foreach (VisitCluster cluster in clusters)
        {
            Assert.True(IsStoredOrMidpoint(cluster.PriceLow, stored, cluster.StoredPrices));
            Assert.True(IsStoredOrMidpoint(cluster.PriceHigh, stored, cluster.StoredPrices));
            Assert.True(IsStoredOrMidpoint(cluster.Midpoint, stored, cluster.StoredPrices));
            foreach (double price in cluster.StoredPrices)
                Assert.Contains(price, stored);
        }
    }

    private static bool IsStoredOrMidpoint(double price, HashSet<double> stored, IReadOnlyList<double> clusterPrices)
    {
        if (stored.Contains(price) || clusterPrices.Contains(price))
            return true;
        for (int i = 0; i < clusterPrices.Count; i++)
        {
            for (int j = i + 1; j < clusterPrices.Count; j++)
            {
                if (Math.Abs(((clusterPrices[i] + clusterPrices[j]) / 2) - price) < 1e-9)
                    return true;
            }
        }

        return Math.Abs(clusterPrices.Average() - price) < 1e-9;
    }

    private static CountSet Lattice(params Pattern[] members) =>
        new(members[0], members.Length > 1 ? members[1] : null, Lattice: members.Select(LatticeMember.From).ToArray());

    private static Pattern Windowed(Bar[] bars, double target, int startBar)
    {
        int[] index = [startBar - 6, startBar - 4, startBar - 3, startBar - 1, startBar, startBar + 2];
        Swing[] pivots =
        [
            new(0, index[0], bars[index[0]].TimeUtc, 100, SwingKind.Low, false),
            new(1, index[1], bars[index[1]].TimeUtc, 120, SwingKind.High, false),
            new(2, index[2], bars[index[2]].TimeUtc, 110, SwingKind.Low, false),
            new(3, index[3], bars[index[3]].TimeUtc, 160, SwingKind.High, false),
            new(4, index[4], bars[index[4]].TimeUtc, 145, SwingKind.Low, false),
            new(5, index[5], bars[index[5]].TimeUtc, 170, SwingKind.High, true),
        ];
        return new Pattern(
            PatternFamily.Impulse,
            WaveDirection.Bullish,
            Degree.Minute,
            pivots,
            [],
            PatternPhase.Wave5,
            PivotStatus.Developing,
            false,
            70,
            70,
            145,
            "fixture",
            [new RuleCheck("fixture", true, true, "fixture")],
            [
                new FibEvidence("Time of waves 1 and 5", pivots[0].TimeUtc, pivots[5].TimeUtc, 100, target, 1.618, 1, 0),
                new FibEvidence("Wave 5 versus wave 1", pivots[4].TimeUtc, pivots[5].TimeUtc, 145, target, 1, 1, 0),
            ],
            []);
    }

    private static Pattern Count(Bar[] bars, double target, WaveDirection direction, int shift)
    {
        bool bullish = direction == WaveDirection.Bullish;
        Swing[] pivots =
        [
            new(0, 0, bars[0].TimeUtc, bullish ? 100 : 200, bullish ? SwingKind.Low : SwingKind.High, false),
            new(1, 2, bars[2].TimeUtc, bullish ? 120 : 180, bullish ? SwingKind.High : SwingKind.Low, false),
            new(2, 3, bars[3].TimeUtc, bullish ? 110 : 190, bullish ? SwingKind.Low : SwingKind.High, false),
            new(3, 5, bars[5].TimeUtc, bullish ? 160 : 140, bullish ? SwingKind.High : SwingKind.Low, false),
            new(4, 6, bars[6].TimeUtc, bullish ? 145 : 155, bullish ? SwingKind.Low : SwingKind.High, false),
            new(5, 8, bars[8].TimeUtc, bullish ? 170 : 130, bullish ? SwingKind.High : SwingKind.Low, true),
        ];
        return new Pattern(
            PatternFamily.Impulse,
            direction,
            Degree.Minute,
            pivots,
            [],
            PatternPhase.Wave5,
            PivotStatus.Developing,
            false,
            70 - shift,
            70 - shift,
            bullish ? 145 : 155,
            "fixture",
            [new RuleCheck("fixture", true, true, "fixture")],
            [
                new FibEvidence("Time of waves 1 and 5", pivots[0].TimeUtc, pivots[5].TimeUtc, pivots[0].Price, target, 1.618, 1, 0),
                new FibEvidence("Wave 5 versus wave 1", pivots[4].TimeUtc, pivots[5].TimeUtc, pivots[4].Price, target, 1, 1, 0),
            ],
            []);
    }

    private static Bar[] Bars(int count)
    {
        var bars = new Bar[count];
        DateTime time = new(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc);
        for (int i = 0; i < count; i++)
        {
            bars[i] = new Bar(i, time, 100 + i, 100 + i, 100 + i, 100 + i, 1);
            time = time.AddMinutes(1);
        }

        return bars;
    }
}
