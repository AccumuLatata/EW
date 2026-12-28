using Xunit;

namespace ElliottWave.Tests;

public class HoldCorrectionTests
{
    [Fact]
    public void Moved_held_pivot_that_breaks_wave2_is_rejected()
    {
        Bar[] bars = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(bars, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts);
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", bars[^1].TimeUtc));
        DateTime[] before = cache.Counts.Held!.Tree.Pivots.Select(pivot => pivot.TimeUtc).ToArray();
        DateTime wave2 = before[2];
        DateTime illegal = wave2.AddSeconds(30);
        cache.OnBarClose(WithExtra(bars, 99), Depth1(), "TEST", "1m");

        double[] prices = cache.Counts.Held.Tree.Pivots.Select(pivot => pivot.Price).ToArray();
        Assert.False(cache.TryMoveHeldPivot(wave2, illegal, SwingKind.Low, 99));
        Assert.Equal(before, cache.Counts.Held.Tree.Pivots.Select(pivot => pivot.TimeUtc));
        Assert.Equal(prices, cache.Counts.Held.Tree.Pivots.Select(pivot => pivot.Price));
        Assert.Contains("Wave 2", cache.HoldNotice, StringComparison.Ordinal);
        Assert.DoesNotContain(ChangeLog.Corrected, cache.Events.Select(item => item.Action));
    }

    [Fact]
    public void Moved_held_pivot_that_passes_stays_held()
    {
        Bar[] bars = WithExtra(Points(CleanImpulse), low: 112);
        var cache = new AnalysisCache();
        cache.OnBarClose(bars, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts);
        Assert.True(cache.TryHoldShown(LatticeMember.StableId(lattice), "TEST", "1m", bars[^1].TimeUtc));
        DateTime wave2 = cache.Counts.Held!.Tree.Pivots[2].TimeUtc;
        DateTime legal = wave2.AddSeconds(30);
        cache.SelectHeldPivot(wave2);
        Assert.Contains("Selected pivot", cache.CorrectionNotice, StringComparison.Ordinal);
        cache.CancelCorrection();
        Assert.Equal("", cache.CorrectionNotice);

        Assert.True(cache.TryMoveHeldPivot(wave2, legal, SwingKind.Low, 112));
        Assert.NotNull(cache.Counts.Held);
        Assert.Equal(legal, cache.Counts.Held.Tree.Pivots[2].TimeUtc);
        Assert.Equal(112, cache.Counts.Held.Tree.Pivots[2].Price);
        Assert.Contains(cache.Events, item => item.Action == ChangeLog.Corrected && item.BarTimeUtc == legal);

        var scenario = new AnalysisCache();
        scenario.OnBarClose(bars, Depth1(), "TEST", "1m");
        Assert.True(scenario.TrySaveScenario(LatticeMember.StableId(lattice), "TEST", "1m", bars[^1].TimeUtc));
        string scenarioId = scenario.Counts.Scenarios![0].Id;
        Assert.True(scenario.TryHoldScenario(scenarioId, bars[^1].TimeUtc));
        Assert.True(scenario.TryMoveHeldPivot(wave2, legal, SwingKind.Low, 112));
        Assert.Equal(112, scenario.Counts.Held!.Tree.Pivots[2].Price);
        Assert.Equal(112, scenario.Counts.Scenarios![0].Count.Tree.Pivots[2].Price);
        scenario.ReleaseHold();
        scenario.SelectScenario(scenarioId);
        Assert.Equal(112, scenario.Counts.ScenarioPattern!.Pivots[2].Price);

        cache.OnBarClose(bars, Depth1(), "TEST", "1m");
        Assert.Equal(legal, cache.Counts.Held!.Tree.Pivots[2].TimeUtc);
        Assert.Equal(112, cache.Counts.Held.Tree.Pivots[2].Price);

        var reloaded = new AnalysisCache();
        reloaded.LoadHoldText(cache.HoldText);
        reloaded.OnBarClose(bars, Depth1(), "TEST", "1m");
        Assert.Equal(legal, reloaded.Counts.Held!.Tree.Pivots[2].TimeUtc);
        Assert.Equal(112, reloaded.Counts.Held.Tree.Pivots[2].Price);

        Bar[] nestedBars = Points(NestedImpulse.Take(16).ToArray());
        var nested = new AnalysisCache();
        nested.OnBarClose(nestedBars, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute), "TEST", "1m");
        Assert.True(nested.TryHoldShown("Primary", "TEST", "1m", nestedBars[^1].TimeUtc));
        int children = nested.Counts.Held!.Tree.Children.Count;
        Assert.True(children >= 2);
        HeldPivot childPivot = nested.Counts.Held.Tree.Children
            .SelectMany(child => child.Pivots)
            .First(pivot => nested.Counts.Held.Tree.Pivots.All(parent => parent.TimeUtc != pivot.TimeUtc));
        nested.SelectHeldPivot(childPivot.TimeUtc);
        Assert.Contains("Selected pivot", nested.CorrectionNotice, StringComparison.Ordinal);
        Assert.True(nested.TryMoveHeldPivot(childPivot.TimeUtc, childPivot.TimeUtc, childPivot.Kind, childPivot.Price));
        Assert.Equal(childPivot.TimeUtc, nested.Counts.Held!.Tree.Children.SelectMany(child => child.Pivots).First(pivot => pivot.Price == childPivot.Price && pivot.Kind == childPivot.Kind).TimeUtc);

        HeldPivot parentPivot = nested.Counts.Held.Tree.Pivots[2];
        Bar[] shifted = WithExtraAfter(nestedBars, parentPivot.TimeUtc, parentPivot.Price + 1);
        nested.OnBarClose(shifted, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute), "TEST", "1m");
        Assert.True(nested.TryMoveHeldPivot(parentPivot.TimeUtc, parentPivot.TimeUtc.AddSeconds(30), parentPivot.Kind, parentPivot.Price + 1));
        Assert.Equal(children, nested.Counts.Held!.Tree.Children.Count);
        nested.OnBarClose(shifted, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute), "TEST", "1m");
        Assert.Equal(children, nested.Counts.Held!.Tree.Children.Count);
        Assert.Equal(parentPivot.TimeUtc.AddSeconds(30), nested.Counts.Held.Tree.Pivots[2].TimeUtc);

        Bar[] waveB = Points(NestedImpulse.Take(16).ToArray());
        var waveHold = new AnalysisCache();
        waveHold.OnBarClose(waveB, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute), "TEST", "1m");
        Assert.True(waveHold.TryHoldShown("Primary", "TEST", "1m", waveB[^1].TimeUtc));
        int waveChildren = waveHold.Counts.Held!.Tree.Children.Count;
        HeldPivot waveAEnd = waveHold.Counts.Held.Tree.Pivots[1];
        Bar[] waveShift = WithExtraAfter(waveB, waveAEnd.TimeUtc, 175);
        waveHold.OnBarClose(waveShift, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute), "TEST", "1m");
        Assert.True(waveHold.TryMoveHeldPivot(waveAEnd.TimeUtc, waveAEnd.TimeUtc.AddSeconds(30), waveAEnd.Kind, 175));
        Assert.Equal(waveChildren, waveHold.Counts.Held!.Tree.Children.Count);
        waveHold.OnBarClose(waveShift, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute), "TEST", "1m");
        Assert.Equal(waveChildren, waveHold.Counts.Held!.Tree.Children.Count);

        Bar[] clean = Points(CleanImpulse);
        var phase = new AnalysisCache();
        phase.OnBarClose(clean, Depth1(), "TEST", "1m");
        Pattern impulse = LatticeImpulse(phase.Counts);
        Assert.True(phase.TryHoldShown(LatticeMember.StableId(impulse), "TEST", "1m", clean[^1].TimeUtc));
        Bar[] open = clean.Append(new Bar(clean.Length, clean[^1].TimeUtc.AddMinutes(1), 170, 170, 170, 170, 1)).ToArray();
        phase.OnBarClose(open, Depth1(), "TEST", "1m");
        HeldPivot end = phase.Counts.Held!.Tree.Pivots[^1];
        Assert.True(phase.TryMoveHeldPivot(end.TimeUtc, open[^1].TimeUtc, SwingKind.High, 170));
        Assert.Equal(PatternPhase.Wave5, phase.Counts.Held!.Phase);
        Bar[] confirmed = open.Append(new Bar(open.Length, open[^1].TimeUtc.AddMinutes(1), 168, 168, 168, 168, 1)).ToArray();
        phase.OnBarClose(confirmed, Depth1(), "TEST", "1m");
        Assert.Equal(PatternPhase.Complete, phase.Counts.Held!.Phase);
        Assert.Equal(HoldLabel.Complete, HoldLabel.Name(phase.Counts));

        Bar[] kindBars = Points(NestedImpulse.Take(16).ToArray());
        var kindHold = new AnalysisCache();
        kindHold.OnBarClose(kindBars, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute), "TEST", "1m");
        Assert.True(kindHold.TryHoldShown("Primary", "TEST", "1m", kindBars[^1].TimeUtc));
        HeldPivot kindPivot = kindHold.Counts.Held!.Tree.Pivots[1];
        DateTime[] kindBefore = kindHold.Counts.Held.Tree.Pivots.Select(pivot => pivot.TimeUtc).ToArray();
        Bar[] kindShift = WithExtraAfter(kindBars, kindPivot.TimeUtc, 170);
        kindHold.OnBarClose(kindShift, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute), "TEST", "1m");
        Assert.False(kindHold.TryMoveHeldPivot(kindPivot.TimeUtc, kindPivot.TimeUtc.AddSeconds(30), SwingKind.Low, 170));
        Assert.Equal(kindBefore, kindHold.Counts.Held!.Tree.Pivots.Select(pivot => pivot.TimeUtc));
        Assert.Equal("Pivot sequence", kindHold.HoldNotice);

        Bar[] fourteen = Points(NestedImpulse.Take(14).ToArray());
        var endHold = new AnalysisCache();
        endHold.OnBarClose(fourteen, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute), "TEST", "1m");
        Pattern zigzag = endHold.Counts.Members.Select(member => member.Count).First(count =>
            count.Family == PatternFamily.Zigzag && count.Origin.BarIndex == 0 && double.IsFinite(count.InvalidationPrice));
        Assert.True(endHold.TryHoldShown(LatticeMember.StableId(zigzag), "TEST", "1m", fourteen[^1].TimeUtc));
        Bar[] with295 = fourteen.Append(new Bar(fourteen.Length, fourteen[^1].TimeUtc.AddMinutes(1), 295, 295, 295, 295, 1)).ToArray();
        endHold.OnBarClose(with295, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute), "TEST", "1m");
        HeldPivot heldEnd = endHold.Counts.Held!.Tree.Pivots[^1];
        Assert.True(endHold.TryMoveHeldPivot(heldEnd.TimeUtc, with295[^1].TimeUtc, SwingKind.High, 295));
        Assert.Equal(295, endHold.Counts.Held!.Tree.Pivots[^1].Price);
        Assert.Equal(with295[^1].TimeUtc, endHold.Counts.Held.Tree.Children[^1].Pivots[^1].TimeUtc);
        Assert.Equal(295, endHold.Counts.Held.Tree.Children[^1].Pivots[^1].Price);

        Bar[] sixteen = Points(NestedImpulse.Take(16).ToArray());
        var back = new AnalysisCache();
        back.OnBarClose(sixteen, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute), "TEST", "1m");
        Assert.True(back.TryHoldShown("Primary", "TEST", "1m", sixteen[^1].TimeUtc));
        int backChildren = back.Counts.Held!.Tree.Children.Count;
        HeldPivot backEnd = back.Counts.Held.Tree.Pivots[^1];
        Bar earlier = sixteen.First(bar => bar.High == 300);
        DateTime waveBStart = back.Counts.Held.Tree.Children[1].Pivots[0].TimeUtc;
        Assert.True(back.TryMoveHeldPivot(backEnd.TimeUtc, earlier.TimeUtc, SwingKind.High, 300));
        Assert.Equal(earlier.TimeUtc, back.Counts.Held!.Tree.Pivots[^1].TimeUtc);
        Assert.Contains(back.Counts.Held.Tree.Children, child => child.Pivots[0].TimeUtc == waveBStart);
        if (back.Counts.Held.Tree.Children.Count > 0)
            Assert.True(back.Counts.Held.Tree.Children[^1].Pivots[^1].TimeUtc <= earlier.TimeUtc);
        back.OnBarClose(sixteen, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute), "TEST", "1m");
        Assert.Equal(earlier.TimeUtc, back.Counts.Held!.Tree.Pivots[^1].TimeUtc);
        Assert.Contains(back.Counts.Held.Tree.Children, child => child.Pivots[0].TimeUtc == waveBStart);

        var backPivot = new AnalysisCache();
        backPivot.OnBarClose(sixteen, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute), "TEST", "1m");
        Assert.True(backPivot.TryHoldShown("Primary", "TEST", "1m", sixteen[^1].TimeUtc));
        HeldPivot waveBEnd = backPivot.Counts.Held!.Tree.Pivots[2];
        var shiftedBack = new List<Bar>();
        foreach (Bar bar in sixteen)
        {
            shiftedBack.Add(bar with { Index = shiftedBack.Count });
            if (bar.TimeUtc == new DateTime(2026, 6, 1, 14, 8, 0, DateTimeKind.Utc))
                shiftedBack.Add(new Bar(shiftedBack.Count, bar.TimeUtc.AddSeconds(30), 155, 155, 155, 155, 1));
        }

        backPivot.OnBarClose(shiftedBack, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute), "TEST", "1m");
        Assert.True(backPivot.TryMoveHeldPivot(waveBEnd.TimeUtc, new DateTime(2026, 6, 1, 14, 8, 30, DateTimeKind.Utc), SwingKind.Low, 155));
        foreach (HeldWave child in backPivot.Counts.Held!.Tree.Children)
        {
            for (int i = 1; i < child.Pivots.Count; i++)
                Assert.True(child.Pivots[i].TimeUtc > child.Pivots[i - 1].TimeUtc);
        }

        string indicator = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ElliottWave.Quantower", "ElliottWaveIndicator.cs")));
        Assert.Contains("Move held pivot", indicator, StringComparison.Ordinal);
        Assert.Contains("CorrectionNotice", indicator, StringComparison.Ordinal);
        Assert.Contains("MovePivot", indicator, StringComparison.Ordinal);
    }

    private static readonly double[] NestedImpulse =
    [
        100, 130, 110, 170, 140, 190,
        170, 180, 150,
        180, 160, 250, 200, 300,
        270, 285, 240,
        280, 250, 360, 310, 400,
    ];

    private static Bar[] WithExtraAfter(Bar[] source, DateTime after, double price)
    {
        var bars = new List<Bar>();
        foreach (Bar bar in source)
        {
            bars.Add(bar with { Index = bars.Count });
            if (bar.TimeUtc == after)
                bars.Add(new Bar(bars.Count, bar.TimeUtc.AddSeconds(30), price, price, price, price, 1));
        }

        return bars.ToArray();
    }

    private static Bar[] WithExtra(Bar[] source, double low)
    {
        var bars = new List<Bar>();
        for (int i = 0; i < source.Length; i++)
        {
            bars.Add(source[i] with { Index = bars.Count });
            if (i == 2)
            {
                bars.Add(new Bar(bars.Count, source[i].TimeUtc.AddSeconds(30), low, low, low, low, 1));
            }
        }

        return bars.ToArray();
    }

    private static Pattern LatticeImpulse(CountSet counts)
    {
        LatticeMember? member = counts.Members.FirstOrDefault(item =>
            item.Family == PatternFamily.Impulse
            && item.Count.Pivots.Count == 6);
        Assert.NotNull(member);
        return member.Count;
    }

    private static AnalysisRequest Depth1() => new(3, 0.05, 400, 5, 1, Degree.Minute);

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
