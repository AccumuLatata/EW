using Xunit;

namespace ElliottWave.Tests;

[Collection("SharedCounts")]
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
        Assert.DoesNotContain(rows, row => row.Kind == "RejectedFamily" && (row.Text.EndsWith(": Triangle", StringComparison.Ordinal) || row.Text.EndsWith(": ContractingDiagonal", StringComparison.Ordinal)));

        double[] nested =
        [
            100, 130, 110, 170, 140, 190,
            170, 180, 150,
            180, 160, 250, 200, 300,
            270, 285, 240,
            280, 250, 360, 310, 400,
        ];
        Bar[] nestedBars = nested.Select((price, index) =>
        {
            DateTime time = new DateTime(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc).AddMinutes(index);
            return new Bar(index, time, price, price, price, price, 1);
        }).ToArray();
        CountSet nestedCounts = ElliottWaveAnalyzer.Analyze(nestedBars, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute));
        Assert.NotNull(nestedCounts.Primary);
        Assert.True(nestedCounts.Primary.Children.Count >= 1);
        SharedCounts.Clear();
        SharedCounts.Publish("NEST", "1m", nestedCounts, CountSlot.Primary);
        SharedCounts.Select("NEST", "1m", WaveTree.Select(1));
        IReadOnlyList<PanelRow> waveRows = PanelChecklist.Rows(SharedCounts.Read("NEST", "1m")!);
        Assert.Contains(waveRows, row => row.Kind == "AcceptedFamily" && row.Text == "Accepted " + nestedCounts.Primary.Children[0].Family);
        Assert.DoesNotContain(waveRows, row => row.Kind == "RejectedFamily" && row.Text.EndsWith(": " + nestedCounts.Primary.Children[0].Family, StringComparison.Ordinal));

        LatticeMember nestedLattice = Assert.Single(nestedCounts.Members, member => member.Id == "DoubleZigzag|Minute|0|21|0,3,4,5,10,13,16,21");
        Assert.True(nestedLattice.Count.Children.Count >= 2);
        Assert.Equal(10, nestedLattice.Count.Children[1].Origin.BarIndex);
        SharedCounts.Clear();
        SharedCounts.Publish("NEST", "1m", nestedCounts, CountSlot.Primary, latticeId: nestedLattice.Id);
        SharedCounts.Select("NEST", "1m", WaveTree.Select(2));
        IReadOnlyList<PanelRow> latticeRows = PanelChecklist.Rows(SharedCounts.Read("NEST", "1m")!);
        Assert.Contains(latticeRows, row => row.Kind == "AcceptedFamily" && row.Text == "Accepted " + nestedLattice.Count.Children[1].Family);
        Assert.Contains(latticeRows, row => row.Kind == "RejectedFamily" && row.Text == "Rejected ContractingDiagonal: Wave 3 of a diagonal is never the shortest of waves 1, 3, and 5");
    }
}
