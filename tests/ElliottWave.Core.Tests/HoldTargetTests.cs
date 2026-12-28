using Xunit;

namespace ElliottWave.Tests;

[Collection("SharedCounts")]
public class HoldTargetTests
{
    [Fact]
    public void Held_target_uses_the_held_count()
    {
        Bar[] prefix = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Assert.True(cache.TryHoldShown("Primary", "TEST", "1m", prefix[^1].TimeUtc));
        Assert.NotEmpty(SceneBuilder.Targets(cache.Counts.HeldPattern!, cache.LastAtr, cache.Bars));
        ChartScene heldScene = cache.Scene("Primary", Targets());
        ChartLine[] heldTargets = heldScene.Lines.Where(line => line.Kind == StrokeKind.Target && !line.Cluster).ToArray();
        Assert.NotEmpty(heldTargets);
        double heldLow = heldTargets.Min(line => Math.Min(line.Price1, line.Price2));
        double heldHigh = heldTargets.Max(line => Math.Max(line.Price1, line.Price2));
        IReadOnlyList<ChartLine> stored = SceneBuilder.Targets(cache.Counts.HeldPattern!, cache.LastAtr, cache.Bars);
        Assert.Equal(stored.Min(line => Math.Min(line.Price1, line.Price2)), heldLow);
        Assert.Equal(stored.Max(line => Math.Max(line.Price1, line.Price2)), heldHigh);

        int calls = cache.AnalyzeCalls;
        cache.Scene("Primary", Targets());
        Assert.Equal(calls, cache.AnalyzeCalls);

        cache.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");
        Assert.NotEqual(PatternFamily.Impulse, cache.Counts.Primary!.Family);
        ChartScene later = cache.Scene("Primary", Targets());
        ChartLine[] laterTargets = later.Lines.Where(line => line.Kind == StrokeKind.Target && !line.Cluster).ToArray();
        Assert.NotEmpty(laterTargets);
        IReadOnlyList<ChartLine> heldStored = SceneBuilder.Targets(cache.Counts.HeldPattern!, cache.LastAtr, cache.Bars);
        Assert.Equal(heldStored.Min(line => Math.Min(line.Price1, line.Price2)), laterTargets.Min(line => Math.Min(line.Price1, line.Price2)));
        Assert.Equal(heldStored.Max(line => Math.Max(line.Price1, line.Price2)), laterTargets.Max(line => Math.Max(line.Price1, line.Price2)));
    }

    [Fact]
    public void One_scenario_draws_no_cluster()
    {
        Bar[] bars = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(bars, Depth1(), "TEST", "1m");
        LatticeMember zigzag = cache.Counts.Members.First(item => item.Family == PatternFamily.Zigzag && item.Count.Origin.BarIndex == 2 && item.Count.End.BarIndex == 5);
        Assert.True(cache.TrySaveScenario(zigzag.Id, "TEST", "1m", bars[^1].TimeUtc));
        ChartScene one = cache.Scene("Primary", new SceneOptions(false, false, false, ShowInvalidation: false, Targets: TargetMode.Clusters));
        Assert.DoesNotContain(one.Lines, line => line.Cluster);

        Pattern lattice = LatticeImpulse(cache.Counts);
        Assert.True(cache.TrySaveScenario(LatticeMember.StableId(lattice), "TEST", "1m", bars[^1].TimeUtc));
        Assert.Equal(ImpliedTrend.Down, CountNarrative.NextWaveDirection(zigzag.Count));
        Assert.Equal(ImpliedTrend.Down, CountNarrative.NextWaveDirection(lattice));
        Assert.NotEqual(ElliottWave.Trend.Of(zigzag.Count), ElliottWave.Trend.Of(lattice));
        ChartScene two = cache.Scene("Primary", new SceneOptions(false, false, false, ShowInvalidation: false, Targets: TargetMode.Clusters));
        ChartLine[] clusters = two.Lines.Where(line => line.Cluster).ToArray();
        Assert.NotEmpty(clusters);
        Assert.All(clusters, line => Assert.Contains("saved scenarios", line.Label, StringComparison.Ordinal));

        Bar[] prefix = Points(CleanImpulse);
        var open = new AnalysisCache();
        open.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Assert.True(open.TryHoldShown("Primary", "TEST", "1m", prefix[^1].TimeUtc));
        Bar[] fifth = Points(HeldImpulse);
        open.OnBarClose(fifth, Depth1(), "TEST", "1m");
        Assert.Equal(PatternPhase.Wave5, open.Counts.HeldPattern!.Phase);
        Assert.Equal(ImpliedTrend.Up, CountNarrative.NextWaveDirection(open.Counts.HeldPattern));
        Assert.True(open.TrySaveScenario("Primary", "TEST", "1m", fifth[^1].TimeUtc));
        open.ReleaseHold();
        Bar[] later = Points([100, 120, 110, 160, 145, 175, 168, 182, 170, 195]);
        open.OnBarClose(later, Depth1(), "TEST", "1m");
        LatticeMember complete = open.Counts.Members.First(item => item.Id == "Impulse|Minuette|2|9|2,3,4,5,6,9");
        Assert.Equal(ImpliedTrend.Down, CountNarrative.NextWaveDirection(complete.Count));
        Assert.True(open.TrySaveScenario(complete.Id, "TEST", "1m", later[^1].TimeUtc));
        ChartScene split = open.Scene("Primary", new SceneOptions(false, false, false, ShowInvalidation: false, Targets: TargetMode.Clusters));
        Assert.DoesNotContain(split.Lines, line => line.Cluster);

        Bar[] nested = Points(NestedImpulse);
        var combinations = new AnalysisCache();
        combinations.OnBarClose(nested, Depth3(), "TEST", "1m");
        LatticeMember combo = combinations.Counts.Members.First(item => item.Id == "DoubleZigzag|Minuette|12|23|12,15,16,17,18,21,22,23");
        LatticeMember peer = combinations.Counts.Members.First(item => item.Id == "TripleZigzag|Minuette|8|23|8,9,10,11,12,15,16,17,18,21,22,23");
        IReadOnlyList<ChartLine> live = SceneBuilder.Targets(combo.Count, combinations.LastAtr, nested);
        Assert.NotEmpty(live);
        Assert.True(combinations.TrySaveScenario(combo.Id, "TEST", "1m", nested[^1].TimeUtc));
        Assert.True(combinations.TrySaveScenario(peer.Id, "TEST", "1m", nested[^1].TimeUtc));
        Pattern? restored = HeldPattern.Restore(combinations.Counts.Scenarios![0].Count, nested, combinations.LastTick, combinations.LastAtr);
        Assert.NotNull(restored);
        IReadOnlyList<ChartLine> stored = SceneBuilder.Targets(restored, combinations.LastAtr, nested);
        Assert.Equal(live.Min(line => Math.Min(line.Price1, line.Price2)), stored.Min(line => Math.Min(line.Price1, line.Price2)));
        Assert.Equal(live.Max(line => Math.Max(line.Price1, line.Price2)), stored.Max(line => Math.Max(line.Price1, line.Price2)));
        ChartScene combined = combinations.Scene("Primary", new SceneOptions(false, false, false, ShowInvalidation: false, Targets: TargetMode.Clusters));
        Assert.Contains(combined.Lines, line => line.Cluster && line.Label.Contains("saved scenarios", StringComparison.Ordinal));

        var frozenCombo = new AnalysisCache();
        frozenCombo.OnBarClose(nested, Depth3(), "TEST", "1m");
        LatticeMember frozenTriple = frozenCombo.Counts.Members.First(item => item.Id == "TripleZigzag|Minuette|0|23|0,1,2,3,8,9,10,11,12,17,18,23");
        IReadOnlyList<ChartLine> frozenTripleLive = SceneBuilder.Targets(frozenTriple.Count, frozenCombo.LastAtr, nested);
        Assert.NotEmpty(frozenTripleLive);
        Assert.True(frozenCombo.TrySaveScenario(frozenTriple.Id, "TEST", "1m", nested[^1].TimeUtc));
        frozenCombo.OnBarClose(Points([.. NestedImpulse, 310, 330]), Depth3(), "TEST", "1m");
        frozenCombo.SelectScenario(frozenCombo.Counts.Scenarios![0].Id);
        ChartLine[] tripleDrawn = frozenCombo.Scene("Primary", Targets()).Lines.Where(line => line.Kind == StrokeKind.Target && !line.Cluster).ToArray();
        Assert.Equal(frozenTripleLive.Min(line => Math.Min(line.Price1, line.Price2)), tripleDrawn.Min(line => Math.Min(line.Price1, line.Price2)));
        Assert.Equal(frozenTripleLive.Max(line => Math.Max(line.Price1, line.Price2)), tripleDrawn.Max(line => Math.Max(line.Price1, line.Price2)));
        Assert.Equal(frozenTripleLive.Min(line => line.Time1), tripleDrawn.Min(line => line.Time1));
        Assert.Equal(frozenTripleLive.Max(line => line.Time2), tripleDrawn.Max(line => line.Time2));

        double[] trianglePrefix = [100, 120, 110, 130, 125, 160, 150, 170, 155, 180, 165, 190, 175, 210, 200, 230, 215, 250, 240, 280];
        Bar[] triangleBars = Points(trianglePrefix);
        var triangle = new AnalysisCache();
        triangle.OnBarClose(triangleBars, Depth3(), "TEST", "1m");
        Assert.Equal(PatternFamily.BarrierTriangle, triangle.Counts.Primary!.Family);
        Assert.Empty(SceneBuilder.Targets(triangle.Counts.Primary, triangle.LastAtr, triangle.Bars));
        Assert.True(triangle.TrySaveScenario("Primary", "TEST", "1m", triangleBars[^1].TimeUtc));
        Assert.True(triangle.TryHoldShown("Primary", "TEST", "1m", triangleBars[^1].TimeUtc));
        triangle.OnBarClose(Points([.. trianglePrefix, 260, 300, 285, 320]), Depth3(), "TEST", "1m");
        Assert.Equal(HoldLabel.Complete, HoldLabel.Name(triangle.Counts));
        Assert.Equal(110, triangle.Counts.HeldPattern!.InvalidationPrice);
        Assert.DoesNotContain(triangle.Scene("Primary", Targets()).Lines, line => line.Kind == StrokeKind.Target && !line.Cluster);
        triangle.SelectScenario(triangle.Counts.Scenarios![0].Id);
        Assert.DoesNotContain(triangle.Scene("Primary", Targets()).Lines, line => line.Kind == StrokeKind.Target && !line.Cluster);
        DegreeSummaryRow triangleSummary = DegreeSummary.Rows(triangle.Counts, triangle.LastPrice, triangle.LastAtr)
            .First(row => row.Degree == triangle.Counts.HeldPattern.Degree);
        Assert.False(double.IsFinite(triangleSummary.NearTarget));

        double[] confirmedTriangle = [.. trianglePrefix, 260];
        Bar[] confirmedBars = Points(confirmedTriangle);
        var frozenThrust = new AnalysisCache();
        frozenThrust.OnBarClose(confirmedBars, Depth3(), "TEST", "1m");
        IReadOnlyList<ChartLine> thrustLive = SceneBuilder.Targets(frozenThrust.Counts.Primary!, frozenThrust.LastAtr, frozenThrust.Bars);
        Assert.Contains(thrustLive, line => line.Label.StartsWith("Triangle thrust", StringComparison.Ordinal));
        Assert.True(frozenThrust.TrySaveScenario("Primary", "TEST", "1m", confirmedBars[^1].TimeUtc));
        frozenThrust.OnBarClose(Points([.. confirmedTriangle, 300, 285, 320]), Depth3(), "TEST", "1m");
        frozenThrust.SelectScenario(frozenThrust.Counts.Scenarios![0].Id);
        ChartLine[] thrustDrawn = frozenThrust.Scene("Primary", Targets()).Lines.Where(line => line.Kind == StrokeKind.Target && !line.Cluster).ToArray();
        Assert.Equal(thrustLive.Min(line => Math.Min(line.Price1, line.Price2)), thrustDrawn.Min(line => Math.Min(line.Price1, line.Price2)));
        Assert.Equal(thrustLive.Max(line => Math.Max(line.Price1, line.Price2)), thrustDrawn.Max(line => Math.Max(line.Price1, line.Price2)));
        Assert.Equal(thrustLive.Min(line => line.Time1), thrustDrawn.Min(line => line.Time1));
        Assert.Equal(thrustLive.Max(line => line.Time2), thrustDrawn.Max(line => line.Time2));

        var quiet = new AnalysisCache();
        quiet.OnBarClose(Points(CleanImpulse), Depth1(), "TEST", "1m");
        Assert.True(quiet.TryHoldShown("Impulse|Minuette|0|5|0,1,2,3,4,5", "TEST", "1m", quiet.Bars[^1].TimeUtc));
        quiet.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");
        ChartLine[] quietBefore = quiet.Scene("Primary", Targets()).Lines.Where(line => line.Kind == StrokeKind.Target && !line.Cluster).ToArray();
        Assert.NotEmpty(quietBefore);
        quiet.OnBarClose(Points([100, 120, 110, 160, 145, 175, 168, 182, 182, 182, 182, 182, 182, 182, 182, 182, 182]), Depth1(), "TEST", "1m");
        Assert.Equal(HoldLabel.Complete, HoldLabel.Name(quiet.Counts));
        ChartLine[] quietAfter = quiet.Scene("Primary", Targets()).Lines.Where(line => line.Kind == StrokeKind.Target && !line.Cluster).ToArray();
        Assert.Equal(quietBefore.Min(line => Math.Min(line.Price1, line.Price2)), quietAfter.Min(line => Math.Min(line.Price1, line.Price2)));
        Assert.Equal(quietBefore.Max(line => Math.Max(line.Price1, line.Price2)), quietAfter.Max(line => Math.Max(line.Price1, line.Price2)));
        DegreeSummaryRow quietSummary = DegreeSummary.Rows(quiet.Counts, quiet.LastPrice, quiet.LastAtr)
            .First(row => row.Degree == quiet.Counts.HeldPattern!.Degree);
        Assert.True(double.IsFinite(quietSummary.NearTarget));

        var invalidated = new AnalysisCache();
        invalidated.OnBarClose(Points(CleanImpulse), Depth1(), "TEST", "1m");
        Assert.True(invalidated.TrySaveScenario("Impulse|Minuette|0|5|0,1,2,3,4,5", "TEST", "1m", invalidated.Bars[^1].TimeUtc));
        invalidated.OnBarClose(Points([100, 120, 110, 160, 145, 175, 168, 182, 119]), Depth1(), "TEST", "1m");
        Assert.True(invalidated.Counts.Scenarios![0].Invalidated);
        invalidated.SelectScenario(invalidated.Counts.Scenarios[0].Id);
        Assert.False(invalidated.TryHoldShown("Primary", "TEST", "1m", invalidated.Bars[^1].TimeUtc));
        Assert.Equal("That scenario is invalidated.", invalidated.HoldNotice);
        Assert.Null(invalidated.Counts.Held);
        Assert.False(invalidated.Counts.Scenarios![0].Held);

        var resaved = new AnalysisCache();
        resaved.OnBarClose(Points(CleanImpulse), Depth1(), "TEST", "1m");
        Assert.True(resaved.TryHoldShown("Impulse|Minuette|0|5|0,1,2,3,4,5", "TEST", "1m", resaved.Bars[^1].TimeUtc));
        resaved.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");
        ChartLine[] heldZone = resaved.Scene("Primary", Targets()).Lines.Where(line => line.Kind == StrokeKind.Target && !line.Cluster).ToArray();
        Assert.True(resaved.TrySaveScenario("Primary", "TEST", "1m", resaved.Bars[^1].TimeUtc));
        resaved.ReleaseHold();
        resaved.SelectScenario(resaved.Counts.Scenarios![0].Id);
        ChartLine[] savedZone = resaved.Scene("Primary", Targets()).Lines.Where(line => line.Kind == StrokeKind.Target && !line.Cluster).ToArray();
        Assert.Equal(heldZone.Min(line => Math.Min(line.Price1, line.Price2)), savedZone.Min(line => Math.Min(line.Price1, line.Price2)));
        Assert.Equal(heldZone.Max(line => Math.Max(line.Price1, line.Price2)), savedZone.Max(line => Math.Max(line.Price1, line.Price2)));
        Assert.Equal(heldZone.Min(line => line.Time1), savedZone.Min(line => line.Time1));
        Assert.Equal(heldZone.Max(line => line.Time2), savedZone.Max(line => line.Time2));

        Bar[] three = Points([100, 140, 90, 130, 80, 150, 100, 160, 120]);
        var openCombo = new AnalysisCache();
        openCombo.OnBarClose(three, Depth1(), "TEST", "1m");
        LatticeMember unfinished = openCombo.Counts.Members.First(item => item.Id == "DoubleThree|Minuette|3|8|3,4,5,6,7,8");
        Assert.Equal("Next: wave B of the unfinished last leg.", CountNarrative.NextWaveSentence(unfinished.Count));
        Assert.Equal(ImpliedTrend.Up, CountNarrative.NextWaveDirection(unfinished.Count));

        LatticeMember openZigzag = openCombo.Counts.Members.First(item => item.Id == "DoubleZigzag|Minuette|4|8|4,5,6,7,8");
        LatticeMember diagonal = openCombo.Counts.Members.First(item => item.Id == "ContractingDiagonal|Minuette|4|8|4,5,6,7,8");
        IReadOnlyList<ChartLine> openLive = SceneBuilder.Targets(openZigzag.Count, openCombo.LastAtr, three);
        Assert.NotEmpty(openLive);
        Assert.True(openCombo.TrySaveScenario(openZigzag.Id, "TEST", "1m", three[^1].TimeUtc));
        Assert.True(openCombo.TrySaveScenario(diagonal.Id, "TEST", "1m", three[^1].TimeUtc));
        Pattern? openRestored = HeldPattern.Restore(openCombo.Counts.Scenarios![0].Count, three, openCombo.LastTick, openCombo.LastAtr);
        Assert.NotNull(openRestored);
        IReadOnlyList<ChartLine> openStored = SceneBuilder.Targets(openRestored, openCombo.LastAtr, three);
        Assert.Equal(openLive.Min(line => Math.Min(line.Price1, line.Price2)), openStored.Min(line => Math.Min(line.Price1, line.Price2)));
        ChartScene openClusters = openCombo.Scene("Primary", new SceneOptions(false, false, false, ShowInvalidation: false, Targets: TargetMode.Clusters));
        Assert.Contains(openClusters.Lines, line => line.Cluster && line.Label.Contains("saved scenarios", StringComparison.Ordinal));

        Bar[] twelve = Points([100, 120, 110, 130, 125, 160, 150, 170, 155, 180, 165, 190]);
        var triple = new AnalysisCache();
        triple.OnBarClose(twelve, Depth3(), "TEST", "1m");
        LatticeMember tripleZigzag = triple.Counts.Members.First(item => item.Id == "TripleZigzag|Minuette|0|11|0,1,2,3,4,5,6,7,8,9,10,11");
        LatticeMember doubleZigzag = triple.Counts.Members.First(item => item.Id == "DoubleZigzag|Minuette|0|11|0,1,2,3,8,9,10,11");
        IReadOnlyList<ChartLine> tripleLive = SceneBuilder.Targets(tripleZigzag.Count, triple.LastAtr, twelve);
        Assert.True(triple.TrySaveScenario(tripleZigzag.Id, "TEST", "1m", twelve[^1].TimeUtc));
        Assert.True(triple.TrySaveScenario(doubleZigzag.Id, "TEST", "1m", twelve[^1].TimeUtc));
        Pattern? tripleRestored = HeldPattern.Restore(triple.Counts.Scenarios![0].Count, twelve, triple.LastTick, triple.LastAtr);
        Assert.NotNull(tripleRestored);
        IReadOnlyList<ChartLine> tripleStored = SceneBuilder.Targets(tripleRestored, triple.LastAtr, twelve);
        Assert.Equal(tripleLive.Min(line => Math.Min(line.Price1, line.Price2)), tripleStored.Min(line => Math.Min(line.Price1, line.Price2)));
        Assert.Equal(tripleLive.Max(line => Math.Max(line.Price1, line.Price2)), tripleStored.Max(line => Math.Max(line.Price1, line.Price2)));
        ChartScene tripleClusters = triple.Scene("Primary", new SceneOptions(false, false, false, ShowInvalidation: false, Targets: TargetMode.Clusters));
        Assert.Contains(tripleClusters.Lines, line => line.Cluster && line.Label.Contains("saved scenarios", StringComparison.Ordinal));

        Bar[] sideways = Points([100, 80, 95, 85, 98, 88, 96, 86, 99, 89, 97]);
        var sidewaysCache = new AnalysisCache();
        sidewaysCache.OnBarClose(sideways, Depth3(), "TEST", "1m");
        LatticeMember doubleThree = sidewaysCache.Counts.Members.First(item => item.Id == "DoubleThree|Subminuette|1|10|1,2,3,4,7,8,9,10");
        LatticeMember nearby = sidewaysCache.Counts.Members.First(item => item.Id == "DoubleZigzag|Subminuette|3|10|3,4,5,6,7,8,9,10");
        IReadOnlyList<ChartLine> threeLive = SceneBuilder.Targets(doubleThree.Count, sidewaysCache.LastAtr, sideways);
        Assert.NotEmpty(threeLive);
        Assert.True(sidewaysCache.TrySaveScenario(doubleThree.Id, "TEST", "1m", sideways[^1].TimeUtc));
        Pattern? threeRestored = HeldPattern.Restore(sidewaysCache.Counts.Scenarios![0].Count, sideways, sidewaysCache.LastTick, sidewaysCache.LastAtr);
        Assert.NotNull(threeRestored);
        IReadOnlyList<ChartLine> threeStored = SceneBuilder.Targets(threeRestored, sidewaysCache.LastAtr, sideways);
        Assert.Equal(threeLive.Min(line => Math.Min(line.Price1, line.Price2)), threeStored.Min(line => Math.Min(line.Price1, line.Price2)));
        Assert.Equal(threeLive.Max(line => Math.Max(line.Price1, line.Price2)), threeStored.Max(line => Math.Max(line.Price1, line.Price2)));
        Assert.True(sidewaysCache.TrySaveScenario(nearby.Id, "TEST", "1m", sideways[^1].TimeUtc));
        ChartScene threeClusters = sidewaysCache.Scene("Primary", new SceneOptions(false, false, false, ShowInvalidation: false, Targets: TargetMode.Clusters));
        Assert.DoesNotContain(threeClusters.Lines, line => line.Cluster);

        Bar[] developing = Points([100, 120, 110, 130, 125, 160, 150, 170, 155, 180]);
        var openWave = new AnalysisCache();
        openWave.OnBarClose(developing, Depth2(), "TEST", "1m");
        LatticeMember finished = openWave.Counts.Members.First(item => item.Id == "DoubleZigzag|Minuette|0|9|0,1,2,3,4,5,6,9");
        LatticeMember unfinishedWave = openWave.Counts.Members.First(item => item.Id == "DoubleZigzag|Minuette|4|9|4,5,6,7,8,9");
        Assert.Empty(SceneBuilder.Targets(unfinishedWave.Count, openWave.LastAtr, developing));
        Assert.True(openWave.TrySaveScenario(finished.Id, "TEST", "1m", developing[^1].TimeUtc));
        Assert.True(openWave.TrySaveScenario(unfinishedWave.Id, "TEST", "1m", developing[^1].TimeUtc));
        Pattern? unfinishedRestored = HeldPattern.Restore(openWave.Counts.Scenarios![1].Count, developing, openWave.LastTick, openWave.LastAtr);
        Assert.NotNull(unfinishedRestored);
        Assert.Empty(SceneBuilder.Targets(unfinishedRestored, openWave.LastAtr, developing));
        ChartScene invented = openWave.Scene("Primary", new SceneOptions(false, false, false, ShowInvalidation: false, Targets: TargetMode.Clusters));
        Assert.DoesNotContain(invented.Lines, line => line.Cluster);

        Bar[] early = Points([100, 120, 110, 130, 125, 160, 150]);
        var earlyCache = new AnalysisCache();
        earlyCache.OnBarClose(early, Depth2(), "TEST", "1m");
        LatticeMember earlyZigzag = earlyCache.Counts.Members.First(item => item.Id == "DoubleZigzag|Minuette|2|6|2,3,4,5,6");
        LatticeMember earlyThree = earlyCache.Counts.Members.First(item => item.Id == "DoubleThree|Micro|1|6|1,2,3,4,5,6");
        Assert.Equal(CountNarrative.NextWaveDirection(earlyZigzag.Count), CountNarrative.NextWaveDirection(earlyThree.Count));
        Assert.True(earlyCache.TrySaveScenario(earlyZigzag.Id, "TEST", "1m", early[^1].TimeUtc));
        Assert.True(earlyCache.TrySaveScenario(earlyThree.Id, "TEST", "1m", early[^1].TimeUtc));
        AssertKept(earlyZigzag.Count, earlyCache, early);
        AssertKept(earlyThree.Count, earlyCache, early);
        ChartScene keptClusters = earlyCache.Scene("Primary", new SceneOptions(false, false, false, ShowInvalidation: false, Targets: TargetMode.Clusters));
        Assert.Contains(keptClusters.Lines, line => line.Cluster && line.Label.Contains("saved scenarios", StringComparison.Ordinal));

        LatticeMember shown = earlyCache.Counts.Members.First(item => item.Id == "DoubleZigzag|Minuette|0|6|0,1,2,3,4,5,6");
        var shownCache = new AnalysisCache();
        shownCache.OnBarClose(early, Depth2(), "TEST", "1m");
        Assert.True(shownCache.TrySaveScenario(shown.Id, "TEST", "1m", early[^1].TimeUtc));
        shownCache.SelectScenario(shownCache.Counts.Scenarios![0].Id);
        ChartScene selected = shownCache.Scene("Primary", new SceneOptions(false, false, false, ShowInvalidation: false, Targets: TargetMode.Selected));
        IReadOnlyList<ChartLine> shownLive = SceneBuilder.Targets(shown.Count, shownCache.LastAtr, early);
        ChartLine[] shownDrawn = selected.Lines.Where(line => line.Kind == StrokeKind.Target && !line.Cluster).ToArray();
        Assert.Equal(shownLive.Min(line => Math.Min(line.Price1, line.Price2)), shownDrawn.Min(line => Math.Min(line.Price1, line.Price2)));
        Assert.Equal(shownLive.Max(line => Math.Max(line.Price1, line.Price2)), shownDrawn.Max(line => Math.Max(line.Price1, line.Price2)));

        Bar[] holdPrefix = Points(CleanImpulse);
        var updated = new AnalysisCache();
        updated.OnBarClose(holdPrefix, Depth1(), "TEST", "1m");
        Assert.True(updated.TrySaveScenario("Primary", "TEST", "1m", holdPrefix[^1].TimeUtc));
        LatticeMember heldDiagonal = updated.Counts.Members.First(item => item.Id == "ContractingDiagonal|Minuette|2|5|2,3,4,5");
        Assert.True(updated.TrySaveScenario(heldDiagonal.Id, "TEST", "1m", holdPrefix[^1].TimeUtc));
        Assert.True(updated.TryHoldShown("Primary", "TEST", "1m", holdPrefix[^1].TimeUtc));
        updated.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");
        Assert.Equal(PatternPhase.Wave5, updated.Counts.HeldPattern!.Phase);
        Scenario heldScenario = updated.Counts.Scenarios!.First(item => item.Held);
        Assert.Equal(updated.Counts.Held!.Phase, heldScenario.Count.Phase);
        Assert.Equal(updated.Counts.Held.Tree.Pivots, heldScenario.Count.Tree.Pivots);
        IReadOnlyList<ChartLine> liveHeld = SceneBuilder.Targets(updated.Counts.HeldPattern, updated.LastAtr, updated.Bars);
        ChartScene both = updated.Scene("Primary", new SceneOptions(false, false, false, ShowInvalidation: false, Targets: TargetMode.Both));
        ChartLine[] heldClusters = both.Lines.Where(line => line.Cluster).ToArray();
        Assert.DoesNotContain(heldClusters, line => line.Label.Contains("175.9", StringComparison.Ordinal));
        Assert.Equal(liveHeld.Min(line => Math.Min(line.Price1, line.Price2)), both.Lines.Where(line => line.Kind == StrokeKind.Target && !line.Cluster).Min(line => Math.Min(line.Price1, line.Price2)));
        updated.ReleaseHold();
        Assert.Equal(heldScenario.Count.Phase, updated.Counts.Scenarios!.First(item => item.Id == heldScenario.Id).Count.Phase);
        Assert.Equal(heldScenario.Count.Tree.Pivots, updated.Counts.Scenarios!.First(item => item.Id == heldScenario.Id).Count.Tree.Pivots);
        updated.SelectScenario(heldScenario.Id);
        Assert.Equal(heldScenario.Count.Phase, updated.Counts.ScenarioPattern!.Phase);

        Bar[] freezePrefix = Points(CleanImpulse);
        var frozen = new AnalysisCache();
        frozen.OnBarClose(freezePrefix, Depth1(), "TEST", "1m");
        Pattern frozenLattice = LatticeImpulse(frozen.Counts);
        IReadOnlyList<ChartLine> heldLive = SceneBuilder.Targets(frozenLattice, frozen.LastAtr, freezePrefix);
        Assert.True(frozen.TryHoldShown(LatticeMember.StableId(frozenLattice), "TEST", "1m", freezePrefix[^1].TimeUtc));
        frozen.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");
        Assert.False(frozen.HoldEnded);
        Assert.Equal(frozenLattice.Pivots.Select(pivot => pivot.Price), frozen.Counts.HeldPattern!.Pivots.Select(pivot => pivot.Price));
        ChartScene frozenScene = frozen.Scene("Primary", Targets());
        ChartLine[] frozenTargets = frozenScene.Lines.Where(line => line.Kind == StrokeKind.Target && !line.Cluster).ToArray();
        Assert.Equal(heldLive.Min(line => Math.Min(line.Price1, line.Price2)), frozenTargets.Min(line => Math.Min(line.Price1, line.Price2)));
        Assert.Equal(heldLive.Max(line => Math.Max(line.Price1, line.Price2)), frozenTargets.Max(line => Math.Max(line.Price1, line.Price2)));
        Assert.Equal(heldLive.Min(line => line.Time1), frozenTargets.Min(line => line.Time1));
        Assert.Equal(heldLive.Max(line => line.Time2), frozenTargets.Max(line => line.Time2));
        Assert.Equal(HoldLabel.Complete, HoldLabel.Name(frozen.Counts));
        Assert.Equal(100, frozen.Counts.HeldPattern!.InvalidationPrice);

        var saved = new AnalysisCache();
        saved.OnBarClose(freezePrefix, Depth1(), "TEST", "1m");
        LatticeMember frozenZigzag = saved.Counts.Members.First(item => item.Family == PatternFamily.Zigzag && item.Count.Origin.BarIndex == 2 && item.Count.End.BarIndex == 5);
        Assert.True(saved.TrySaveScenario(frozenZigzag.Id, "TEST", "1m", freezePrefix[^1].TimeUtc));
        Assert.True(saved.TrySaveScenario(LatticeMember.StableId(frozenLattice), "TEST", "1m", freezePrefix[^1].TimeUtc));
        saved.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");
        ChartScene laterClusters = saved.Scene("Primary", new SceneOptions(false, false, false, ShowInvalidation: false, Targets: TargetMode.Clusters));
        Assert.Contains(laterClusters.Lines, line => line.Cluster && line.Label.Contains("saved scenarios", StringComparison.Ordinal));
        saved.SelectScenario(saved.Counts.Scenarios![0].Id);
        ChartScene savedScene = saved.Scene("Primary", Targets());
        IReadOnlyList<ChartLine> zigzagLive = SceneBuilder.Targets(frozenZigzag.Count, saved.LastAtr, freezePrefix);
        ChartLine[] savedDrawn = savedScene.Lines.Where(line => line.Kind == StrokeKind.Target && !line.Cluster).ToArray();
        Assert.Equal(zigzagLive.Min(line => Math.Min(line.Price1, line.Price2)), savedDrawn.Min(line => Math.Min(line.Price1, line.Price2)));
        Assert.Equal(zigzagLive.Min(line => line.Time1), savedDrawn.Min(line => line.Time1));
        Assert.Equal(zigzagLive.Max(line => line.Time2), savedDrawn.Max(line => line.Time2));

        var laterHold = new AnalysisCache();
        laterHold.OnBarClose(freezePrefix, Depth1(), "TEST", "1m");
        Assert.True(laterHold.TrySaveScenario(LatticeMember.StableId(frozenLattice), "TEST", "1m", freezePrefix[^1].TimeUtc));
        Assert.True(laterHold.TrySaveScenario(frozenZigzag.Id, "TEST", "1m", freezePrefix[^1].TimeUtc));
        laterHold.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");
        string latticeId = laterHold.Counts.Scenarios!.First(item => item.Count.Family == PatternFamily.Impulse).Id;
        Assert.True(laterHold.TryHoldScenario(latticeId, laterHold.Bars[^1].TimeUtc));
        Assert.True(HeldCount.TryParse(laterHold.Counts.Held!.ToText(), out HeldCount? reloaded));
        Assert.Equal(freezePrefix[^1].TimeUtc, reloaded!.VisitTimeUtc);
        ChartLine[] laterHeld = laterHold.Scene("Primary", Targets()).Lines.Where(line => line.Kind == StrokeKind.Target && !line.Cluster).ToArray();
        Assert.Equal(heldLive.Min(line => Math.Min(line.Price1, line.Price2)), laterHeld.Min(line => Math.Min(line.Price1, line.Price2)));
        Assert.Equal(heldLive.Max(line => Math.Max(line.Price1, line.Price2)), laterHeld.Max(line => Math.Max(line.Price1, line.Price2)));
        Assert.Equal(heldLive.Min(line => line.Time1), laterHeld.Min(line => line.Time1));
        Assert.Equal(heldLive.Max(line => line.Time2), laterHeld.Max(line => line.Time2));

        var shownHold = new AnalysisCache();
        shownHold.OnBarClose(freezePrefix, Depth1(), "TEST", "1m");
        Assert.True(shownHold.TrySaveScenario(frozenZigzag.Id, "TEST", "1m", freezePrefix[^1].TimeUtc));
        shownHold.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");
        shownHold.SelectScenario(shownHold.Counts.Scenarios![0].Id);
        Assert.True(shownHold.TryHoldShown("Primary", "TEST", "1m", shownHold.Bars[^1].TimeUtc));
        ChartLine[] zigzagHeld = shownHold.Scene("Primary", Targets()).Lines.Where(line => line.Kind == StrokeKind.Target && !line.Cluster).ToArray();
        Assert.NotEmpty(zigzagHeld);
        Assert.Equal(zigzagLive.Min(line => Math.Min(line.Price1, line.Price2)), zigzagHeld.Min(line => Math.Min(line.Price1, line.Price2)));
        Assert.Equal(zigzagLive.Max(line => Math.Max(line.Price1, line.Price2)), zigzagHeld.Max(line => Math.Max(line.Price1, line.Price2)));

        var laterDeveloping = new AnalysisCache();
        laterDeveloping.OnBarClose(freezePrefix, Depth1(), "TEST", "1m");
        Assert.True(laterDeveloping.TrySaveScenario("Primary", "TEST", "1m", freezePrefix[^1].TimeUtc));
        laterDeveloping.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");
        laterDeveloping.SelectScenario(laterDeveloping.Counts.Scenarios![0].Id);
        Assert.True(laterDeveloping.TryHoldShown("Primary", "TEST", "1m", laterDeveloping.Bars[^1].TimeUtc));
        Assert.True(laterDeveloping.Counts.Scenarios![0].Held);
        Assert.Equal(HoldLabel.Held, HoldLabel.Name(laterDeveloping.Counts));
        IReadOnlyList<ChartLine> liveZone = SceneBuilder.Targets(laterDeveloping.Counts.HeldPattern!, laterDeveloping.LastAtr, laterDeveloping.Bars);
        ChartLine[] liveDrawn = laterDeveloping.Scene("Primary", Targets()).Lines.Where(line => line.Kind == StrokeKind.Target && !line.Cluster).ToArray();
        Assert.Equal(liveZone.Min(line => Math.Min(line.Price1, line.Price2)), liveDrawn.Min(line => Math.Min(line.Price1, line.Price2)));
        Assert.Equal(liveZone.Max(line => Math.Max(line.Price1, line.Price2)), liveDrawn.Max(line => Math.Max(line.Price1, line.Price2)));
    }

    [Fact]
    public void Screener_names_a_held_count()
    {
        SharedCounts.Clear();
        Bar[] bars = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(bars, Depth1(), "TEST", "1m");
        SharedCounts.Publish("TEST", "1m", cache.Counts, CountSlot.Primary, cache.LastAtr, "0.##", cache.LastPrice);
        ScreenerRow proposal = Assert.Single(Screener.Rows());
        Assert.Equal(HoldLabel.Proposal, proposal.State);
        Assert.Contains(HoldLabel.Proposal, Screener.Format(proposal), StringComparison.Ordinal);

        Pattern lattice = LatticeImpulse(cache.Counts);
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", bars[^1].TimeUtc));
        SharedCounts.Publish("TEST", "1m", cache.Counts, CountSlot.Primary, cache.LastAtr, "0.##", cache.LastPrice);
        ScreenerRow held = Assert.Single(Screener.Rows());
        Assert.Equal(HoldLabel.Held, held.State);
        Assert.Contains(HoldLabel.Held, Screener.Format(held), StringComparison.Ordinal);
        DegreeSummaryRow summary = DegreeSummary.Rows(cache.Counts, cache.LastPrice, cache.LastAtr)
            .First(row => row.Degree == cache.Counts.HeldPattern!.Degree);
        Assert.Equal(HoldLabel.Held, summary.State);
        Assert.Equal(summary.CurrentWave, cache.Counts.HeldPattern!.Phase.ToString());
        Assert.Equal(cache.Counts.Members.Count(member => member.Degree == summary.Degree && member.Count.Phase.ToString() == summary.CurrentWave), summary.Agree);
        Assert.Equal(summary.NearTarget, held.Target);
        Assert.Equal(cache.Counts.HeldPattern!.InvalidationPrice, held.Exit);
        Assert.Contains(HoldLabel.Held, DegreeSummary.Format(summary, "0.##"), StringComparison.Ordinal);

        var advanced = new AnalysisCache();
        advanced.OnBarClose(bars, Depth1(), "TEST", "1m");
        Assert.True(advanced.TryHoldShown("Primary", "TEST", "1m", bars[^1].TimeUtc));
        advanced.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");
        Assert.Equal(PatternPhase.Wave5, advanced.Counts.HeldPattern!.Phase);
        DegreeSummaryRow advancedSummary = DegreeSummary.Rows(advanced.Counts, advanced.LastPrice, advanced.LastAtr)
            .First(row => row.Degree == advanced.Counts.HeldPattern.Degree);
        Assert.Equal("Wave5", advancedSummary.CurrentWave);
        Assert.Equal(advanced.Counts.Members.Count(member => member.Degree == advancedSummary.Degree && member.Count.Phase == PatternPhase.Wave5), advancedSummary.Agree);
        SharedCounts.Publish("TEST", "1m", advanced.Counts, CountSlot.Primary, advanced.LastAtr, "0.##", advanced.LastPrice);
        ScreenerRow advancedRow = Assert.Single(Screener.Rows());
        Assert.Equal(advancedSummary.Agree + "/" + advancedSummary.DegreeCount, advancedRow.Agreement);

        SharedCounts.Clear();
        Bar[] minute = Points([100, 280, 200, 520, 400, 700]);
        var other = new AnalysisCache();
        other.OnBarClose(minute, Depth1(), "TEST", "1m");
        LatticeMember minor = other.Counts.Members.First(item => item.Id == "Zigzag|Minor|0|5|0,3,4,5");
        Assert.True(other.TryHoldShown(minor.Id, "TEST", "1m", minute[^1].TimeUtc));
        Assert.Equal("Minor", other.Counts.HeldPattern!.Degree);
        Assert.NotEqual(other.Counts.Primary!.Degree, other.Counts.HeldPattern.Degree);
        SharedCounts.Publish("TEST", "1m", other.Counts, CountSlot.Primary, other.LastAtr, "0.##", other.LastPrice);
        ScreenerRow minorHeld = Assert.Single(Screener.Rows());
        DegreeSummaryRow minorSummary = DegreeSummary.Rows(other.Counts, other.LastPrice, other.LastAtr)
            .First(row => row.Degree == other.Counts.HeldPattern.Degree);
        Assert.Equal(HoldLabel.Held, minorHeld.State);
        Assert.Equal("Minor", minorHeld.Degree);
        Assert.Equal(minorSummary.NearTarget, minorHeld.Target);
        Assert.Equal(other.Counts.HeldPattern.InvalidationPrice, minorHeld.Exit);

        var later = new List<Bar>(minute);
        double price = 670;
        DateTime time = minute[^1].TimeUtc.AddMinutes(1);
        for (int i = 0; i < 10; i++)
        {
            later.Add(new Bar(later.Count, time, price, price, price, price, 1));
            price += i % 2 == 0 ? -30 : 40;
            time = time.AddMinutes(1);
        }
        other.OnBarClose(later, Depth1(), "TEST", "1m");
        Assert.False(other.HoldEnded);
        Assert.Equal("Minor", other.Counts.HeldPattern!.Degree);
        Assert.DoesNotContain(other.Counts.Members, member => member.Degree == "Minor");
        IReadOnlyList<ChartLine> heldZone = SceneBuilder.Targets(other.Counts.HeldPattern, other.LastAtr, other.Bars);
        Assert.NotEmpty(heldZone);
        DegreeSummaryRow kept = DegreeSummary.Rows(other.Counts, other.LastPrice, other.LastAtr)
            .First(row => row.Degree == "Minor");
        Assert.Equal(heldZone.Min(line => Math.Min(line.Price1, line.Price2)), kept.NearTarget);
        Assert.Equal(other.Counts.HeldPattern.InvalidationPrice, kept.Exit);
        SharedCounts.Publish("TEST", "1m", other.Counts, CountSlot.Primary, other.LastAtr, "0.##", other.LastPrice);
        ScreenerRow keptRow = Assert.Single(Screener.Rows());
        Assert.Equal("Minor", keptRow.Degree);
        Assert.Equal(kept.NearTarget, keptRow.Target);
        Assert.Equal(kept.Exit, keptRow.Exit);

        SharedCounts.Clear();
        var scenarioHold = new AnalysisCache();
        scenarioHold.OnBarClose(minute, Depth1(), "TEST", "1m");
        Assert.True(scenarioHold.TrySaveScenario("Impulse|Minute|2|5|2,3,4,5", "TEST", "1m", minute[^1].TimeUtc));
        Assert.True(scenarioHold.TryHoldShown(minor.Id, "TEST", "1m", minute[^1].TimeUtc));
        scenarioHold.SelectScenario(scenarioHold.Counts.Scenarios![0].Id);
        SharedCounts.Publish("TEST", "1m", scenarioHold.Counts, CountSlot.Primary, scenarioHold.LastAtr, "0.##", scenarioHold.LastPrice);
        ScreenerRow scenarioRow = Assert.Single(Screener.Rows());
        Assert.Equal("Minor", scenarioRow.Degree);
        Assert.Equal(scenarioHold.Counts.HeldPattern!.InvalidationPrice, scenarioRow.Exit);
        IReadOnlyList<ChartLine> minorZone = SceneBuilder.Targets(scenarioHold.Counts.HeldPattern, scenarioHold.LastAtr, scenarioHold.Bars);
        Assert.Equal(minorZone.Min(line => Math.Min(line.Price1, line.Price2)), scenarioRow.Target);

        DateTime origin = cache.Counts.Held!.Tree.Pivots[0].TimeUtc;
        cache.OnBarClose(bars.Where(bar => bar.TimeUtc != origin).ToArray(), Depth1(), "TEST", "1m");
        Assert.True(cache.Counts.HoldNeedsReview);
        Assert.Null(cache.Counts.HeldPattern);
        SharedCounts.Publish("TEST", "1m", cache.Counts, CountSlot.Primary, cache.LastAtr, "0.##", cache.LastPrice);
        ScreenerRow review = Assert.Single(Screener.Rows());
        Assert.Equal(HoldLabel.Held, review.State);
        Assert.False(double.IsFinite(review.Target));
        Assert.False(double.IsFinite(review.Exit));
        DegreeSummaryRow reviewSummary = DegreeSummary.Rows(cache.Counts, cache.LastPrice, cache.LastAtr)
            .First(row => row.Degree == cache.Counts.Held!.Degree);
        Assert.False(double.IsFinite(reviewSummary.NearTarget));
        Assert.False(double.IsFinite(reviewSummary.Exit));
        ChartScene reviewScene = cache.Scene("Primary", Targets());
        Assert.DoesNotContain(reviewScene.Lines, line => line.Kind == StrokeKind.Target);
    }

    private static SceneOptions Targets() => new(false, false, false, ShowInvalidation: false, Targets: TargetMode.Selected);

    private static Pattern LatticeImpulse(CountSet counts)
    {
        LatticeMember? member = counts.Members.FirstOrDefault(item =>
            item.Family == PatternFamily.Impulse
            && item.Count.Pivots.Count == 6
            && item.Count.Origin.BarIndex == 0);
        Assert.NotNull(member);
        return member.Count;
    }

    private static void AssertKept(Pattern live, AnalysisCache cache, Bar[] bars)
    {
        Scenario saved = cache.Counts.Scenarios!.First(item =>
            item.Count.Family == live.Family
            && item.Count.Tree.Pivots[0].TimeUtc == live.Origin.TimeUtc
            && item.Count.Tree.Pivots[^1].TimeUtc == live.End.TimeUtc);
        Pattern? restored = HeldPattern.Restore(saved.Count, bars, cache.LastTick, cache.LastAtr);
        Assert.NotNull(restored);
        IReadOnlyList<ChartLine> expected = SceneBuilder.Targets(live, cache.LastAtr, bars);
        IReadOnlyList<ChartLine> actual = SceneBuilder.Targets(restored, cache.LastAtr, bars);
        Assert.Equal(expected.Count, actual.Count);
        if (expected.Count == 0)
            return;
        Assert.Equal(expected.Min(line => Math.Min(line.Price1, line.Price2)), actual.Min(line => Math.Min(line.Price1, line.Price2)));
        Assert.Equal(expected.Max(line => Math.Max(line.Price1, line.Price2)), actual.Max(line => Math.Max(line.Price1, line.Price2)));
    }

    private static AnalysisRequest Depth1() => new(3, 0.05, 400, 5, 1, Degree.Minute);

    private static AnalysisRequest Depth2() => new(3, 0.05, 400, 5, 2, Degree.Minute);

    private static AnalysisRequest Depth3() => new(3, 0.05, 400, 5, 3, Degree.Minute);

    private static readonly double[] NestedImpulse =
    [
        100, 120, 110, 130, 125, 160, 150, 170, 155, 180, 165, 190,
        175, 210, 200, 230, 215, 250, 240, 280, 260, 300, 285, 320,
    ];

    private static readonly double[] CleanImpulse = [100, 120, 110, 160, 145, 175];

    private static readonly double[] HeldImpulse = [100, 120, 110, 160, 145, 175, 168, 182];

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
