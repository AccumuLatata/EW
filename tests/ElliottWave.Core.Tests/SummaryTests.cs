using Xunit;

namespace ElliottWave.Tests;

[Collection("SharedCounts")]
public class SummaryTests
{
    [Fact]
    public void Summary_trend_matches_the_lattice()
    {
        Pattern upA = Count(WaveDirection.Bullish, PatternPhase.Wave3, 90, 0);
        Pattern upB = Count(WaveDirection.Bullish, PatternPhase.Wave3, 80, 1);
        Pattern down = Count(WaveDirection.Bearish, PatternPhase.Wave3, 70, 2);
        CountSet majority = Lattice(upA, down, [upA, upB, down]);
        DegreeSummaryRow majorityRow = DegreeSummary.Rows(majority, 100, 1).Single();
        Assert.Equal("Minuette", majorityRow.Degree);
        Assert.Equal("Wave3", majorityRow.CurrentWave);
        Assert.Equal(3, majorityRow.Agree);
        Assert.Equal(3, majorityRow.DegreeCount);
        Assert.Equal("Up", majorityRow.Trend);

        SharedCounts.Clear();
        SharedCounts.Publish("TEST", "1m", majority, CountSlot.Primary, 1, "0.##", 100);
        PanelRow panel = PanelChecklist.Rows(SharedCounts.Read("TEST", "1m")!).Single(row => row.Kind == "SummaryDegree");
        Assert.Contains("Up", panel.Text, StringComparison.Ordinal);
        Assert.Contains("3/3", panel.Text, StringComparison.Ordinal);

        Pattern splitUp = Count(WaveDirection.Bullish, PatternPhase.Wave4, 90, 0);
        Pattern splitDown = Count(WaveDirection.Bearish, PatternPhase.Wave2, 80, 1);
        CountSet split = Lattice(splitUp, splitDown, [splitUp, splitDown]);
        DegreeSummaryRow splitRow = DegreeSummary.Rows(split, 100, 1).Single();
        Assert.Equal("Split", splitRow.Trend);
        SharedCounts.Clear();
        SharedCounts.Publish("TEST", "1m", split, CountSlot.Primary, 1, "0.##", 100);
        PanelRow splitPanel = PanelChecklist.Rows(SharedCounts.Read("TEST", "1m")!).Single(row => row.Kind == "SummaryDegree");
        Assert.Contains("Split", splitPanel.Text, StringComparison.Ordinal);
        Assert.Contains("Split", CountPicker.ConsensusStatus(split, splitUp, 100, 1), StringComparison.Ordinal);

        Pattern zoned = Count(WaveDirection.Bullish, PatternPhase.Wave3, 90, 0) with
        {
            Fibs =
            [
                new FibEvidence("Fib cluster", DateTime.UnixEpoch, DateTime.UnixEpoch.AddMinutes(1), 130, 135, 140, 135, 0),
            ],
        };
        ChartLine zone = SceneBuilder.Targets(zoned, 1).Single();
        Assert.Equal(130, Math.Min(zone.Price1, zone.Price2));
        Assert.Equal(140, Math.Max(zone.Price1, zone.Price2));
        CountSet zonedLattice = Lattice(zoned, null, [zoned]);
        DegreeSummaryRow inside = DegreeSummary.Rows(zonedLattice, 135, 1).Single();
        DegreeSummaryRow outside = DegreeSummary.Rows(zonedLattice, 100, 1).Single();
        Assert.Equal(130, inside.NearTarget);
        Assert.Equal(130, outside.NearTarget);
        Assert.Equal(90, inside.Exit);
        Assert.True(inside.NearTarget != 135);
    }

    private static CountSet Lattice(Pattern primary, Pattern? alternate, Pattern[] members) =>
        new(primary, alternate, Lattice: members.Select(LatticeMember.From).ToArray());

    private static Pattern Count(WaveDirection direction, PatternPhase phase, double invalidation, int origin)
    {
        Swing[] pivots =
        [
            new(0, origin, DateTime.UnixEpoch.AddMinutes(origin), 100, direction == WaveDirection.Bullish ? SwingKind.Low : SwingKind.High, false),
            new(1, origin + 1, DateTime.UnixEpoch.AddMinutes(origin + 1), 120, direction == WaveDirection.Bullish ? SwingKind.High : SwingKind.Low, false),
        ];
        return new Pattern(
            PatternFamily.Impulse,
            direction,
            "Minuette",
            pivots,
            [],
            phase,
            PivotStatus.Developing,
            false,
            70,
            70,
            invalidation,
            "fixture",
            [new RuleCheck("fixture", true, true, "fixture")],
            [],
            []);
    }
}
