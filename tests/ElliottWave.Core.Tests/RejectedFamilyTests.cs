using Xunit;

namespace ElliottWave.Tests;

public class RejectedFamilyTests
{
    [Fact]
    public void Rejected_family_names_the_failed_rule()
    {
        Bar[] bars =
        [
            Bar.Point(0, 100),
            Bar.Point(1, 120),
            Bar.Point(2, 110),
            Bar.Point(3, 160),
            new(4, DateTime.UnixEpoch.AddMinutes(4), 150, 150, 119, 140, 0),
            Bar.Point(5, 130),
            Bar.Point(6, 175),
        ];
        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute));
        Assert.NotNull(counts.Primary);
        Assert.NotEqual(PatternFamily.Impulse, counts.Primary.Family);

        SharedCounts.Clear();
        SharedCounts.Publish("TEST", "1m", counts, CountSlot.Primary);
        IReadOnlyList<PanelRow> rows = PanelChecklist.Rows(SharedCounts.Read("TEST", "1m")!);
        Assert.Contains(
            rows,
            row => row.Kind == "RejectedFamily"
                && row.Text.Contains("Impulse", StringComparison.Ordinal)
                && row.Text.Contains("Wave 4 does not enter wave 1 price territory", StringComparison.Ordinal));

        ChartScene scene = SceneBuilder.Build(counts.Primary, new SceneOptions(false, false, false), counts: counts, bars: bars);
        Assert.DoesNotContain(scene.Lines, line => line.Kind == StrokeKind.Impulse && counts.Primary.Family != PatternFamily.Impulse && line.Label is "1" or "2" or "3" or "4" or "5");
        Assert.DoesNotContain(
            counts.Members,
            member => member.Family == PatternFamily.Impulse
                && member.Count.Origin.BarIndex == counts.Primary.Origin.BarIndex
                && member.Count.End.BarIndex == counts.Primary.End.BarIndex);
        Assert.DoesNotContain(
            counts.SpanFamilies,
            item => item.Accepted
                && item.Family == PatternFamily.Impulse
                && item.OriginBar == counts.Primary.Origin.BarIndex
                && item.EndBar == counts.Primary.End.BarIndex);
    }
}
