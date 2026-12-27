using Xunit;

namespace ElliottWave.Tests;

[Collection("SharedCounts")]
public class ReasoningPanelTests
{
    [Fact]
    public void Panel_matches_the_indicator_result()
    {
        SharedCounts.Clear();
        Bar[] bars = [Bar.Point(0, 100), Bar.Point(1, 120), Bar.Point(2, 110), Bar.Point(3, 160), Bar.Point(4, 145), Bar.Point(5, 175)];
        var request = new AnalysisRequest(3, 0.4, 50, 5, 1);
        var indicator = new AnalysisCache();
        indicator.OnBarClose(bars, request, "ES", "1m");
        SharedCounts.Publish("ES", "1m", indicator.Counts, CountSlot.Primary);
        int indicatorCalls = indicator.AnalyzeCalls;

        Pattern? fromPanel = CountShare.ForPanel("ES", "1m", bars, request, out int panelCalls);
        Pattern? fromIndicator = indicator.Counts.Primary;

        Assert.NotNull(fromIndicator);
        Assert.NotNull(fromPanel);
        Assert.Equal(0, panelCalls);
        Assert.Equal(indicatorCalls, indicator.AnalyzeCalls);
        Assert.Equal(fromIndicator.InvalidationPrice, fromPanel.InvalidationPrice);
        Assert.Equal(fromIndicator.NormalizedScore, fromPanel.NormalizedScore);
        Assert.Equal(fromIndicator.Rules.Select(rule => rule.Rule), fromPanel.Rules.Select(rule => rule.Rule));

        IReadOnlyList<PanelRow> rows = PanelChecklist.Rows(fromPanel);
        Assert.Contains(rows, row => row.Kind == "Summary" && row.Text.Contains(fromPanel.Family.ToString(), StringComparison.Ordinal));
        Assert.Contains(rows, row => row.Kind == "Hard");
        Assert.Equal(
            fromIndicator.Rules.Where(rule => rule.Required).Select(rule => rule.Rule),
            rows.Where(row => row.Kind == "Hard").Select(row => row.Text.EndsWith(" fail", StringComparison.Ordinal) ? row.Text[..^5] : row.Text[..^5]));
    }

    [Fact]
    public void Selected_row_emphasizes_the_stored_fib()
    {
        SharedCounts.Clear();
        Bar[] bars = [Bar.Point(0, 100), Bar.Point(1, 120), Bar.Point(2, 110), Bar.Point(3, 160), Bar.Point(4, 145), Bar.Point(5, 175)];
        var cache = new AnalysisCache();
        cache.OnBarClose(bars, new AnalysisRequest(3, 0.4, 50, 5, 1), "ES", "1m");
        SharedCounts.Publish("ES", "1m", cache.Counts, CountSlot.Primary);
        EvidenceSelection? selection = PanelChecklist.Rows(cache.Counts.Primary).FirstOrDefault(row => row.Selection is not null)?.Selection;
        Assert.NotNull(selection);
        SharedCounts.Select("ES", "1m", selection);
        int calls = cache.AnalyzeCalls;

        ChartScene scene = cache.Scene(CountSlot.Primary, new SceneOptions(true, true, false), emphasis: SharedCounts.Read("ES", "1m")!.Selection);
        Assert.Equal(calls, cache.AnalyzeCalls);
        Assert.Contains(scene.Lines, line => line.Emphasized && line.Kind == selection.Kind && line.Label.Contains(selection.Name, StringComparison.Ordinal));

        Pattern channelCount = cache.Counts.Primary!.Channels.Count > 0
            ? cache.Counts.Primary
            : cache.Counts.Alternate!;
        CountSlot channelSlot = cache.Counts.Primary!.Channels.Count > 0 ? CountSlot.Primary : CountSlot.Alternate;
        ChannelEvidence channel = channelCount.Channels[0];
        var channelSelection = new EvidenceSelection(StrokeKind.Channel, channel.Name, 0);
        ChartScene channels = cache.Scene(channelSlot, new SceneOptions(false, true, false), emphasis: channelSelection);
        Assert.Equal(2, channels.Lines.Count(line => line.Emphasized && line.Kind == StrokeKind.Channel));
    }

    [Fact]
    public void Guideline_rows_use_the_stored_fields()
    {
        var cache = new AnalysisCache();
        cache.OnBarClose(
            [Bar.Point(0, 100), Bar.Point(1, 120), Bar.Point(2, 110), Bar.Point(3, 160), Bar.Point(4, 145), Bar.Point(5, 175)],
            new AnalysisRequest(3, 0.4, 50, 5, 1),
            "ES",
            "1m");
        Pattern count = cache.Counts.Primary! with
        {
            Fibs =
            [
                new FibEvidence("Wave 3 volume", DateTime.UnixEpoch, DateTime.UnixEpoch, 10, 280, 1, 54, 0),
                new FibEvidence("Wave 5 momentum", DateTime.UnixEpoch, DateTime.UnixEpoch, 9.286, 5, 9.286, 5, 0),
                new FibEvidence("Wave 5 net travel", DateTime.UnixEpoch, DateTime.UnixEpoch, 190, 209.44, 0.618, 1.648, 0.03),
                new FibEvidence("Wave 2 retrace", DateTime.UnixEpoch, DateTime.UnixEpoch, 120, 110, 0.618, 0.5, 0.118),
                new FibEvidence("Extended fifth retrace", DateTime.UnixEpoch, DateTime.UnixEpoch, 110, 120, 1, 1, 0),
            ],
        };

        IReadOnlyList<PanelRow> rows = PanelChecklist.Rows(count);
        string volume = rows.Single(row => row.Kind == "Guideline" && row.Text.StartsWith("Wave 3 volume", StringComparison.Ordinal)).Text;
        string momentum = rows.Single(row => row.Kind == "Guideline" && row.Text.StartsWith("Wave 5 momentum", StringComparison.Ordinal)).Text;
        string net = rows.Single(row => row.Kind == "Guideline" && row.Text.StartsWith("Wave 5 net travel", StringComparison.Ordinal)).Text;
        string retrace = rows.Single(row => row.Kind == "Guideline" && row.Text.StartsWith("Wave 2 retrace", StringComparison.Ordinal)).Text;
        Assert.Contains("wave 3 280", volume, StringComparison.Ordinal);
        Assert.Contains("wave 5 54", volume, StringComparison.Ordinal);
        Assert.DoesNotContain("ideal", volume, StringComparison.Ordinal);
        Assert.Contains("wave 5 slope 5", momentum, StringComparison.Ordinal);
        Assert.DoesNotContain("ideal", momentum, StringComparison.Ordinal);
        Assert.Contains("level 209.44", net, StringComparison.Ordinal);
        Assert.Contains("ideal 0.618", net, StringComparison.Ordinal);
        Assert.DoesNotContain("measured", net, StringComparison.Ordinal);
        Assert.Contains("measured 0.5 ideal 0.618", retrace, StringComparison.Ordinal);
        string retraceFifth = rows.Single(row => row.Kind == "Guideline" && row.Text.StartsWith("Extended fifth retrace", StringComparison.Ordinal)).Text;
        Assert.Contains("110", retraceFifth, StringComparison.Ordinal);
        Assert.Contains("120", retraceFifth, StringComparison.Ordinal);
        Assert.DoesNotContain("measured", retraceFifth, StringComparison.Ordinal);

        Pattern open = count with
        {
            Family = PatternFamily.ContractingTriangle,
            Phase = PatternPhase.WaveD,
            Status = PivotStatus.Developing,
            Fibs =
            [
                new FibEvidence("Triangle thrust", DateTime.UnixEpoch, DateTime.UnixEpoch, 100, 140, 40, 150, 10),
                new FibEvidence("Triangle thrust", DateTime.UnixEpoch, DateTime.UnixEpoch, 100, 160, 40, 150, 10),
            ],
        };
        IReadOnlyList<PanelRow> thrustRows = PanelChecklist.Rows(open);
        string thrust = thrustRows.Single(row => row.Kind == "Guideline").Text;
        Assert.Contains("140", thrust, StringComparison.Ordinal);
        Assert.Contains("160", thrust, StringComparison.Ordinal);
        Assert.Contains("center 150", thrust, StringComparison.Ordinal);
        Assert.Contains(thrustRows, row => row.Kind == "Target" && row.Text.Contains("140", StringComparison.Ordinal) && row.Text.Contains("160", StringComparison.Ordinal));
    }

    [Fact]
    public void Blank_panel_lists_published_charts()
    {
        SharedCounts.Clear();
        var counts = new CountSet(null, null);
        SharedCounts.Publish("ES", "1m", counts, CountSlot.Primary);
        SharedCounts.Publish("NQ", "5m", counts, CountSlot.Primary);
        IReadOnlyList<string> keys = SharedCounts.Published();
        Assert.Contains("ES 1m", keys);
        Assert.Contains("NQ 5m", keys);
        Assert.Equal("Set the symbol and period. More than one chart is published.", SharedCounts.Missing("", ""));

        string panel = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ElliottWave.Quantower.Panel", "ElliottWaveRenderer.cs")));
        Assert.Contains("SharedCounts.Published()", panel, StringComparison.Ordinal);
        Assert.Contains("Set the symbol and period. More than one chart is published.", panel, StringComparison.Ordinal);
    }

    [Fact]
    public void Blank_panel_does_not_guess_among_charts()
    {
        SharedCounts.Clear();
        var counts = new CountSet(null, null);
        SharedCounts.Publish("ES", "1m", counts, CountSlot.Primary);
        SharedCounts.Publish("NQ", "1m", counts, CountSlot.Primary);
        Assert.Null(SharedCounts.Read("", ""));
        Assert.Contains("More than one chart", SharedCounts.Missing("", "") ?? "", StringComparison.Ordinal);

        SharedCounts.Clear();
        SharedCounts.Publish("ES", "1m", counts, CountSlot.Primary);
        SharedCount only = SharedCounts.Read("", "")!;
        Assert.Contains(PanelChecklist.Rows(only), row => row.Kind == "Series" && row.Text == "Proposal ES 1m");
    }
}
