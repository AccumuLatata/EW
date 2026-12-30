using Xunit;

namespace ElliottWave.Tests;

public class PointerMenuTests
{
    [Fact]
    public void Pointer_keeps_only_the_chart_clicks()
    {
        string pointer = Block("Pointer");
        Assert.Contains("Pin origin", pointer, StringComparison.Ordinal);
        Assert.Contains("Force pivot", pointer, StringComparison.Ordinal);
        Assert.Contains("Deepen wave", pointer, StringComparison.Ordinal);
        Assert.Contains("Mark analyst pivot", pointer, StringComparison.Ordinal);
        Assert.Contains("Move held pivot", pointer, StringComparison.Ordinal);
        Assert.DoesNotContain("Hold shown count", pointer, StringComparison.Ordinal);
        Assert.DoesNotContain("Release hold", pointer, StringComparison.Ordinal);
        Assert.DoesNotContain("Hold next count", pointer, StringComparison.Ordinal);
        Assert.DoesNotContain("Unpin", pointer, StringComparison.Ordinal);
        Assert.DoesNotContain("Clear forced pivots", pointer, StringComparison.Ordinal);
        Assert.DoesNotContain("Clear analyst pivots", pointer, StringComparison.Ordinal);
        Assert.DoesNotContain("Save shown count as scenario", pointer, StringComparison.Ordinal);
        Assert.DoesNotContain("Hold saved scenario", pointer, StringComparison.Ordinal);
        Assert.DoesNotContain("Delete scenario", pointer, StringComparison.Ordinal);
    }

    [Fact]
    public void Hold_scenario_and_clear_menus_keep_the_moved_actions()
    {
        string hold = Block("Hold");
        Assert.Contains("Hold shown count", hold, StringComparison.Ordinal);
        Assert.Contains("Release hold", hold, StringComparison.Ordinal);
        Assert.Contains("Hold next count", hold, StringComparison.Ordinal);

        string scenario = Block("Scenario");
        Assert.Contains("Save shown count as scenario", scenario, StringComparison.Ordinal);
        Assert.Contains("Hold saved scenario", scenario, StringComparison.Ordinal);
        Assert.Contains("Delete scenario", scenario, StringComparison.Ordinal);

        string clear = Block("Clear");
        Assert.Contains("Unpin", clear, StringComparison.Ordinal);
        Assert.Contains("Clear forced pivots", clear, StringComparison.Ordinal);
        Assert.Contains("Clear analyst pivots", clear, StringComparison.Ordinal);
    }

    [Fact]
    public void Shifted_pointer_load_rewrites_the_new_menus()
    {
        string indicator = Indicator();
        int settings = indicator.IndexOf("public override IList<SettingItem> Settings", StringComparison.Ordinal);
        int rewrite = indicator.IndexOf("RewriteLegacyShowTargets(value)", settings, StringComparison.Ordinal);
        int saved = indicator.IndexOf("GetItemByPath(\"Pointer\")", settings, StringComparison.Ordinal);
        int apply = indicator.IndexOf("base.Settings = value", settings, StringComparison.Ordinal);
        int adoptSaved = indicator.IndexOf("AdoptShiftedPointer(savedPointer)", settings, StringComparison.Ordinal);
        int adoptPointer = indicator.IndexOf("AdoptShiftedPointer(Pointer)", settings, StringComparison.Ordinal);
        Assert.True(settings >= 0 && rewrite > settings && saved > rewrite && apply > saved && adoptSaved > apply && adoptPointer > adoptSaved);

        string adopt = indicator[indicator.IndexOf("private void AdoptShiftedPointer", StringComparison.Ordinal)..indicator.IndexOf("private void ApplyPointer", StringComparison.Ordinal)];
        Assert.Contains("Hold = HoldMenu.HoldShown", adopt, StringComparison.Ordinal);
        Assert.Contains("Hold = HoldMenu.ReleaseHold", adopt, StringComparison.Ordinal);
        Assert.Contains("Hold = HoldMenu.HoldNext", adopt, StringComparison.Ordinal);
        Assert.Contains("Scenario = ScenarioMenu.SaveScenario", adopt, StringComparison.Ordinal);
        Assert.Contains("Scenario = ScenarioMenu.HoldScenario", adopt, StringComparison.Ordinal);
        Assert.Contains("Scenario = ScenarioMenu.DeleteScenario", adopt, StringComparison.Ordinal);
        Assert.Contains("ClearAction = ClearMenu.Unpin", adopt, StringComparison.Ordinal);
        Assert.Contains("ClearAction = ClearMenu.ClearForced", adopt, StringComparison.Ordinal);
        Assert.Contains("ClearAction = ClearMenu.ClearAnalystPivots", adopt, StringComparison.Ordinal);
        Assert.Contains("Pointer = PointerMode.Off", adopt, StringComparison.Ordinal);
        Assert.Contains("\"Hold shown count\" => PointerMode.HoldShown", adopt, StringComparison.Ordinal);
        Assert.Contains("\"Unpin\" => PointerMode.Unpin", adopt, StringComparison.Ordinal);
        Assert.Contains("\"Pin origin\" => PointerMode.PinOrigin", adopt, StringComparison.Ordinal);
        Assert.Contains("\"Force pivot\" => PointerMode.ForcePivot", adopt, StringComparison.Ordinal);
        Assert.Contains("\"Deepen wave\" => PointerMode.DeepenWave", adopt, StringComparison.Ordinal);
        Assert.Contains("\"Mark analyst pivot\" => PointerMode.MarkAnalystPivot", adopt, StringComparison.Ordinal);
        Assert.Contains("\"Move held pivot\" => PointerMode.MovePivot", adopt, StringComparison.Ordinal);
        int shifted = adopt.IndexOf("switch (shifted)", StringComparison.Ordinal);
        int pointerOff = adopt.IndexOf("Pointer = PointerMode.Off", shifted, StringComparison.Ordinal);
        string shiftedSwitch = adopt[shifted..pointerOff];
        Assert.DoesNotContain("PointerMode.PinOrigin", shiftedSwitch, StringComparison.Ordinal);
        Assert.DoesNotContain("PointerMode.ForcePivot", shiftedSwitch, StringComparison.Ordinal);
        Assert.DoesNotContain("PointerMode.DeepenWave", shiftedSwitch, StringComparison.Ordinal);
        Assert.DoesNotContain("PointerMode.MarkAnalystPivot", shiftedSwitch, StringComparison.Ordinal);
        Assert.DoesNotContain("PointerMode.MovePivot", shiftedSwitch, StringComparison.Ordinal);
    }

    [Fact]
    public void Mark_analyst_pivot_stays_armed_and_conflict_cancels_a_move()
    {
        string indicator = Indicator();
        int mouse = indicator.IndexOf("private void OnChartMouseDown", StringComparison.Ordinal);
        int mark = indicator.IndexOf("Pointer == PointerMode.MarkAnalystPivot", mouse, StringComparison.Ordinal);
        int afterMark = indicator.IndexOf("Pointer = PointerMode.Off", mark, StringComparison.Ordinal);
        Assert.True(mouse >= 0 && mark > mouse && afterMark > mark);
        string markBlock = indicator[mark..afterMark];
        Assert.Contains("return;", markBlock, StringComparison.Ordinal);
        Assert.DoesNotContain("Pointer = PointerMode.Off", markBlock, StringComparison.Ordinal);

        int apply = indicator.IndexOf("private void ApplyPointer()", StringComparison.Ordinal);
        int conflict = indicator.IndexOf("armed > 1", apply, StringComparison.Ordinal);
        int move = indicator.IndexOf("Pointer == PointerMode.MovePivot", apply, StringComparison.Ordinal);
        Assert.True(apply >= 0 && conflict > apply && move > conflict);
        string conflictBlock = indicator[conflict..move];
        Assert.Contains("Pointer = PointerMode.Off", conflictBlock, StringComparison.Ordinal);
        Assert.Contains("Hold = HoldMenu.Off", conflictBlock, StringComparison.Ordinal);
        Assert.Contains("Scenario = ScenarioMenu.Off", conflictBlock, StringComparison.Ordinal);
        Assert.Contains("ClearAction = ClearMenu.Off", conflictBlock, StringComparison.Ordinal);
        Assert.Contains("cache.CancelCorrection()", conflictBlock, StringComparison.Ordinal);
        Assert.Contains("Choose one action.", conflictBlock, StringComparison.Ordinal);
        Assert.Contains("ShowChartReading", indicator, StringComparison.Ordinal);

        int applyEnd = indicator.IndexOf("private void ApplyDeepen()", apply, StringComparison.Ordinal);
        string applyBlock = indicator[apply..applyEnd];
        Assert.Contains("if (armed == 1)", applyBlock, StringComparison.Ordinal);
        Assert.Contains("actionNotice = \"\"", applyBlock, StringComparison.Ordinal);
        Assert.Contains("Hold == HoldMenu.HoldShown", applyBlock, StringComparison.Ordinal);
        Assert.Contains("Hold == HoldMenu.ReleaseHold", applyBlock, StringComparison.Ordinal);
        Assert.Contains("Hold == HoldMenu.HoldNext", applyBlock, StringComparison.Ordinal);
        Assert.Contains("Scenario == ScenarioMenu.SaveScenario", applyBlock, StringComparison.Ordinal);
        Assert.Contains("Scenario == ScenarioMenu.HoldScenario", applyBlock, StringComparison.Ordinal);
        Assert.Contains("Scenario == ScenarioMenu.DeleteScenario", applyBlock, StringComparison.Ordinal);
        Assert.Contains("ClearAction == ClearMenu.Unpin", applyBlock, StringComparison.Ordinal);
        Assert.Contains("ClearAction == ClearMenu.ClearForced", applyBlock, StringComparison.Ordinal);
        Assert.Contains("ClearAction == ClearMenu.ClearAnalystPivots", applyBlock, StringComparison.Ordinal);
        Assert.DoesNotContain("Pointer == PointerMode.HoldShown", applyBlock, StringComparison.Ordinal);
        Assert.DoesNotContain("Pointer == PointerMode.Unpin", applyBlock, StringComparison.Ordinal);
    }

    [Fact]
    public void Action_menus_stay_out_of_the_analysis_signature()
    {
        string indicator = Indicator();
        int analysis = indicator.IndexOf("string analysis = AnalysisSignature.Build(", StringComparison.Ordinal);
        int display = indicator.IndexOf("string display =", StringComparison.Ordinal);
        Assert.True(analysis >= 0 && display > analysis);
        string signature = indicator[analysis..display];
        Assert.Contains("PinnedOriginUtc", signature, StringComparison.Ordinal);
        Assert.Contains("ForcedPivotsUtc", signature, StringComparison.Ordinal);
        Assert.Contains("AnalystPivotsUtc", signature, StringComparison.Ordinal);
        Assert.Contains("HoldId()", signature, StringComparison.Ordinal);
        Assert.Contains("holdRevision", signature, StringComparison.Ordinal);
        Assert.DoesNotContain("HoldMenu", signature, StringComparison.Ordinal);
        Assert.DoesNotContain("ScenarioMenu", signature, StringComparison.Ordinal);
        Assert.DoesNotContain("ClearMenu", signature, StringComparison.Ordinal);
        Assert.DoesNotContain("|Hold|", signature, StringComparison.Ordinal);

        int analyzed = indicator.IndexOf("bool analyzed", display, StringComparison.Ordinal);
        string displaySlice = indicator[display..analyzed];
        Assert.Contains("Hold", displaySlice, StringComparison.Ordinal);
        Assert.Contains("Scenario", displaySlice, StringComparison.Ordinal);
        Assert.Contains("ClearAction", displaySlice, StringComparison.Ordinal);
        Assert.Contains("public ClearMenu ClearAction", indicator, StringComparison.Ordinal);
        Assert.DoesNotContain("public ClearMenu Clear ", indicator, StringComparison.Ordinal);

        int countSetting = indicator.IndexOf("[InputParameter(\"Count\"", StringComparison.Ordinal);
        int latticeSetting = indicator.IndexOf("[InputParameter(\"Lattice count\"", StringComparison.Ordinal);
        string countBlock = indicator[countSetting..latticeSetting];
        Assert.DoesNotContain("Held", countBlock, StringComparison.Ordinal);
        Assert.Contains("Preferred", countBlock, StringComparison.Ordinal);
        Assert.Contains("Alternate", countBlock, StringComparison.Ordinal);
    }

    private static string Block(string name)
    {
        string indicator = Indicator();
        string start = "[InputParameter(\"" + name + "\"";
        int from = indicator.IndexOf(start, StringComparison.Ordinal);
        Assert.True(from >= 0, name);
        int to = indicator.IndexOf("[InputParameter(", from + start.Length, StringComparison.Ordinal);
        Assert.True(to > from, name);
        return indicator[from..to];
    }

    private static string Indicator() =>
        File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ElliottWave.Quantower", "ElliottWaveIndicator.cs")));
}
