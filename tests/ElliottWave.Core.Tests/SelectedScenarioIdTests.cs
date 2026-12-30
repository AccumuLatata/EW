using Xunit;

namespace ElliottWave.Tests;

[Collection("SharedCounts")]
public class SelectedScenarioIdTests
{
    [Fact]
    public void Selected_scenario_is_published_while_another_count_is_held()
    {
        Bar[] prefix = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Pattern lattice = LatticeImpulse(cache.Counts, 0, 5);
        Assert.True(cache.TrySaveScenario(CountPicker.Name(LatticeMember(cache.Counts)), "TEST", "1m", prefix[^1].TimeUtc));
        string scenarioId = cache.Scenarios[0].Id;
        Assert.True(cache.TryHoldShown("Primary", "TEST", "1m", prefix[^1].TimeUtc));
        Assert.NotNull(cache.Counts.Held);
        Assert.Null(cache.Counts.SelectedScenarioId);
        Assert.Same(cache.Counts.HeldPattern, cache.Counts.Shown("Primary"));

        cache.SelectScenario(scenarioId);

        Assert.Equal(scenarioId, cache.Counts.SelectedScenarioId);
        Assert.NotNull(cache.Counts.ScenarioPattern);
        Assert.Same(cache.Counts.ScenarioPattern, cache.Counts.Shown("Primary"));
        Assert.NotSame(cache.Counts.HeldPattern, cache.Counts.Shown("Primary"));
        Assert.Equal(lattice.Origin.TimeUtc, cache.Counts.Shown("Primary")!.Origin.TimeUtc);
        Assert.Equal(HoldLabel.Scenario, HoldLabel.Name(cache.Counts));
        Assert.False(cache.Counts.ScenarioHeld);
        IReadOnlyList<string> sentences = CountNarrative.Sentences(cache.Counts, CountSlot.Primary);
        Assert.StartsWith("Scenario.", sentences[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Held_selected_scenario_uses_the_live_hold()
    {
        Bar[] prefix = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Assert.True(cache.TrySaveScenario("Primary", "TEST", "1m", prefix[^1].TimeUtc));
        string scenarioId = cache.Scenarios[0].Id;
        cache.SelectScenario(scenarioId);
        Assert.True(cache.TryHoldShown("Primary", "TEST", "1m", prefix[^1].TimeUtc));

        Assert.Equal(scenarioId, cache.Counts.SelectedScenarioId);
        Assert.True(cache.Counts.ScenarioHeld);
        Assert.Same(cache.Counts.HeldPattern, cache.Counts.Shown("Primary"));
        Assert.Same(cache.Counts.HeldPattern, cache.Counts.Shown(CountSlot.Primary));
        Assert.StartsWith("Held", HoldLabel.Name(cache.Counts)!, StringComparison.Ordinal);
        Assert.NotEqual(HoldLabel.Scenario, HoldLabel.Name(cache.Counts));
    }

    [Fact]
    public void ForPanel_returns_the_selected_scenario()
    {
        SharedCounts.Clear();
        Bar[] prefix = Points(CleanImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(prefix, Depth1(), "TEST", "1m");
        Assert.True(cache.TrySaveScenario(CountPicker.Name(LatticeMember(cache.Counts)), "TEST", "1m", prefix[^1].TimeUtc));
        cache.SelectScenario(cache.Scenarios[0].Id);
        Assert.NotNull(cache.Counts.ScenarioPattern);
        SharedCounts.Publish("TEST", "1m", cache.Counts, CountSlot.Primary);

        Pattern? fromPanel = CountShare.ForPanel("TEST", "1m", [], new AnalysisRequest(3, 0.4, 50, 5, 1), out int panelCalls);

        Assert.Equal(0, panelCalls);
        Assert.Same(cache.Counts.ScenarioPattern, fromPanel);
        Assert.Same(cache.Counts.Shown("Primary"), fromPanel);
        SharedCounts.Clear();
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
