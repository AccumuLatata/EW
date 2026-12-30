using Xunit;

namespace ElliottWave.Tests;

[Collection("SharedCounts")]
public class PanelCommandTests
{
    [Fact]
    public void Request_and_Take_are_once()
    {
        SharedCounts.Clear();
        SharedCounts.Publish("ES", "1m", new CountSet(null, null), CountSlot.Primary);
        SharedCounts.Request("ES", "1m", PanelCommands.HoldShown);

        PendingPanelAction? first = SharedCounts.Take("ES", "1m");
        Assert.NotNull(first);
        Assert.Equal(PanelCommands.HoldShown, first.Command);
        Assert.Null(first.ScenarioId);
        Assert.Null(SharedCounts.Take("ES", "1m"));
    }

    [Fact]
    public void Scenario_choice_and_command_both_wait_for_Take()
    {
        SharedCounts.Clear();
        SharedCounts.Publish("ES", "1m", new CountSet(null, null), CountSlot.Primary);
        SharedCounts.ChooseScenario("ES", "1m", "scenario-1");
        SharedCounts.Request("ES", "1m", PanelCommands.HoldScenario);

        PendingPanelAction? taken = SharedCounts.Take("ES", "1m");
        Assert.NotNull(taken);
        Assert.Equal("scenario-1", taken.ScenarioId);
        Assert.Equal(PanelCommands.HoldScenario, taken.Command);
    }

    [Fact]
    public void Later_choice_and_later_command_replace_the_earlier_one()
    {
        SharedCounts.Clear();
        SharedCounts.Publish("ES", "1m", new CountSet(null, null), CountSlot.Primary);
        SharedCounts.ChooseScenario("ES", "1m", "scenario-1");
        SharedCounts.Request("ES", "1m", PanelCommands.HoldShown);
        SharedCounts.ChooseScenario("ES", "1m", "scenario-2");
        SharedCounts.Request("ES", "1m", PanelCommands.ReleaseHold);

        PendingPanelAction? taken = SharedCounts.Take("ES", "1m");
        Assert.NotNull(taken);
        Assert.Equal("scenario-2", taken.ScenarioId);
        Assert.Equal(PanelCommands.ReleaseHold, taken.Command);
    }

    [Fact]
    public void Publish_keeps_a_pending_action_when_the_count_is_unchanged()
    {
        SharedCounts.Clear();
        var counts = new CountSet(null, null);
        SharedCounts.Publish("ES", "1m", counts, CountSlot.Primary);
        SharedCounts.Request("ES", "1m", PanelCommands.SaveScenario);
        SharedCounts.Publish("ES", "1m", counts, CountSlot.Primary);

        PendingPanelAction? taken = SharedCounts.Take("ES", "1m");
        Assert.NotNull(taken);
        Assert.Equal(PanelCommands.SaveScenario, taken.Command);
    }

    [Fact]
    public void Pending_action_stays_on_its_symbol_and_period()
    {
        SharedCounts.Clear();
        var counts = new CountSet(null, null);
        SharedCounts.Publish("ES", "1m", counts, CountSlot.Primary);
        SharedCounts.Publish("NQ", "1m", counts, CountSlot.Primary);
        SharedCounts.Publish("ES", "5m", counts, CountSlot.Primary);
        SharedCounts.Request("ES", "1m", PanelCommands.HoldShown);

        Assert.Null(SharedCounts.Take("NQ", "1m"));
        Assert.Null(SharedCounts.Take("ES", "5m"));
        PendingPanelAction? taken = SharedCounts.Take("ES", "1m");
        Assert.NotNull(taken);
        Assert.Equal(PanelCommands.HoldShown, taken.Command);
    }

    [Fact]
    public void Blank_panel_stores_the_action_on_the_only_published_chart()
    {
        SharedCounts.Clear();
        SharedCounts.Publish("ES", "1m", new CountSet(null, null), CountSlot.Primary);
        SharedCounts.Request("", "", PanelCommands.HoldShown);

        PendingPanelAction? taken = SharedCounts.Take("ES", "1m");
        Assert.NotNull(taken);
        Assert.Equal(PanelCommands.HoldShown, taken.Command);
        Assert.Null(SharedCounts.Take("", ""));
    }

    [Fact]
    public void Blank_panel_stores_nothing_when_two_charts_are_published()
    {
        SharedCounts.Clear();
        var counts = new CountSet(null, null);
        SharedCounts.Publish("ES", "1m", counts, CountSlot.Primary);
        SharedCounts.Publish("NQ", "1m", counts, CountSlot.Primary);
        SharedCounts.Request("", "", PanelCommands.HoldShown);
        SharedCounts.ChooseScenario("", "", "scenario-1");

        Assert.Null(SharedCounts.Take("ES", "1m"));
        Assert.Null(SharedCounts.Take("NQ", "1m"));
    }

    [Fact]
    public void Clear_drops_the_pending_action()
    {
        SharedCounts.Clear();
        SharedCounts.Publish("ES", "1m", new CountSet(null, null), CountSlot.Primary);
        SharedCounts.Request("ES", "1m", PanelCommands.HoldShown);
        SharedCounts.Clear();
        SharedCounts.Publish("ES", "1m", new CountSet(null, null), CountSlot.Primary);

        Assert.Null(SharedCounts.Take("ES", "1m"));
    }

    [Fact]
    public void Panel_commands_follow_the_series_row()
    {
        SharedCounts.Clear();
        SharedCounts.Publish("ES", "1m", new CountSet(null, null), CountSlot.Primary);
        IReadOnlyList<PanelRow> rows = PanelChecklist.Rows(SharedCounts.Read("ES", "1m")!);
        int series = rows.ToList().FindIndex(row => row.Kind == "Series");
        Assert.True(series >= 0);
        Assert.Equal(
            new[]
            {
                PanelCommands.HoldShown,
                PanelCommands.ReleaseHold,
                PanelCommands.SaveScenario,
                PanelCommands.HoldScenario,
            },
            rows.Skip(series + 1).Take(4).Select(row => row.Text));
        Assert.All(rows.Skip(series + 1).Take(4), row =>
        {
            Assert.Equal("Command", row.Kind);
            Assert.Equal(row.Text, row.Command);
            Assert.Null(row.Selection);
        });
    }

    [Fact]
    public void Pattern_rows_do_not_include_the_panel_commands()
    {
        IReadOnlyList<PanelRow> rows = PanelChecklist.Rows((Pattern?)null);
        Assert.DoesNotContain(rows, row => row.Kind == "Command");
        Assert.DoesNotContain(rows, row => row.Text == PanelCommands.HoldShown);
    }

    [Fact]
    public void Scenario_row_carries_its_id_and_no_selection()
    {
        var cache = new AnalysisCache();
        cache.OnBarClose(
            [Bar.Point(0, 100), Bar.Point(1, 120), Bar.Point(2, 110), Bar.Point(3, 160), Bar.Point(4, 145), Bar.Point(5, 175)],
            new AnalysisRequest(3, 0.4, 50, 5, 1),
            "TEST",
            "1m");
        Assert.True(cache.TrySaveScenario("Primary", "TEST", "1m", DateTime.UnixEpoch));
        Scenario scenario = Assert.Single(cache.Scenarios);
        PanelRow row = PanelChecklist.Rows(new SharedCount("TEST", "1m", cache.Counts, CountSlot.Primary, null, 1))
            .Single(item => item.Kind == "Scenario");
        Assert.Equal(scenario.Id, row.ScenarioId);
        Assert.Null(row.Selection);
        Assert.Null(row.Command);
    }

    [Fact]
    public void Indicator_takes_a_panel_action_only_when_the_menu_did_not_act()
    {
        string indicator = Indicator();
        int apply = indicator.IndexOf("private void ApplyPointer()", StringComparison.Ordinal);
        int panel = indicator.IndexOf("private void ApplyPanelAction()", StringComparison.Ordinal);
        int deepen = indicator.IndexOf("private void ApplyDeepen()", StringComparison.Ordinal);
        Assert.True(apply >= 0 && panel > apply && deepen > panel);
        string applyBlock = indicator[apply..panel];
        Assert.Contains("menuActed = false", applyBlock, StringComparison.Ordinal);
        Assert.Contains("Choose one action.", applyBlock, StringComparison.Ordinal);
        Assert.Contains("menuActed = true", applyBlock, StringComparison.Ordinal);
        Assert.Contains("ClearAction == ClearMenu.ClearForced", applyBlock, StringComparison.Ordinal);
        Assert.Contains("ClearAction == ClearMenu.Unpin", applyBlock, StringComparison.Ordinal);
        Assert.Contains("ClearAction == ClearMenu.ClearAnalystPivots", applyBlock, StringComparison.Ordinal);
        Assert.Contains("Hold == HoldMenu.HoldShown", applyBlock, StringComparison.Ordinal);
        Assert.Contains("Hold == HoldMenu.HoldNext", applyBlock, StringComparison.Ordinal);
        Assert.Contains("Hold == HoldMenu.ReleaseHold", applyBlock, StringComparison.Ordinal);
        Assert.Contains("Scenario == ScenarioMenu.SaveScenario", applyBlock, StringComparison.Ordinal);
        Assert.Contains("Scenario == ScenarioMenu.HoldScenario", applyBlock, StringComparison.Ordinal);
        Assert.Contains("Scenario == ScenarioMenu.DeleteScenario", applyBlock, StringComparison.Ordinal);

        int paintApply = indicator.IndexOf("ApplyPointer();", StringComparison.Ordinal);
        int paintDeepen = indicator.IndexOf("ApplyDeepen();", paintApply, StringComparison.Ordinal);
        int paintPanel = indicator.IndexOf("ApplyPanelAction();", paintDeepen, StringComparison.Ordinal);
        int signature = indicator.IndexOf("string analysis = AnalysisSignature.Build(", paintPanel, StringComparison.Ordinal);
        Assert.True(paintApply >= 0 && paintDeepen > paintApply && paintPanel > paintDeepen && signature > paintPanel);

        string panelBlock = indicator[panel..deepen];
        int guard = panelBlock.IndexOf("if (menuActed)", StringComparison.Ordinal);
        int take = panelBlock.IndexOf("SharedCounts.Take(SymbolName(), PeriodName())", StringComparison.Ordinal);
        int choice = panelBlock.IndexOf("ScenarioId = taken.ScenarioId", StringComparison.Ordinal);
        int hold = panelBlock.IndexOf("pendingHold = true", StringComparison.Ordinal);
        int save = panelBlock.IndexOf("pendingSave = true", StringComparison.Ordinal);
        int scenarioHold = panelBlock.IndexOf("pendingScenarioHold = true", StringComparison.Ordinal);
        int release = panelBlock.IndexOf("cache.ReleaseHold()", StringComparison.Ordinal);
        int clearId = panelBlock.IndexOf("ScenarioId = \"\"", StringComparison.Ordinal);
        Assert.True(guard >= 0 && take > guard && choice > take && hold > choice && save > hold && scenarioHold > save && release > scenarioHold && clearId > release);
        Assert.Contains("PanelCommands.HoldShown", panelBlock, StringComparison.Ordinal);
        Assert.Contains("PanelCommands.SaveScenario", panelBlock, StringComparison.Ordinal);
        Assert.Contains("PanelCommands.HoldScenario", panelBlock, StringComparison.Ordinal);
        Assert.Contains("PanelCommands.ReleaseHold", panelBlock, StringComparison.Ordinal);
        Assert.DoesNotContain("actionNotice", panelBlock, StringComparison.Ordinal);
    }

    [Fact]
    public void Panel_click_stores_a_command_and_does_not_write_the_hold()
    {
        string renderer = File.ReadAllText(RepoFile("src", "ElliottWave.Quantower.Panel", "ElliottWaveRenderer.cs"));
        string panel = File.ReadAllText(RepoFile("src", "ElliottWave.Quantower.Panel", "ElliottWavePanel.cs"));
        int move = renderer.IndexOf("private void OnMouseMove", StringComparison.Ordinal);
        int open = renderer.IndexOf("private void OpenRow", StringComparison.Ordinal);
        Assert.True(move >= 0 && open > move);
        string moveBlock = renderer[move..open];
        Assert.Contains("WaveTree.Kind", moveBlock, StringComparison.Ordinal);
        Assert.DoesNotContain("Request", moveBlock, StringComparison.Ordinal);
        Assert.DoesNotContain("ChooseScenario", moveBlock, StringComparison.Ordinal);

        string openBlock = renderer[open..renderer.IndexOf("private PanelRow? RowAt", open, StringComparison.Ordinal)];
        Assert.Contains("SharedCounts.Request(symbol, period, command)", openBlock, StringComparison.Ordinal);
        Assert.Contains("SharedCounts.ChooseScenario(symbol, period, scenarioId)", openBlock, StringComparison.Ordinal);
        Assert.Contains("SharedCounts.Select(symbol, period, row.Selection)", openBlock, StringComparison.Ordinal);
        Assert.DoesNotContain("TryHoldShown", renderer, StringComparison.Ordinal);
        Assert.DoesNotContain("TrySaveScenario", renderer, StringComparison.Ordinal);
        Assert.DoesNotContain("TryHoldScenario", renderer, StringComparison.Ordinal);
        Assert.DoesNotContain("ReleaseHold", renderer, StringComparison.Ordinal);
        Assert.DoesNotContain("TryHoldShown", panel, StringComparison.Ordinal);
        Assert.DoesNotContain("ReleaseHold", panel, StringComparison.Ordinal);

        string indicator = Indicator();
        int countSetting = indicator.IndexOf("[InputParameter(\"Count\"", StringComparison.Ordinal);
        int latticeSetting = indicator.IndexOf("[InputParameter(\"Lattice count\"", StringComparison.Ordinal);
        string countBlock = indicator[countSetting..latticeSetting];
        Assert.DoesNotContain("Held", countBlock, StringComparison.Ordinal);
        Assert.Contains("Preferred", countBlock, StringComparison.Ordinal);
        Assert.Contains("Alternate", countBlock, StringComparison.Ordinal);

        string hold = Menu(indicator, "Hold");
        Assert.Contains("Hold shown count", hold, StringComparison.Ordinal);
        Assert.Contains("Release hold", hold, StringComparison.Ordinal);
        Assert.Contains("Hold next count", hold, StringComparison.Ordinal);
        string scenario = Menu(indicator, "Scenario");
        Assert.Contains("Save shown count as scenario", scenario, StringComparison.Ordinal);
        Assert.Contains("Hold saved scenario", scenario, StringComparison.Ordinal);
        Assert.Contains("Delete scenario", scenario, StringComparison.Ordinal);
        string clear = Menu(indicator, "Clear");
        Assert.Contains("Unpin", clear, StringComparison.Ordinal);
        Assert.Contains("Clear forced pivots", clear, StringComparison.Ordinal);
        Assert.Contains("Clear analyst pivots", clear, StringComparison.Ordinal);
    }

    private static string Indicator() => File.ReadAllText(RepoFile("src", "ElliottWave.Quantower", "ElliottWaveIndicator.cs"));

    private static string Menu(string indicator, string name)
    {
        string start = "[InputParameter(\"" + name + "\"";
        int from = indicator.IndexOf(start, StringComparison.Ordinal);
        Assert.True(from >= 0, name);
        int to = indicator.IndexOf("[InputParameter(", from + start.Length, StringComparison.Ordinal);
        Assert.True(to > from, name);
        return indicator[from..to];
    }

    private static string RepoFile(params string[] parts) =>
        Path.GetFullPath(Path.Combine(new[] { AppContext.BaseDirectory, "..", "..", "..", "..", ".." }.Concat(parts).ToArray()));
}
