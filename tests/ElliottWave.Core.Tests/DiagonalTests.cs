using Xunit;

namespace ElliottWave.Tests;

public class DiagonalTests
{
    [Fact]
    public void Ending_diagonal_only_in_wave5_or_c()
    {
        Assert.True(PatternPositions.EndingDiagonalAllowed(WaveSlot.Wave5));
        Assert.True(PatternPositions.EndingDiagonalAllowed(WaveSlot.WaveC));
        Assert.False(PatternPositions.EndingDiagonalAllowed(WaveSlot.Wave1));
        Assert.False(PatternPositions.EndingDiagonalAllowed(WaveSlot.Wave2));
        Assert.False(PatternPositions.EndingDiagonalAllowed(WaveSlot.WaveA));
    }

    [Fact]
    public void Leading_diagonal_only_in_wave1_or_a()
    {
        Assert.True(PatternPositions.LeadingDiagonalAllowed(WaveSlot.Wave1));
        Assert.True(PatternPositions.LeadingDiagonalAllowed(WaveSlot.WaveA));
        Assert.False(PatternPositions.LeadingDiagonalAllowed(WaveSlot.Wave5));
        Assert.False(PatternPositions.LeadingDiagonalAllowed(WaveSlot.WaveC));
        Assert.False(PatternPositions.LeadingDiagonalAllowed(WaveSlot.Wave2));
    }

    [Fact]
    public void Diagonal_requires_overlap()
    {
        Swing[] proof = Proof();
        Assert.False(Impulse.Inspect(WaveDirection.Bullish, proof).IsValid);
        Pattern? diagonal = Diagonal.Classify(WaveDirection.Bullish, proof);
        Assert.NotNull(diagonal);
        Assert.Equal(PatternFamily.ContractingDiagonal, diagonal.Family);
        Assert.Equal(Pattern.UnassignedDegree, diagonal.Degree);
        ChartScene scene = SceneBuilder.Build(diagonal, new SceneOptions(false, false, true));
        Assert.Contains(scene.Labels, label => label.Text == "(1)");
        Assert.Contains(scene.Labels, label => label.Text == "(4)");
        Assert.Contains("contracting diagonal", scene.Reasoning, StringComparison.Ordinal);

        Swing[] impulse = Six(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 145, SwingKind.Low),
            (5, 175, SwingKind.High));
        Assert.True(Impulse.Inspect(WaveDirection.Bullish, impulse).IsValid);
        Assert.Null(Diagonal.Classify(WaveDirection.Bullish, impulse));

        Assert.Null(Diagonal.Classify(WaveDirection.Bullish, Six(
            (0, 100, SwingKind.Low),
            (1, 130, SwingKind.High),
            (2, 115, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 120, SwingKind.Low),
            (5, 150, SwingKind.High))));
    }

    [Fact]
    public void Contracting_diagonal_boundaries_converge()
    {
        Pattern? diagonal = Diagonal.Classify(WaveDirection.Bullish, Proof());

        Assert.NotNull(diagonal);
        Assert.Equal(PatternFamily.ContractingDiagonal, diagonal.Family);
        Assert.Equal(122, diagonal.Pivots[4].Price);

        Pattern? bear = Diagonal.Classify(WaveDirection.Bearish, Six(
            (0, 200, SwingKind.High),
            (1, 170, SwingKind.Low),
            (2, 185, SwingKind.High),
            (3, 165, SwingKind.Low),
            (4, 178, SwingKind.High),
            (5, 168, SwingKind.Low)));
        Assert.NotNull(bear);
        Assert.Equal(PatternFamily.ContractingDiagonal, bear.Family);
    }

    [Fact]
    public void Expanding_diagonal_boundaries_diverge()
    {
        Pattern? diagonal = Diagonal.Classify(WaveDirection.Bullish, Six(
            (0, 100, SwingKind.Low),
            (1, 110, SwingKind.High),
            (2, 105, SwingKind.Low),
            (3, 125, SwingKind.High),
            (4, 108, SwingKind.Low),
            (5, 150, SwingKind.High)));

        Assert.NotNull(diagonal);
        Assert.Equal(PatternFamily.ExpandingDiagonal, diagonal.Family);
        Assert.Contains(diagonal.Rules, rule => rule.Detail.Contains("penalty 10", StringComparison.Ordinal));
        Assert.Equal(90, diagonal.NormalizedScore);
        Assert.Equal(10, Diagonal.ExpandingPenalty);
    }

    [Fact]
    public void Diagonal_wave2_holds_the_origin()
    {
        Assert.Null(Diagonal.Classify(WaveDirection.Bullish, Six(
            (0, 100, SwingKind.Low),
            (1, 110, SwingKind.High),
            (2, 100, SwingKind.Low),
            (3, 130, SwingKind.High),
            (4, 108, SwingKind.Low),
            (5, 160, SwingKind.High))));
        Assert.Equal(
            PatternFamily.ExpandingDiagonal,
            Diagonal.Classify(WaveDirection.Bullish, Six(
                (0, 100, SwingKind.Low),
                (1, 110, SwingKind.High),
                (2, 101, SwingKind.Low),
                (3, 130, SwingKind.High),
                (4, 108, SwingKind.Low),
                (5, 160, SwingKind.High)))!.Family);
    }

    [Fact]
    public void Diagonal_wave3_is_not_shortest()
    {
        Assert.Null(Diagonal.Classify(WaveDirection.Bullish, Six(
            (0, 10, SwingKind.Low),
            (1, 20, SwingKind.High),
            (2, 18, SwingKind.Low),
            (3, 30, SwingKind.High),
            (4, 15, SwingKind.Low),
            (5, 40, SwingKind.High))));
    }

    [Fact]
    public void Wick_overlap_is_not_a_diagonal()
    {
        Swing[] swings =
        [
            new(0, 0, DateTime.UnixEpoch, 100, SwingKind.Low, false),
            new(1, 1, DateTime.UnixEpoch.AddMinutes(1), 120, SwingKind.High, false),
            new(2, 2, DateTime.UnixEpoch.AddMinutes(2), 110, SwingKind.Low, false),
            new(3, 3, DateTime.UnixEpoch.AddMinutes(3), 160, SwingKind.High, false),
            new(4, 5, DateTime.UnixEpoch.AddMinutes(5), 130, SwingKind.Low, false),
            new(5, 6, DateTime.UnixEpoch.AddMinutes(6), 175, SwingKind.High, false),
        ];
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

        Assert.Null(ImpulseScanner.Select(bars, swings).Primary);
        Assert.Empty(DiagonalScanner.Find(swings, 5));
    }

    private static Swing[] Proof() => Six(
        (0, 100, SwingKind.Low),
        (1, 130, SwingKind.High),
        (2, 115, SwingKind.Low),
        (3, 135, SwingKind.High),
        (4, 122, SwingKind.Low),
        (5, 132, SwingKind.High));

    private static Swing[] Six(params (int Bar, double Price, SwingKind Kind)[] pivots) =>
        pivots.Select((pivot, index) => new Swing(
            index,
            pivot.Bar,
            DateTime.UnixEpoch.AddMinutes(pivot.Bar),
            pivot.Price,
            pivot.Kind,
            false)).ToArray();
}
