using Xunit;

namespace ElliottWave.Tests;

public class HoldScenarioTests
{
    [Fact]
    public void Scenario_list_keeps_two_origins()
    {
        Bar[] prefix = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Pattern primary = cache.Counts.Primary!;
        Pattern lattice = LatticeImpulse(cache.Counts, 0, 5);
        Assert.NotEqual(primary.Origin.TimeUtc, lattice.Origin.TimeUtc);
        Assert.True(double.IsFinite(primary.InvalidationPrice));
        Assert.True(double.IsFinite(lattice.InvalidationPrice));

        Assert.True(cache.TrySaveScenario("Primary", "TEST", "1m", prefix[^1].TimeUtc));
        Assert.True(cache.TrySaveScenario(CountPicker.Name(cache.Counts.Members.First(member => member.Count.Origin.BarIndex == 0 && member.Family == PatternFamily.Impulse && member.Count.End.BarIndex == 5)), "TEST", "1m", prefix[^1].TimeUtc));
        Assert.Equal(2, cache.Scenarios.Count);
        Assert.All(cache.Scenarios, scenario => Assert.False(scenario.Held));

        cache.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");
        Assert.Equal(2, cache.Scenarios.Count);
        Assert.Equal(primary.Origin.TimeUtc, cache.Scenarios[0].Count.Tree.Pivots[0].TimeUtc);
        Assert.Equal(lattice.Origin.TimeUtc, cache.Scenarios[1].Count.Tree.Pivots[0].TimeUtc);
        Assert.Equal(PatternFamily.DoubleZigzag, cache.Counts.Primary!.Family);
    }

    [Fact]
    public void Only_one_scenario_is_held()
    {
        Bar[] prefix = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Assert.True(cache.TrySaveScenario("Primary", "TEST", "1m", prefix[^1].TimeUtc));
        Assert.True(cache.TrySaveScenario(CountPicker.Name(LatticeMember(cache.Counts)), "TEST", "1m", prefix[^1].TimeUtc));
        string first = cache.Scenarios[0].Id;
        string second = cache.Scenarios[1].Id;

        Assert.True(cache.TryHoldScenario(first, prefix[^1].TimeUtc));
        Assert.Equal(1, cache.Scenarios.Count(scenario => scenario.Held));
        Assert.True(cache.Scenarios.Single(scenario => scenario.Id == first).Held);
        Assert.Equal(cache.Scenarios[0].Count.Tree.Pivots[0].TimeUtc, cache.Counts.Held!.Tree.Pivots[0].TimeUtc);

        Assert.True(cache.TryHoldScenario(second, prefix[^1].TimeUtc));
        Assert.Equal(1, cache.Scenarios.Count(scenario => scenario.Held));
        Assert.False(cache.Scenarios.Single(scenario => scenario.Id == first).Held);
        Assert.True(cache.Scenarios.Single(scenario => scenario.Id == second).Held);
        Assert.Equal(cache.Scenarios.Single(scenario => scenario.Id == second).Count.Tree.Pivots[0].TimeUtc, cache.Counts.Held!.Tree.Pivots[0].TimeUtc);
    }

    [Fact]
    public void Held_scenario_follows_the_live_hold()
    {
        Bar[] prefix = Points(OpenHold);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        LatticeMember latticeMember = cache.Counts.Members.First(member =>
            member.Family == PatternFamily.Impulse
            && member.Count.Origin.BarIndex == 0
            && member.Count.End.BarIndex == 4
            && member.Count.Pivots.Count == 5);
        Pattern lattice = latticeMember.Count;
        Assert.True(double.IsFinite(lattice.InvalidationPrice));
        Assert.True(cache.TrySaveScenario(CountPicker.Name(latticeMember), "TEST", "1m", prefix[^1].TimeUtc));
        string scenarioId = cache.Scenarios[0].Id;
        Assert.True(cache.TryHoldScenario(scenarioId, prefix[^1].TimeUtc));
        Assert.Equal(5, cache.Counts.Held!.Tree.Pivots.Count);

        cache.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");

        Assert.NotNull(cache.Counts.Held);
        Scenario held = Assert.Single(cache.Scenarios);
        Assert.Equal(scenarioId, held.Id);
        Assert.True(held.Held);
        Assert.Equal(cache.Counts.Held.Phase, held.Count.Phase);
        Assert.Equal(cache.Counts.Held.Tree.Pivots.Select(pivot => pivot.TimeUtc), held.Count.Tree.Pivots.Select(pivot => pivot.TimeUtc));
        Assert.Equal(cache.Counts.Held.Tree.Pivots.Select(pivot => pivot.Price), held.Count.Tree.Pivots.Select(pivot => pivot.Price));
        Assert.Equal(6, held.Count.Tree.Pivots.Count);
        Assert.Equal(PatternPhase.Complete, held.Count.Phase);
        Assert.Contains(held.Count.Tree.Pivots[^1].TimeUtc.ToString("o"), cache.ScenarioText, StringComparison.Ordinal);
        PanelRow row = PanelChecklist.Rows(new SharedCount("TEST", "1m", cache.Counts, CountSlot.Primary, null, 1)).Single(item => item.Kind == "Scenario");
        Assert.Contains(scenarioId, row.Text, StringComparison.Ordinal);
        Assert.Contains("held", row.Text, StringComparison.Ordinal);
        Assert.Contains(held.Count.Phase.ToString(), row.Text, StringComparison.Ordinal);
        Assert.Contains(held.Count.Tree.Pivots[^1].TimeUtc.ToString("o"), row.Text, StringComparison.Ordinal);
        Assert.Contains(held.Count.Tree.Pivots[^1].Price.ToString("G17", System.Globalization.CultureInfo.InvariantCulture), row.Text, StringComparison.Ordinal);

        var restored = new AnalysisCache();
        restored.LoadHoldText(cache.HoldText);
        restored.LoadScenarios(cache.ScenarioText);
        restored.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");
        Assert.NotNull(restored.Counts.Held);
        Assert.Equal(cache.Counts.Held.Tree.Pivots, restored.Counts.Held.Tree.Pivots);
        Assert.Equal(restored.Counts.Held.Tree.Pivots, restored.Scenarios[0].Count.Tree.Pivots);
        Assert.True(restored.Scenarios[0].Held);
        Assert.Equal(scenarioId, restored.Scenarios[0].Id);
    }

    [Fact]
    public void Unheld_scenario_stays_frozen_after_the_held_scenario_updates()
    {
        Bar[] prefix = Points(OpenHold);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        LatticeMember heldMember = cache.Counts.Members.First(member =>
            member.Family == PatternFamily.Impulse
            && member.Count.Origin.BarIndex == 0
            && member.Count.End.BarIndex == 4
            && member.Count.Pivots.Count == 5);
        LatticeMember otherMember = cache.Counts.Members.First(member =>
            member.Family == PatternFamily.Impulse
            && member.Count.Origin.BarIndex == 2
            && double.IsFinite(member.Count.InvalidationPrice));
        Assert.True(cache.TrySaveScenario(CountPicker.Name(heldMember), "TEST", "1m", prefix[^1].TimeUtc));
        Assert.True(cache.TrySaveScenario(CountPicker.Name(otherMember), "TEST", "1m", prefix[^1].TimeUtc));
        string heldId = cache.Scenarios[0].Id;
        DateTime[] frozen = cache.Scenarios[1].Count.Tree.Pivots.Select(pivot => pivot.TimeUtc).ToArray();
        double[] frozenPrices = cache.Scenarios[1].Count.Tree.Pivots.Select(pivot => pivot.Price).ToArray();
        Assert.True(cache.TryHoldScenario(heldId, prefix[^1].TimeUtc));

        cache.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");

        Assert.True(cache.Scenarios.Single(scenario => scenario.Id == heldId).Held);
        Assert.Equal(cache.Counts.Held!.Tree.Pivots, cache.Scenarios.Single(scenario => scenario.Id == heldId).Count.Tree.Pivots);
        Scenario unheld = cache.Scenarios.Single(scenario => scenario.Id != heldId);
        Assert.False(unheld.Held);
        Assert.Equal(frozen, unheld.Count.Tree.Pivots.Select(pivot => pivot.TimeUtc));
        Assert.Equal(frozenPrices, unheld.Count.Tree.Pivots.Select(pivot => pivot.Price));
    }

    [Fact]
    public void Unheld_scenario_stays_frozen_until_touched()
    {
        Bar[] prefix = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts, 0, 5);
        Assert.True(cache.TrySaveScenario(CountPicker.Name(LatticeMember(cache.Counts)), "TEST", "1m", prefix[^1].TimeUtc));
        Scenario saved = cache.Scenarios[0];
        DateTime[] pivots = saved.Count.Tree.Pivots.Select(pivot => pivot.TimeUtc).ToArray();
        double invalidation = saved.InvalidationPrice;
        Assert.True(double.IsFinite(invalidation));

        cache.OnBarClose(Points(HeldImpulse), Depth1(), "TEST", "1m");
        Scenario frozen = cache.Scenarios[0];
        Assert.False(frozen.Invalidated);
        Assert.False(frozen.Held);
        Assert.Equal(pivots, frozen.Count.Tree.Pivots.Select(pivot => pivot.TimeUtc));
        Assert.Equal(lattice.Origin.TimeUtc, frozen.Count.Tree.Pivots[0].TimeUtc);

        double touch = lattice.Direction == WaveDirection.Bullish ? invalidation - 1 : invalidation + 1;
        Bar[] touched = [.. Points(HeldImpulse), new Bar(HeldImpulse.Length, prefix[^1].TimeUtc.AddMinutes(HeldImpulse.Length), touch, touch, touch, touch, 1)];
        cache.OnBarClose(touched, Depth1(), "TEST", "1m");
        Assert.True(cache.Scenarios[0].Invalidated);
        Assert.Single(cache.Scenarios);
        Assert.Equal(pivots, cache.Scenarios[0].Count.Tree.Pivots.Select(pivot => pivot.TimeUtc));

        int calls = cache.AnalyzeCalls;
        cache.SelectScenario(saved.Id);
        Assert.Equal(calls, cache.AnalyzeCalls);
        Assert.NotNull(cache.Counts.ScenarioPattern);
        Assert.Equal(lattice.Origin.TimeUtc, cache.Counts.Shown("Primary")!.Origin.TimeUtc);

        string indicator = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ElliottWave.Quantower", "ElliottWaveIndicator.cs")));
        Assert.Contains("Save shown count as scenario", indicator, StringComparison.Ordinal);
        Assert.Contains("Hold saved scenario", indicator, StringComparison.Ordinal);
        Assert.Contains("Delete scenario", indicator, StringComparison.Ordinal);
        Assert.Contains("Scenario id", indicator, StringComparison.Ordinal);
        int countSetting = indicator.IndexOf("[InputParameter(\"Count\"", StringComparison.Ordinal);
        int latticeSetting = indicator.IndexOf("[InputParameter(\"Lattice count\"", StringComparison.Ordinal);
        string countBlock = indicator[countSetting..latticeSetting];
        Assert.DoesNotContain("Scenario", countBlock, StringComparison.Ordinal);
        int analysis = indicator.IndexOf("string analysis = AnalysisSignature.Build(", StringComparison.Ordinal);
        int display = indicator.IndexOf("string display =", StringComparison.Ordinal);
        Assert.DoesNotContain("ScenarioId", indicator[analysis..display], StringComparison.Ordinal);
        Assert.Contains("ScenarioId", indicator[display..indicator.IndexOf("bool analyzed", StringComparison.Ordinal)], StringComparison.Ordinal);
    }

    private static LatticeMember LatticeMember(CountSet counts) =>
        counts.Members.First(member =>
            member.Family == PatternFamily.Impulse
            && member.Count.Origin.BarIndex == 0
            && member.Count.End.BarIndex == 5
            && member.Count.Pivots.Count == 6);

    private static Pattern LatticeImpulse(CountSet counts, int origin, int end, int pivots = 6)
    {
        LatticeMember? member = counts.Members.FirstOrDefault(item =>
            item.Family == PatternFamily.Impulse
            && item.Count.Origin.BarIndex == origin
            && item.Count.End.BarIndex == end
            && item.Count.Pivots.Count == pivots);
        Assert.NotNull(member);
        return member.Count;
    }

    private static AnalysisRequest Depth1() => new(3, 0.05, 400, 5, 1, Degree.Minute);

    private static readonly double[] CleanImpulse = [100, 120, 110, 160, 145, 175];

    private static readonly double[] OpenHold = [100, 120, 110, 160, 145];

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
